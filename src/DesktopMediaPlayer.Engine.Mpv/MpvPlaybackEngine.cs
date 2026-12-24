using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.InteropServices;
using DesktopMediaPlayer.Contracts;
using SeekOrigin = DesktopMediaPlayer.Contracts.SeekOrigin;
using DesktopMediaPlayer.Engine.Mpv.Native;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Engine.Mpv;

/// <summary>
/// libmpv engine host. UI thread posts commands; a dedicated engine thread owns the mpv handle.
/// </summary>
public sealed class MpvPlaybackEngine : IPlaybackEngine, INativeRuntimeProbe, ISeekTelemetry, IAudioControl, IVideoRenderControl
{
    private readonly SpikeLogger _logger;
    private readonly ConcurrentQueue<Action> _queue = new();
    private readonly AutoResetEvent _wake = new(false);
    private readonly CancellationTokenSource _cts = new();
    private readonly object _stateGate = new();
    private readonly object _audioGate = new();
    private AudioPreset _requestedPreset = AudioPreset.Off;
    private AudioPreset _effectivePreset = AudioPreset.Off;
    private AudioPreset? _pendingPreset;
    private string _appliedAf = string.Empty;
    private bool _filterFailed;
    private readonly AudioDeviceMonitor _audioDeviceMonitor = new();
    private volatile IAudioControlObserver? _audioObserver;
    private readonly object _renderGate = new();
    private ToneMappingMode _requestedToneMapping = ToneMappingMode.Auto;
    private ToneMappingMode _effectiveToneMapping = ToneMappingMode.Auto;
    private string _appliedToneMappingCurve = string.Empty;
    private ToneMappingMode? _pendingToneMapping;
    private RendererKind _rendererKind = RendererKind.Unknown;
    private HdrTransferKind _contentTransfer = HdrTransferKind.Unknown;
    private OutputTransferKind _outputTransfer = OutputTransferKind.Unknown;
    private bool _sourceIsBt2020;
    private bool _hardwareDecoded;
    private ToneMappingFallbackReason _toneMappingFallbackReason = ToneMappingFallbackReason.None;
    private bool _toneMappingApplyFailed;
    private bool _hasVideo;
    private VideoRenderState? _lastNotifiedRenderState;
    private volatile IVideoRenderObserver? _renderObserver;
    // S104 C2: serializes UI-thread handle reads with DestroyMpv handle release.
    private readonly object _handleGate = new();
    private readonly SynchronizationContext? _sync;

    private Thread? _thread;
    private MpvSafeHandle? _mpv;

    private bool HasMpvHandle => _mpv is { IsInvalid: false, IsClosed: false };

    private nint EngineMpvHandle => _mpv is { IsInvalid: false, IsClosed: false } h ? h.DangerousGetHandle() : nint.Zero;

    private T WithMpvHandle<T>(T fallback, Func<nint, T> read)
    {
        lock (_handleGate)
        {
            var mpv = _mpv;
            if (mpv is null || mpv.IsInvalid || mpv.IsClosed)
            {
                return fallback;
            }

            var addedRef = false;
            try
            {
                mpv.DangerousAddRef(ref addedRef);
                if (!addedRef)
                {
                    return fallback;
                }

                var raw = mpv.DangerousGetHandle();
                if (raw == nint.Zero)
                {
                    return fallback;
                }

                return read(raw);
            }
            catch (ObjectDisposedException)
            {
                return fallback;
            }
            finally
            {
                if (addedRef)
                {
                    mpv.DangerousRelease();
                }
            }
        }
    }
    private nint _wid;
    private PlaybackState _state = PlaybackState.Idle;
    private bool _firstFrameRaised;
    private long _seekRequestTs; // RV-01 Soft: Stopwatch ticks of pending seek request; 0 = none.
    private int _seekCount; // K1: seek commands issued within the open _seekRequestTs measurement.
    private long _engineSeekSeq;
    private readonly SeekTraceTracker _seekTrace = new();
    private volatile bool _disposed;
    private int _disposeFlag; // S105: atomic Dispose entry guard
    private string? _pendingOpen;
    private readonly FileTransitionGuard _transition = new();
    private int _volume = 100;
    private string _cscale = CscalePolicy.Lanczos;
    private readonly GpuPreference? _gpuPreference; // A5-a: null = invalid stored value (behaves as Auto)
    private readonly IGpuAdapterProbe? _gpuProbe;
    private bool _gpuAdapterApplied;
    private bool _gpuRetried;
    private bool _gpuDiagOverride = false; // only ever set under DMP_DIAG (explicit init: CS0649 in Release)
    private long _loadGeneration; // A5-a: bumped by Open/Stop/Close/Dispose/retry; stale vo-configured timeouts are ignored
    private long _voDeadlineGeneration;
    private DateTime _voDeadlineUtc = DateTime.MaxValue;
    private DateTime _lastMetricsUtc = DateTime.MinValue;
    private static readonly TimeSpan MetricsInterval = TimeSpan.FromSeconds(2);
    private const int SeekSlowMs = 500;

    // KI-014 Soft: absolute drop counters + Δrate between samples (≠ perceived stutter).
    private long? _prevFrameDrop;
    private long? _prevDecoderDrop;
    private long? _prevVoDrop;
    private DateTime _prevDropSampleUtc = DateTime.MinValue;
#if DMP_DIAG
    // DIAG only: keys injected from diag-mpv.txt, and the 10 s summary window.
    private readonly List<string> _diagAppliedKeys = new();
    private static readonly TimeSpan DiagSummaryInterval = TimeSpan.FromSeconds(10);
    private DateTime _diagSummaryUtc = DateTime.MinValue;
    private long? _diagSummaryDrop;
    private TimeSpan _diagSummaryCpu;
    private string? _diagPolicyAdapter; // gpu-policy-adapter-override (policy only, not an mpv option)
    private bool _diagFaultVo; // gpu-policy-fault=vo (app only)
    private bool _diagFaultInjected;
    private bool _diagFaultIgnoredLogged;
    private string? _diagForceAdapter; // gpu-policy-force-adapter (app only)
    private readonly IReadOnlyList<string>? _diagSearchDirs;
#endif

    public MpvPlaybackEngine(SpikeLogger logger, IPlaybackObserver? observer = null,
        GpuPreference? gpuPreference = GpuPreference.Auto, IGpuAdapterProbe? gpuProbe = null, string? cacheDir = null
#if DMP_DIAG
        , IReadOnlyList<string>? diagSearchDirs = null
#endif
        )
    {
        _cacheDir = cacheDir;
#if DMP_DIAG
        _diagSearchDirs = diagSearchDirs;
#endif
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _gpuPreference = gpuPreference;
        _gpuProbe = gpuProbe;
        Observer = observer;
        _sync = SynchronizationContext.Current;
        RenderHost = new MpvRenderHost(this);
    }

    private readonly string? _cacheDir;
    private readonly HashSet<string> _absentSecurityOptions = new();

    /// <summary>SEC-HEVC-01 (KI-032 mitigation): mpv 0.40.0 default hwdec-codecs minus hevc; HEVC decodes in software.</summary>
    public const string HwdecCodecs = "h264,vc1,vp8,vp9,av1,prores";

    /// <summary>SEC-YTDL-01: defensive pre-init options (no youtube-dl hook, no user/auto scripts).</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> HardeningOptions = new[]
    {
        new KeyValuePair<string, string>("ytdl", "no"),
        new KeyValuePair<string, string>("load-scripts", "no"),
    };

    /// <summary>SEC review: warn text for a failed security option set (null when rc &gt;= 0). Playback is not blocked.</summary>
    public static string? SecurityOptionFailure(string name, int rc, string errorText) =>
        rc >= 0 ? null : $"name={name} rc={rc} error={errorText}";

    /// <summary>B1: warn text for a failed non-security option/setup call (null when rc &gt;= 0). Never blocks initialization.</summary>
    public static string? NonSecurityOptionFailure(string name, int rc, string errorText, string phase) =>
        rc >= 0 ? null : $"name={name} rc={rc} error={errorText} phase={phase}";

    /// <summary>C3: non-security options allowed to be absent in no-Lua libmpv builds (kept separate from security AbsentTolerated).</summary>
    public static readonly IReadOnlyCollection<string> NonSecurityAbsentTolerated = new[] { "osc" };

    public enum NonSecurityOptionResult { Ok, Absent, Failed }

    /// <summary>C3: Absent only for a tolerated non-security option reporting option-not-found; any other rc &lt; 0 is Failed.</summary>
    public static NonSecurityOptionResult ClassifyNonSecurityOption(string name, int rc) =>
        rc >= 0 ? NonSecurityOptionResult.Ok
        : rc == MpvErrorOptionNotFound && NonSecurityAbsentTolerated.Contains(name) ? NonSecurityOptionResult.Absent
        : NonSecurityOptionResult.Failed;

    /// <summary>C3 (P1-1-F1): stale END_FILE is logged once via stale_end_file (info), omitting duplicate LogEndFile.</summary>
    public static bool ShouldLogEndFile(EndFileAction action) => action != EndFileAction.IgnoreStale;

    /// <summary>SEC-YTDL-01d: MPV_ERROR_OPTION_NOT_FOUND.</summary>
    public const int MpvErrorOptionNotFound = -5;

    /// <summary>SEC-YTDL-01d: options allowed to be missing from the bundled libmpv (no Lua: ytdl not registered).</summary>
    public static readonly IReadOnlyCollection<string> AbsentTolerated = new[] { "ytdl" };

    public enum SecurityOptionResult { Ok, Absent, Failed }

    /// <summary>SEC-YTDL-01d: Absent only for a tolerated option reporting option-not-found; any other rc &lt; 0 is Failed.</summary>
    public static SecurityOptionResult ClassifySecurityOption(string name, int rc) =>
        rc >= 0 ? SecurityOptionResult.Ok
        : rc == MpvErrorOptionNotFound && AbsentTolerated.Contains(name) ? SecurityOptionResult.Absent
        : SecurityOptionResult.Failed;

    /// <summary>SEC-YTDL-01d: sec_options value; "absent" only when the set was Absent and readback is null.</summary>
    public static string SecurityOptionDisplay(string? actual, bool absentOnSet) =>
        actual ?? (absentOnSet ? "absent" : "(n/a)");

    /// <summary>DATADIR: mpv cache options rooted at the injected cache dir (none when null).</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> CacheOptions(string? cacheDir) =>
        string.IsNullOrEmpty(cacheDir)
            ? Array.Empty<KeyValuePair<string, string>>()
            : new[]
            {
                new KeyValuePair<string, string>("gpu-shader-cache-dir", Path.Combine(cacheDir, "shaders")),
                new KeyValuePair<string, string>("icc-cache-dir", Path.Combine(cacheDir, "icc")),
            };

    public IPlaybackObserver? Observer { get; set; }

    /// <summary>Phase C-3 additive audio observer. Invoked outside locks.</summary>
    public IAudioControlObserver? AudioObserver
    {
        get => _audioObserver;
        set => _audioObserver = value;
    }

    /// <summary>Phase C-2 additive video render observer. Invoked outside locks.</summary>
    public IVideoRenderObserver? RenderObserver
    {
        get => _renderObserver;
        set => _renderObserver = value;
    }

    public IRenderHost RenderHost { get; }

    /// <summary>True if libmpv-2.dll can be resolved (does not require initialize).</summary>
    public bool TryProbe(out string? detail)
    {
        if (MpvNative.TryProbeLibrary(out var loaded, out var err))
        {
            detail = loaded;
            return true;
        }

        detail = err;
        return false;
    }

    public void Open(string path) => Post(() =>
    {
        _pendingOpen = path;
        _firstFrameRaised = false;
        _transition.OnOpenRequested();
        CancelVoTimer();
        _seekRequestTs = 0;
        CancelActiveSeekTrace();
        ResetDropBaselines();
        SetState(PlaybackState.Opening);
        _logger.Open(path);
        if (!HasMpvHandle)
        {
            if (_wid == nint.Zero)
            {
                return;
            }

            if (!CreateAndInitialize())
            {
                return;
            }
        }

        LoadFile(path);
    });

    /// <summary>A3: transport command state transition is allowed only when libmpv returns rc &gt;= 0.</summary>
    public static bool ShouldApplyCommandState(int rc) => rc >= 0;

    /// <summary>A3: resolves the next playback state for Play/Pause/Stop/Close given libmpv return code.</summary>
    public static PlaybackState ResolveCommandState(PlaybackState current, PlaybackState target, int rc) =>
        ShouldApplyCommandState(rc) ? target : current;

    public void Close() => Post(() =>
    {
        _pendingOpen = null;
        _seekRequestTs = 0;
        CancelActiveSeekTrace();
        _transition.OnStopRequested();
        CancelVoTimer();
        var rc = 0;
        if (HasMpvHandle)
        {
            rc = MpvNative.mpv_command_string(EngineMpvHandle, "stop");
            Check(rc, "stop");
        }

        var next = ResolveCommandState(_state, PlaybackState.Idle, rc);
        if (next != _state)
        {
            SetState(next);
        }
    });

    public void Play() => Post(() =>
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var rc = MpvNative.mpv_set_property_string(EngineMpvHandle, "pause", "no");
        Check(rc, "pause=no");
        var next = ResolveCommandState(_state, PlaybackState.Playing, rc);
        if (next != _state)
        {
            SetState(next);
        }
    });

    public void Pause() => Post(() =>
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var rc = MpvNative.mpv_set_property_string(EngineMpvHandle, "pause", "yes");
        Check(rc, "pause=yes");
        var next = ResolveCommandState(_state, PlaybackState.Paused, rc);
        if (next != _state)
        {
            SetState(next);
        }
    });

    public void Stop() => Post(() =>
    {
        _seekRequestTs = 0;
        CancelActiveSeekTrace();
        _transition.OnStopRequested();
        CancelVoTimer();
        if (!HasMpvHandle)
        {
            return;
        }

        var rc = MpvNative.mpv_command_string(EngineMpvHandle, "stop");
        Check(rc, "stop");
        var next = ResolveCommandState(_state, PlaybackState.Stopped, rc);
        if (next != _state)
        {
            SetState(next);
        }
    });

    public long NextSeekSeq() => Interlocked.Increment(ref _engineSeekSeq);

    public void Seek(double seconds) =>
        SeekInternal(seconds, SeekTraceMode.Default, new SeekTag(0, SeekOrigin.Unknown, 0));

    public void Seek(double seconds, SeekTag tag) =>
        SeekInternal(seconds, SeekTraceMode.Default, tag);

    public void SeekPreview(double seconds, SeekTag tag) =>
        SeekInternal(seconds, SeekTraceMode.Keyframes, tag);

    public void SeekRelative(double deltaSeconds, SeekPrecision precision) =>
        SeekRelativeInternal(deltaSeconds, precision, new SeekTag(0, SeekOrigin.Unknown, 0));

    public void SeekRelative(double deltaSeconds, SeekPrecision precision, SeekTag tag) =>
        SeekRelativeInternal(deltaSeconds, precision, tag);

    private void SeekInternal(double seconds, SeekTraceMode mode, SeekTag tag) => Post(() =>
    {
        var seq = tag.Seq > 0 ? tag.Seq : NextSeekSeq();
        var inputTs = tag.InputTimestamp > 0 ? tag.InputTimestamp : (long?)null;
        if (!HasMpvHandle)
        {
            RecordSeekTrace(new SeekTraceRecord(
                seq, tag.Origin, mode, SeekTraceCmd.Dropped, -1,
                null, seconds, inputTs, System.Diagnostics.Stopwatch.GetTimestamp(),
                null, null, System.Diagnostics.Stopwatch.Frequency, tag.Coalesced, null));
            return;
        }

        var from = ReadEngineTimePos();
        var cmd = mode == SeekTraceMode.Keyframes
            ? string.Create(CultureInfo.InvariantCulture, $"seek {seconds} absolute+keyframes")
            : string.Create(CultureInfo.InvariantCulture, $"seek {seconds} absolute");
        var tCmd = System.Diagnostics.Stopwatch.GetTimestamp();
        var rc = MpvNative.mpv_command_string(EngineMpvHandle, cmd);
        Check(rc, "seek");
        UpdateLegacySeekLatency(rc);
        RecordSeekTrace(new SeekTraceRecord(
            seq, tag.Origin, mode, rc >= 0 ? SeekTraceCmd.Issued : SeekTraceCmd.Failed, rc,
            from, seconds, inputTs, tCmd,
            null, null, System.Diagnostics.Stopwatch.Frequency, tag.Coalesced, null));
    });

    private void SeekRelativeInternal(double deltaSeconds, SeekPrecision precision, SeekTag tag) => Post(() =>
    {
        var seq = tag.Seq > 0 ? tag.Seq : NextSeekSeq();
        var inputTs = tag.InputTimestamp > 0 ? tag.InputTimestamp : (long?)null;
        var mode = precision == SeekPrecision.Keyframe ? SeekTraceMode.Keyframes : SeekTraceMode.Exact;
        if (!HasMpvHandle)
        {
            RecordSeekTrace(new SeekTraceRecord(
                seq, tag.Origin, mode, SeekTraceCmd.Dropped, -1,
                null, null, inputTs, System.Diagnostics.Stopwatch.GetTimestamp(),
                null, null, System.Diagnostics.Stopwatch.Frequency, tag.Coalesced, null));
            return;
        }

        var from = ReadEngineTimePos();
        double? target = from.HasValue ? from.Value + deltaSeconds : null;
        var cmd = string.Create(
            CultureInfo.InvariantCulture,
            $"seek {deltaSeconds} {(precision == SeekPrecision.Keyframe ? "relative+keyframes" : "relative+exact")}");
        var tCmd = System.Diagnostics.Stopwatch.GetTimestamp();
        var rc = MpvNative.mpv_command_string(EngineMpvHandle, cmd);
        Check(rc, "seek");
        UpdateLegacySeekLatency(rc);
        RecordSeekTrace(new SeekTraceRecord(
            seq, tag.Origin, mode, rc >= 0 ? SeekTraceCmd.Issued : SeekTraceCmd.Failed, rc,
            from, target, inputTs, tCmd,
            null, null, System.Diagnostics.Stopwatch.Frequency, tag.Coalesced, null));
    });

    private void UpdateLegacySeekLatency(int rc)
    {
        if (rc >= 0 && (_state is PlaybackState.Playing or PlaybackState.Paused) && _seekRequestTs == 0)
        {
            _seekRequestTs = System.Diagnostics.Stopwatch.GetTimestamp();
            _seekCount = 0;
        }

        _seekCount += rc >= 0 && _seekRequestTs != 0 ? 1 : 0;
    }

    private double? ReadEngineTimePos()
    {
        try
        {
            var raw = MpvNative.GetPropertyAndFree(EngineMpvHandle, "time-pos");
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d)
                ? d
                : null;
        }
        catch
        {
            return null;
        }
    }

    private void RecordSeekTrace(SeekTraceRecord next)
    {
        try
        {
            var immediate = _seekTrace.BeginSeek(next, out var closedPrevious);
            if (closedPrevious is { } prev)
            {
                _logger.Log("info", "seek_trace", SeekTraceFormatter.Format(prev));
            }

            if (immediate is { } imm)
            {
                _logger.Log("info", "seek_trace", SeekTraceFormatter.Format(imm));
            }
        }
        catch
        {
            // Invariant 6: telemetry failure never affects playback.
        }
    }

    private void CancelActiveSeekTrace()
    {
        try
        {
            if (_seekTrace.Cancel() is { } prev)
            {
                _logger.Log("info", "seek_trace", SeekTraceFormatter.Format(prev));
            }
        }
        catch
        {
            // Invariant 6: telemetry failure never affects playback.
        }
    }

    public void SetVolume(int volume) => Post(() =>
    {
        _volume = Math.Clamp(volume, 0, 100);
        if (!HasMpvHandle)
        {
            return;
        }

        Check(
            MpvNative.mpv_set_property_string(EngineMpvHandle, "volume", _volume.ToString(CultureInfo.InvariantCulture)),
            "volume");
    });

    public PlaybackState GetState()
    {
        lock (_stateGate)
        {
            return _state;
        }
    }

    internal void AttachWindow(nint hwnd)
    {
        Post(() =>
        {
            _wid = hwnd;
            if (hwnd == nint.Zero)
            {
                DestroyMpv();
                return;
            }

            if (!HasMpvHandle)
            {
                if (!CreateAndInitialize())
                {
                    return;
                }

                if (_pendingOpen is not null)
                {
                    _transition.OnOpenRequested();
                    LoadFile(_pendingOpen);
                }
            }
            else
            {
                ApplyWid();
            }
        });
    }

    internal void ResizeWindow(int width, int height)
    {
        Post(() =>
        {
            if (_wid == nint.Zero || width <= 0 || height <= 0)
            {
                return;
            }

            const uint swpNoZOrder = 0x0004;
            const uint swpNoMove = 0x0002;
            const uint swpNoActivate = 0x0010;
            NativeMethods.SetWindowPos(_wid, nint.Zero, 0, 0, width, height, swpNoZOrder | swpNoMove | swpNoActivate);
        });
    }


    public void FrameStep(int steps) => Post(() =>
    {
        if (!HasMpvHandle || steps == 0)
        {
            return;
        }

        // Positive = forward, negative = backward (mpv frame-back-step / frame-step).
        for (var i = 0; i < Math.Abs(steps); i++)
        {
            var cmd = steps > 0 ? "frame-step" : "frame-back-step";
            Check(MpvNative.mpv_command_string(EngineMpvHandle, cmd), cmd);
        }
    });

    public void SetMute(bool mute) => Post(() =>
    {
        if (!HasMpvHandle)
        {
            return;
        }

        Check(MpvNative.mpv_set_property_string(EngineMpvHandle, "mute", mute ? "yes" : "no"), "mute");
    });

    public bool GetMute() => WithMpvHandle(false, GetMuteCore);

    private bool GetMuteCore(nint mpv)
    {
        // Best-effort sync read; may be slightly stale vs engine thread.
        var v = MpvNative.GetPropertyAndFree(mpv, "mute");
        return string.Equals(v, "yes", StringComparison.OrdinalIgnoreCase);
    }

    public double GetPosition() => WithMpvHandle(0d, GetPositionCore);

    private double GetPositionCore(nint mpv)
    {
        if (!_transition.AcceptsPositionReads)
        {
            return 0;
        }

        var v = MpvNative.GetPropertyAndFree(mpv, "time-pos");
        return double.TryParse(v, System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
    }

    public double GetDuration() => WithMpvHandle(0d, GetDurationCore);

    private double GetDurationCore(nint mpv)
    {
        if (!_transition.AcceptsPositionReads)
        {
            return 0;
        }

        var v = MpvNative.GetPropertyAndFree(mpv, "duration");
        return double.TryParse(v, System.Globalization.NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
    }

    public double GetBufferedEndSeconds() => WithMpvHandle(0d, GetBufferedEndSecondsCore);

    private double GetBufferedEndSecondsCore(nint mpv)
    {
        if (!_transition.AcceptsPositionReads)
        {
            return 0;
        }

        // S98 KI-030: local file (demuxer-via-network=no) has no meaningful network buffer.
        // Query failure (null/unknown) keeps existing behavior; never assume local.
        var viaNetwork = MpvNative.GetPropertyAndFree(mpv, "demuxer-via-network");
        if (string.Equals(viaNetwork, "no", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        static double Parse(string? s) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;

        var pos = Parse(MpvNative.GetPropertyAndFree(mpv, "time-pos"));
        var cache = Parse(MpvNative.GetPropertyAndFree(mpv, "demuxer-cache-duration"));
        if (cache <= 0)
        {
            cache = Parse(MpvNative.GetPropertyAndFree(mpv, "cache-duration"));
        }

        // Soft (수석): cache=0 → empty (real property). Do not fake buffer from position alone.
        if (cache <= 0)
        {
            return 0;
        }

        var dur = Parse(MpvNative.GetPropertyAndFree(mpv, "duration"));
        var end = pos + cache;
        if (dur > 0)
        {
            end = Math.Min(end, dur);
        }

        return end;
    }

    public IReadOnlyList<MediaTrackInfo> ListTracks() =>
        WithMpvHandle<IReadOnlyList<MediaTrackInfo>>(Array.Empty<MediaTrackInfo>(), ListTracksCore);

    private IReadOnlyList<MediaTrackInfo> ListTracksCore(nint mpv)
    {
        var countRaw = MpvNative.GetPropertyAndFree(mpv, "track-list/count");
        if (!int.TryParse(countRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) || count <= 0)
        {
            return Array.Empty<MediaTrackInfo>();
        }

        var list = new List<MediaTrackInfo>(count);
        for (var i = 0; i < count; i++)
        {
            var type = MpvNative.GetPropertyAndFree(mpv, $"track-list/{i}/type") ?? string.Empty;
            var kind = type.ToLowerInvariant() switch
            {
                "audio" => MediaTrackKind.Audio,
                "sub" or "subtitle" => MediaTrackKind.Subtitle,
                "video" => MediaTrackKind.Video,
                _ => (MediaTrackKind?)null
            };
            if (kind is null)
            {
                continue;
            }

            var idRaw = MpvNative.GetPropertyAndFree(mpv, $"track-list/{i}/id");
            if (!int.TryParse(idRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
            {
                continue;
            }

            var title = MpvNative.GetPropertyAndFree(mpv, $"track-list/{i}/title");
            var lang = MpvNative.GetPropertyAndFree(mpv, $"track-list/{i}/lang");
            var selectedRaw = MpvNative.GetPropertyAndFree(mpv, $"track-list/{i}/selected");
            var selected = string.Equals(selectedRaw, "yes", StringComparison.OrdinalIgnoreCase)
                           || string.Equals(selectedRaw, "true", StringComparison.OrdinalIgnoreCase);
            list.Add(new MediaTrackInfo(kind.Value, id, title, lang, selected));
        }

        return list;
    }

    public void SelectTrack(MediaTrackKind kind, int id) => Post(() =>
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var prop = kind switch
        {
            MediaTrackKind.Audio => "aid",
            MediaTrackKind.Subtitle => "sid",
            MediaTrackKind.Video => "vid",
            _ => null
        };
        if (prop is null)
        {
            return;
        }

        var value = id <= 0 ? "no" : id.ToString(CultureInfo.InvariantCulture);
        Check(MpvNative.mpv_set_property_string(EngineMpvHandle, prop, value), prop);
    });

    public void LoadExternalSubtitle(string path) => Post(() =>
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var escaped = path.Replace("\\", "/", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
        Check(MpvNative.mpv_command_string(EngineMpvHandle, $"sub-add \"{escaped}\""), "sub-add");
    });

    public void SetSubtitleOffset(double seconds) => Post(() =>
    {
        if (!HasMpvHandle)
        {
            return;
        }

        Check(
            MpvNative.mpv_set_property_string(EngineMpvHandle, "sub-delay", seconds.ToString(CultureInfo.InvariantCulture)),
            "sub-delay");
    });

    public void Screenshot(string path) => Post(() =>
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var escaped = path.Replace("\\", "/", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
        Check(MpvNative.mpv_command_string(EngineMpvHandle, $"screenshot-to-file \"{escaped}\""), "screenshot-to-file");
    });


    public MediaInfoBasics GetMediaInfo() =>
        WithMpvHandle(new MediaInfoBasics(null, null, null, null, null, null, null, 0), GetMediaInfoCore);

    private MediaInfoBasics GetMediaInfoCore(nint mpv)
    {
        static int? ParseInt(string? s) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;

        static double ParseDouble(string? s) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;

        var path = MpvNative.GetPropertyAndFree(mpv, "path");
        var title = MpvNative.GetPropertyAndFree(mpv, "media-title");
        var format = MpvNative.GetPropertyAndFree(mpv, "file-format");
        var vcodec = MpvNative.GetPropertyAndFree(mpv, "video-codec");
        var acodec = MpvNative.GetPropertyAndFree(mpv, "audio-codec");
        var w = ParseInt(MpvNative.GetPropertyAndFree(mpv, "width"));
        var h = ParseInt(MpvNative.GetPropertyAndFree(mpv, "height"));
        var dur = ParseDouble(MpvNative.GetPropertyAndFree(mpv, "duration"));
        return new MediaInfoBasics(path, title, format, vcodec, acodec, w, h, dur);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposeFlag, 1) != 0)
        {
            return;
        }

        _disposed = true;
        Interlocked.Increment(ref _loadGeneration);
        _cts.Cancel();
        _wake.Set();
        if (_thread is { IsAlive: true } && Thread.CurrentThread != _thread)
        {
            if (!_thread.Join(TimeSpan.FromSeconds(3)))
            {
                // S102: event thread still alive; skip native destroy and handle disposal to avoid use-after-free.
                _logger.Log("warn", "dispose_join_timeout", "event thread did not exit within 3s; skipped DestroyMpv");
                // P1-3-F1: mark the handle invalid so GC/process-exit finalization never calls mpv_terminate_destroy
                // while the hung native thread is still alive.
                lock (_handleGate)
                {
                    _mpv?.SetHandleAsInvalid();
                }
                return;
            }
        }

        DestroyMpv();
        _wake.Dispose();
        _cts.Dispose();
    }

    private void EnsureThread()
    {
        if (_thread is { IsAlive: true })
        {
            return;
        }

        _thread = new Thread(EngineLoop)
        {
            IsBackground = true,
            Name = "mpv-engine"
        };
        _thread.Start();
    }

    private void Post(Action action)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureThread();
        _queue.Enqueue(action);
        try
        {
            _wake.Set();
        }
        catch (ObjectDisposedException)
        {
            // S106: Dispose raced after ThrowIf; engine is shutting down, drop the wake.
        }
    }

    private void EngineLoop()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                while (_queue.TryDequeue(out var work))
                {
                    try
                    {
                        work();
                    }
                    catch (Exception ex)
                    {
                        RaiseError("engine.command", ex.Message, recoverable: true);
                    }
                }

                PumpEvents();
                CheckVoConfiguredTimeout();
                MaybeLogPeriodicMetrics();
                _wake.WaitOne(50);
            }
        }
        catch (Exception ex)
        {
            RaiseError("engine.loop", ex.Message, recoverable: false);
        }
        finally
        {
            DestroyMpv();
        }
    }

    private bool CreateAndInitialize()
    {
        if (!MpvNative.TryProbeLibrary(out var loaded, out var probeError))
        {
            RaiseError("native.missing", probeError ?? "libmpv-2.dll missing", recoverable: false);
            SetState(PlaybackState.Error);
            return false;
        }

        _logger.Log("info", "native_loaded", loaded ?? "");

        MpvSafeHandle created;
        try
        {
            created = MpvSafeHandle.Create();
            _cscale = CscalePolicy.Lanczos;
        }
        catch (DllNotFoundException ex)
        {
            RaiseError("native.missing", ex.Message, recoverable: false);
            SetState(PlaybackState.Error);
            return false;
        }
        catch (Exception ex)
        {
            RaiseError("mpv.create", ex.Message, recoverable: false);
            SetState(PlaybackState.Error);
            return false;
        }

        if (created.IsInvalid)
        {
            created.Dispose();
            RaiseError("mpv.create", "mpv_create returned null", recoverable: false);
            SetState(PlaybackState.Error);
            return false;
        }

        lock (_handleGate)
        {
            _mpv = created;
        }

        ApplyWid();
        SetOptionChecked("hwdec", "d3d11va,d3d11va-copy,no", "pre_init");
        _absentSecurityOptions.Clear();
        SetSecurityOption("hwdec-codecs", HwdecCodecs);
        foreach (var opt in HardeningOptions)
        {
            SetSecurityOption(opt.Key, opt.Value);
        }
        SetOptionChecked("vo", "gpu-next,gpu", "pre_init");
        // S100 frame-drop: cheaper downscale filter for oversized video (timing/queue unchanged).
        SetOptionChecked("dscale", "bilinear", "pre_init");
        SetOptionChecked("gpu-context", HardwareAccelPolicy.GpuContext, "pre_init");
        SetOptionChecked("keep-open", "yes", "pre_init");
        SetOptionChecked("osc", "no", "pre_init");
        SetOptionChecked("input-default-bindings", "no", "pre_init");
        SetOptionChecked("input-vo-keyboard", "no", "pre_init");
        SetOptionChecked("terminal", "no", "pre_init");
#if DMP_DIAG
        RequestLogMessagesChecked("v"); // DIAG: verbose for d3d11 "Device Name:" (only matching lines are logged)
#else
        RequestLogMessagesChecked("info");
#endif
        foreach (var opt in CacheOptions(_cacheDir))
        {
            // mpv creates these dirs on first write; the app does not pre-create them.
            SetOptionChecked(opt.Key, opt.Value, "pre_init_cache");
        }
#if DMP_DIAG
        var diag = ApplyDiagOptions(); // after the hard-coded options so injected values win
        _gpuDiagOverride = diag.Accepted.Any(p => p.Key == "d3d11-adapter");
        _diagPolicyAdapter = diag.PolicyAdapterOverride;
        _diagFaultVo = diag.PolicyFaultVo;
        _diagForceAdapter = diag.PolicyForceAdapter;
#endif
        ApplyGpuPolicy();

        var init = MpvNative.mpv_initialize(EngineMpvHandle);
        if (init < 0)
        {
            RaiseError("mpv.init", MpvNative.GetErrorString(init), recoverable: false);
            DestroyMpv();
            SetState(PlaybackState.Error);
            return false;
        }

        ObservePropertyChecked(1, "pause", MpvFormat.Flag);
        ObservePropertyChecked(2, "hwdec-current", MpvFormat.String);
        ObservePropertyChecked(3, "eof-reached", MpvFormat.Flag);
        ObservePropertyChecked(4, "osd-dimensions", MpvFormat.None);
        ObservePropertyChecked(5, "audio-device-list", MpvFormat.None);
        ObservePropertyChecked(6, "current-ao", MpvFormat.String);
        ObservePropertyChecked(7, "current-vo", MpvFormat.None);
        ObservePropertyChecked(8, "video-params", MpvFormat.None);
        ObservePropertyChecked(9, "video-target-params", MpvFormat.None);
        SetPropertyChecked("volume", _volume.ToString(CultureInfo.InvariantCulture), "post_init");
        HandleAudioDeviceListRaw(MpvNative.GetPropertyAndFree(EngineMpvHandle, "audio-device-list"));
        ApplyPendingSoundPresetOnEngineThread();
        RefreshRenderStateOnEngineThread(reapplyOnRendererChange: false);
        ApplyPendingToneMappingOnEngineThread();
        _logger.Log("info", "sec_options", $"ytdl={ReadSecurityOption("ytdl")} load-scripts={ReadSecurityOption("load-scripts")} hwdec-codecs={ReadSecurityOption("hwdec-codecs")}");
#if DMP_DIAG
        LogDiagOptions(diag);
#endif
        LogRenderPath("after_init");
        return true;
    }

    private void SetSecurityOption(string name, string value)
    {
        var rc = MpvNative.mpv_set_option_string(EngineMpvHandle, name, value);
        switch (ClassifySecurityOption(name, rc))
        {
            case SecurityOptionResult.Absent:
                _absentSecurityOptions.Add(name);
                _logger.Log("info", "sec_option_absent", $"name={name} rc={rc}");
                break;
            case SecurityOptionResult.Failed:
                _logger.Log("warn", "sec_option_failed", SecurityOptionFailure(name, rc, MpvNative.GetErrorString(rc)) ?? string.Empty);
                break;
        }
    }

    private string ReadSecurityOption(string name) =>
        SecurityOptionDisplay(MpvNative.GetPropertyAndFree(EngineMpvHandle, name), _absentSecurityOptions.Contains(name));

    private int LogNonSecurityFailure(string name, int rc, string phase)
    {
        switch (ClassifyNonSecurityOption(name, rc))
        {
            case NonSecurityOptionResult.Absent:
                _logger.Log("info", "option_absent", $"name={name} rc={rc} phase={phase}");
                break;
            case NonSecurityOptionResult.Failed:
                if (NonSecurityOptionFailure(name, rc, MpvNative.GetErrorString(rc), phase) is { } msg)
                {
                    _logger.Log("warn", "option_set_failed", msg);
                }
                break;
        }

        return rc;
    }

    private int SetOptionChecked(string name, string value, string phase) =>
        LogNonSecurityFailure(name, MpvNative.mpv_set_option_string(EngineMpvHandle, name, value), phase);

    private int SetPropertyChecked(string name, string value, string phase) =>
        LogNonSecurityFailure(name, MpvNative.mpv_set_property_string(EngineMpvHandle, name, value), phase);

    private int ObservePropertyChecked(ulong replyUserdata, string name, int format) =>
        LogNonSecurityFailure(name, MpvNative.mpv_observe_property(EngineMpvHandle, replyUserdata, name, format), "observe");

    private int RequestLogMessagesChecked(string minLevel) =>
        LogNonSecurityFailure("log-level", MpvNative.mpv_request_log_messages(EngineMpvHandle, minLevel), "log_level");

    private void ApplyWid()
    {
        if (!HasMpvHandle || _wid == nint.Zero)
        {
            return;
        }

        var wid = _wid.ToInt64().ToString(CultureInfo.InvariantCulture);
        SetOptionChecked("wid", wid, "wid");
        SetPropertyChecked("wid", wid, "wid");
    }

    private void LoadFile(string path)
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var escaped = path.Replace("\\", "/", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
        var cmd = $"loadfile \"{escaped}\" replace";
        var rc = MpvNative.mpv_command_string(EngineMpvHandle, cmd);
        if (rc < 0)
        {
            RaiseError("open.failed", MpvNative.GetErrorString(rc), recoverable: true);
            SetState(PlaybackState.Error);
        }
    }

    private void PumpEvents()
    {
        if (!HasMpvHandle)
        {
            return;
        }

        for (var i = 0; i < 32; i++)
        {
            var ptr = MpvNative.mpv_wait_event(EngineMpvHandle, 0);
            if (ptr == nint.Zero)
            {
                break;
            }

            var evt = Marshal.PtrToStructure<MpvEvent>(ptr);
            if (evt.event_id == MpvEventIds.None)
            {
                break;
            }

            HandleEvent(evt);
        }
    }

    private void HandleEvent(MpvEvent evt)
    {
        switch (evt.event_id)
        {
            case MpvEventIds.Shutdown:
                DestroyMpv();
                SetState(PlaybackState.Idle);
                break;
            case MpvEventIds.StartFile:
                if (evt.data != nint.Zero)
                {
                    var start = Marshal.PtrToStructure<MpvEventStartFile>(evt.data);
                    _transition.OnStartFile(start.playlist_entry_id);
                    _logger.Log("info", "mpv_event", $"id={evt.event_id} name=start_file state={_state} entry={start.playlist_entry_id}");
                }
                else
                {
                    LogUnhandledEvent(evt.event_id);
                }
                break;
            case MpvEventIds.FileLoaded:
                if (!_transition.OnFileLoaded())
                {
                    _logger.Log("info", "stale_file_loaded", $"active={_transition.ActiveEntryId?.ToString(CultureInfo.InvariantCulture) ?? "none"} state={_state}");
                    break;
                }
#if DMP_DIAG
                // gpu-policy-fault=vo: first file-loaded with the policy adapter applied -> one real VO fallback.
                if (_diagFaultVo && !_diagFaultInjected && _gpuAdapterApplied && !_gpuRetried && !_firstFrameRaised)
                {
                    _diagFaultInjected = true;
                    _logger.Log("warn", "gpu_fault", "fault=injected stage=vo");
                    if (TryGpuFallback(GpuFailureStage.Vo))
                    {
                        break;
                    }
                }
                else if (_diagFaultVo && !_diagFaultInjected && !_diagFaultIgnoredLogged
                    && DiagMpvOptions.FaultIgnoredReason(_gpuAdapterApplied, _gpuRetried, _firstFrameRaised) is string faultReason)
                {
                    _diagFaultIgnoredLogged = true;
                    _logger.Log("warn", "gpu_fault", $"fault=ignored reason={faultReason}");
                }
#endif
                SetState(PlaybackState.Playing);
                ReverifySoundPresetOnFileLoaded();
                RefreshRenderStateOnEngineThread(reapplyOnRendererChange: true);
                ArmVoConfiguredTimeout();
                break;
            case MpvEventIds.EndFile:
                // S103 + B2: isolate stale END_FILE by playlist_entry_id / AwaitingStart before S103 mapping.
                var end = ReadEndFile(evt.data);
                var endAction = _transition.ClassifyEndFile(end?.playlist_entry_id, end?.reason ?? -1);
                if (!ShouldLogEndFile(endAction))
                {
                    var entryText = end?.playlist_entry_id.ToString(CultureInfo.InvariantCulture) ?? "none";
                    var activeText = _transition.ActiveEntryId?.ToString(CultureInfo.InvariantCulture) ?? "none";
                    var reasonText = end is { } e ? $"{EndFileReasonName(e.reason)}({e.reason})" : "none";
                    var errorText = end is { } err ? err.error.ToString(CultureInfo.InvariantCulture) : "0";
                    _logger.Log("info", "stale_end_file", $"reason={reasonText} error={errorText} entry={entryText} active={activeText}");
                    break;
                }

                LogEndFile(end);

                if (end is { reason: 4 } failed)
                {
                    if (TryGpuFallback(GpuFallbackPolicy.StageForEndFileError(failed.error)))
                    {
                        break;
                    }

                    RaiseError("playback.end_error", MpvNative.GetErrorString(failed.error), recoverable: true);
                    SetState(PlaybackState.Error);
                }
                else if (end is null || end.Value.reason is not (2 or 3 or 5))
                {
                    SetState(PlaybackState.Ended);
                }
                break;
            case MpvEventIds.VideoReconfig:
                LogUnhandledEvent(evt.event_id);
                ApplyCscalePolicy(logDecision: true);
                break;
            case MpvEventIds.Seek:
                LogUnhandledEvent(evt.event_id);
                _seekTrace.OnSeekEvent(System.Diagnostics.Stopwatch.GetTimestamp());
                break;
            case MpvEventIds.PlaybackRestart:
                LogSeekLatency();
                LogSeekTraceRestart();
                if (_transition.OnPlaybackRestart())
                {
                    MaybeFirstFrame();
                }
                break;
            case MpvEventIds.LogMessage:
                if (evt.data != nint.Zero)
                {
                    var logPrefix = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(evt.data, 0));
                    var logText = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(evt.data, 2 * nint.Size));
                    HandleAudioFailureLog(logPrefix, logText);
#if DMP_DIAG
                    // mpv_event_log_message { prefix, level, text, log_level }: log only d3d11 "Device Name:" lines.
                    if (DiagMpvOptions.TryParseDeviceName(logText, out var deviceName))
                    {
                        _logger.Log("info", "gpu_device", $"name={PathMask.MaskText(deviceName)}");
                    }
#endif
                }
                break;
            case MpvEventIds.PropertyChange:
                HandlePropertyChange(evt.data);
                break;
            default:
                LogUnhandledEvent(evt.event_id);
                break;
        }
    }

    private void HandlePropertyChange(nint data)
    {
        if (data == nint.Zero)
        {
            return;
        }

        var prop = Marshal.PtrToStructure<MpvEventProperty>(data);
        var name = MpvNative.PtrToUtf8(prop.name);
        if (string.Equals(name, "hwdec-current", StringComparison.Ordinal))
        {
            ReportHwdec();
            ApplyCscalePolicy(); // hw-pixelformat may be filled late, after VideoReconfig
        }
        else if (string.Equals(name, "osd-dimensions", StringComparison.Ordinal))
        {
            ApplyCscalePolicy();
        }
        else if (string.Equals(name, "pause", StringComparison.Ordinal) && _state is PlaybackState.Playing or PlaybackState.Paused)
        {
            var paused = MpvNative.GetPropertyAndFree(EngineMpvHandle, "pause");
            if (string.Equals(paused, "yes", StringComparison.OrdinalIgnoreCase))
            {
                SetState(PlaybackState.Paused);
            }
            else
            {
                SetState(PlaybackState.Playing);
            }
        }
        else if (string.Equals(name, "eof-reached", StringComparison.Ordinal)
                 && string.Equals(MpvNative.GetPropertyAndFree(EngineMpvHandle, "eof-reached"), "yes", StringComparison.OrdinalIgnoreCase))
        {
            _logger.Log("info", "eof_reached", $"pos={MpvNative.GetPropertyAndFree(EngineMpvHandle, "time-pos") ?? "(n/a)"} state={_state}");
        }
        else if (string.Equals(name, "audio-device-list", StringComparison.Ordinal))
        {
            HandleAudioDeviceListRaw(MpvNative.GetPropertyAndFree(EngineMpvHandle, "audio-device-list"));
        }
        else if (string.Equals(name, "current-ao", StringComparison.Ordinal))
        {
            var ao = MpvNative.GetPropertyAndFree(EngineMpvHandle, "current-ao");
            _logger.Log("info", "audio_ao_changed", $"active={(!string.IsNullOrWhiteSpace(ao) ? "yes" : "no")}");
        }
        else if (string.Equals(name, "current-vo", StringComparison.Ordinal))
        {
            RefreshRenderStateOnEngineThread(reapplyOnRendererChange: true);
        }
        else if (string.Equals(name, "video-params", StringComparison.Ordinal))
        {
            RefreshRenderStateOnEngineThread(reapplyOnRendererChange: true);
        }
        else if (string.Equals(name, "video-target-params", StringComparison.Ordinal))
        {
            RefreshRenderStateOnEngineThread(reapplyOnRendererChange: true);
        }
    }

    // A5-b: the only place cscale is set. Re-evaluated on VideoReconfig, window resize (osd-dimensions) and hwdec-current change.
    private void ApplyCscalePolicy(bool logDecision = false)
    {
        int P(string n) => int.TryParse(MpvNative.GetPropertyAndFree(EngineMpvHandle, n), out var v) ? v : 0;
        var dispW = P("osd-dimensions/w") - P("osd-dimensions/ml") - P("osd-dimensions/mr");
        var dispH = P("osd-dimensions/h") - P("osd-dimensions/mt") - P("osd-dimensions/mb");
        int srcW = P("video-params/w"), srcH = P("video-params/h");
        var swFmt = MpvNative.GetPropertyAndFree(EngineMpvHandle, "video-params/pixelformat");
        var hwFmt = MpvNative.GetPropertyAndFree(EngineMpvHandle, "video-params/hw-pixelformat");
        var shift = CscalePolicy.ChromaShift(CscalePolicy.EffectivePixelFormat(hwFmt, swFmt));
        var next = CscalePolicy.Decide(dispW, dispH, srcW, srcH, shift);
        var chroma = $"{CscalePolicy.ChromaSize(srcW, shift)}x{CscalePolicy.ChromaSize(srcH, shift)}";
#if DMP_DIAG
        if (DiagMpvOptions.OverridesCscale(_diagAppliedKeys))
        {
            if (logDecision)
            {
                _logger.Log("info", "cscale_decision", $"decision=diag_override policy={next} cscale={MpvNative.GetPropertyAndFree(EngineMpvHandle, "cscale") ?? "(n/a)"} override=1");
            }

            return;
        }
#endif
        if (logDecision)
        {
            string G(string n) => MpvNative.GetPropertyAndFree(EngineMpvHandle, n) ?? "(n/a)";
            _logger.Log("info", "cscale_decision", $"decision={next} cur={_cscale} disp={dispW}x{dispH} chroma={chroma} pixelformat={swFmt ?? "(n/a)"} "
                + $"hw-pixelformat={hwFmt ?? "(n/a)"} scale={G("scale")} cscale={G("cscale")} dscale={G("dscale")} hwdec-current={G("hwdec-current")}");
        }

        if (next == _cscale || MpvNative.mpv_set_property_string(EngineMpvHandle, "cscale", next) < 0)
        {
            return;
        }

        _logger.Log("info", "cscale_policy", $"from={_cscale} to={next} disp={dispW}x{dispH} chroma={chroma}");
        _cscale = next;
    }

    // A5-a: the only place d3d11-adapter is set by policy (pre-init). A DIAG d3d11-adapter disables the policy.
    private void ApplyGpuPolicy()
    {
        var pref = _gpuPreference?.ToString() ?? "invalid";
#if DMP_DIAG
        if (_gpuDiagOverride)
        {
            _logger.Log("info", "gpu_policy", $"pref={pref} adapter=none reason=diag_override");
            return;
        }
#endif

        var probe = _gpuPreference == GpuPreference.HighPerformance ? _gpuProbe?.Probe() ?? GpuAdapterList.ProbeFailed : GpuAdapterList.ProbeFailed;
        var decision = GpuAdapterPolicy.Decide(_gpuPreference, probe.HighPerformanceOrder, probe.DefaultAdapter, probe.Failed);
#if DMP_DIAG
        // Override only replaces an adapter the policy chose; fallback/retry path unchanged.
        (decision, var overrideIgnored) = DiagMpvOptions.ApplyAdapterOverride(decision, _diagPolicyAdapter);
        if (overrideIgnored)
        {
            _logger.Log("info", "gpu_policy", $"pref={pref} reason={decision.Reason} ignored=no_policy_adapter");
        }

        if (_gpuPreference == GpuPreference.HighPerformance)
        {
            _logger.Log("info", "gpu_probe", DiagMpvOptions.FormatProbe(probe.HighPerformanceOrder, probe.DefaultAdapter, probe.Failed,
                probe.DiagHighPerformanceVendorIds, probe.DiagDefaultVendorId));
        }

        decision = DiagMpvOptions.ApplyForceAdapter(decision, _diagForceAdapter);
#endif
        if (decision.Adapter is not null)
        {
            _gpuAdapterApplied = SetOptionChecked("d3d11-adapter", decision.Adapter, "gpu_policy") >= 0;
        }

        _logger.Log("info", "gpu_policy", $"pref={pref} adapter={decision.Adapter ?? "none"} reason={decision.Reason}");
    }

    private void CancelVoTimer()
    {
        Interlocked.Increment(ref _loadGeneration);
        _voDeadlineUtc = DateTime.MaxValue;
    }

    private void ArmVoConfiguredTimeout()
    {
        if (!_gpuAdapterApplied || !HasMpvHandle)
        {
            return;
        }

        var vid = MpvNative.GetPropertyAndFree(EngineMpvHandle, "vid");
        if (string.IsNullOrEmpty(vid) || string.Equals(vid, "no", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _voDeadlineGeneration = Interlocked.Read(ref _loadGeneration);
        _voDeadlineUtc = DateTime.UtcNow + GpuFallbackPolicy.VoConfiguredTimeout;
    }

    private void CheckVoConfiguredTimeout()
    {
        if (_voDeadlineUtc == DateTime.MaxValue || DateTime.UtcNow < _voDeadlineUtc)
        {
            return;
        }

        _voDeadlineUtc = DateTime.MaxValue;
        if (!HasMpvHandle || !GpuFallbackPolicy.IsTimeoutCurrent(_voDeadlineGeneration, Interlocked.Read(ref _loadGeneration))
            || string.Equals(MpvNative.GetPropertyAndFree(EngineMpvHandle, "vo-configured"), "yes", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Diagnostic only: a timeout never retries (only end_file error -15 does). Deadline is cleared above, so this logs once.
        _logger.Log("warn", "gpu_policy", "vo_timeout=1 retry=0");
    }

    private bool TryGpuFallback(GpuFailureStage stage)
    {
        if (!_gpuAdapterApplied || _pendingOpen is null || !HasMpvHandle
            || !GpuFallbackPolicy.ShouldRetry(_gpuPreference, stage, _gpuRetried, _firstFrameRaised, _gpuDiagOverride))
        {
            return false;
        }

        _gpuRetried = true;
        _gpuAdapterApplied = false;
        _logger.Log("warn", "gpu_policy", "fallback=1 reason=vo_init_failed");
        SetPropertyChecked("d3d11-adapter", "", "gpu_policy");
        _transition.OnOpenRequested();
        CancelVoTimer();
        SetState(PlaybackState.Opening);
        LoadFile(_pendingOpen);
        return true;
    }

    private void MaybeFirstFrame()
    {
        if (_firstFrameRaised)
        {
            return;
        }

        _firstFrameRaised = true;
#if DMP_DIAG
        // Summary window baseline restarts at first frame, the same signal that starts the seek-script runner.
        _diagSummaryUtc = DateTime.MinValue;
#endif
        _logger.FirstFrame();
        Raise(o => o.OnFirstFrame());
        LogRenderPath("first_frame");
        ReportHwdec();
    }

    private void LogUnhandledEvent(int id)
    {
        var name = id switch
        {
            6 => "start_file",
            11 => "idle",
            17 => "video_reconfig",
            18 => "audio_reconfig",
            20 => "seek",
            _ => "other",
        };
        _logger.Log("info", "mpv_event", $"id={id} name={name} state={_state}");
    }

    private static MpvEventEndFile? ReadEndFile(nint data) =>
        data == nint.Zero ? null : Marshal.PtrToStructure<MpvEventEndFile>(data);

    private static string EndFileReasonName(int reason) => reason switch
    {
        0 => "eof",
        2 => "stop",
        3 => "quit",
        4 => "error",
        5 => "redirect",
        _ => "unknown",
    };

    private void LogEndFile(MpvEventEndFile? end)
    {
        if (end is not { } e)
        {
            return;
        }

        var name = EndFileReasonName(e.reason);
        _logger.Log(e.reason == 4 ? "warn" : "info", "end_file", $"reason={name}({e.reason}) error={e.error} state={_state}");
    }

    private void LogSeekLatency()
    {
        if (_seekRequestTs == 0)
        {
            return;
        }

        var ms = (System.Diagnostics.Stopwatch.GetTimestamp() - _seekRequestTs) * 1000L / System.Diagnostics.Stopwatch.Frequency;
        _seekRequestTs = 0;
        var slow = ms >= SeekSlowMs;
        var hwdec = MpvNative.GetPropertyAndFree(EngineMpvHandle, "hwdec-current") ?? "(unknown)";
        _logger.Log(slow ? "warn" : "info", "seek_latency", $"ms={ms} slow={slow} seeks={_seekCount} hwdec-current={hwdec}");
    }

    private void LogSeekTraceRestart()
    {
        try
        {
            if (_seekTrace.OnPlaybackRestart(System.Diagnostics.Stopwatch.GetTimestamp()) is { } done)
            {
                _logger.Log("info", "seek_trace", SeekTraceFormatter.Format(done));
            }
        }
        catch
        {
            // Invariant 6: telemetry failure never affects playback.
        }
    }

    /// <summary>Logs vo / gpu-context / hwdec-current / frame drops for Windows spike evidence.</summary>
    private void LogRenderPath(string phase) => LogPlaybackMetrics(phase);

    private void MaybeLogPeriodicMetrics()
    {
        PlaybackState state;
        lock (_stateGate)
        {
            state = _state;
        }

        if (state != PlaybackState.Playing || !HasMpvHandle)
        {
            return;
        }

        var now = DateTime.UtcNow;
        if (now - _lastMetricsUtc < MetricsInterval)
        {
            return;
        }

        LogPlaybackMetrics("periodic");
#if DMP_DIAG
        MaybeLogDiagSummary(now);
#endif
    }
#if DMP_DIAG

    private DiagMpvOptions.Result ApplyDiagOptions()
    {
        _diagAppliedKeys.Clear();
        var (path, source) = DiagMpvOptions.ResolveFile(_diagSearchDirs, File.Exists);
        _logger.Log("info", "diag_opts", $"source={source} path={PathMask.Mask(path)}");
        string[] lines;
        try
        {
            lines = path is not null ? File.ReadAllLines(path) : Array.Empty<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.Log("warn", "diag_opts", $"read_error={ex.GetType().Name}");
            lines = Array.Empty<string>();
        }

        var result = DiagMpvOptions.Parse(lines);
        foreach (var (key, value) in result.Accepted)
        {
            if (SetOptionChecked(key, value, "diag") >= 0)
            {
                _diagAppliedKeys.Add(key);
            }
        }

        return result;
    }

    private void LogDiagOptions(DiagMpvOptions.Result result)
    {
        var parts = new List<string>();
        foreach (var (key, value) in result.Accepted)
        {
            var applied = _diagAppliedKeys.Contains(key);
            parts.Add($"{key}=accepted value={value} set={(applied ? "ok" : "failed")} readback={MpvNative.GetPropertyAndFree(EngineMpvHandle, key) ?? "(n/a)"}");
        }

        foreach (var (key, reason) in result.Rejected)
        {
            parts.Add($"{key}=rejected reason={reason}");
        }

        _logger.Log("info", "diag_opts", parts.Count == 0 ? "none" : string.Join(" | ", parts));
    }

    private void MaybeLogDiagSummary(DateTime now)
    {
        var wall = now - _diagSummaryUtc;
        if (_diagSummaryUtc != DateTime.MinValue && wall < DiagSummaryInterval)
        {
            return;
        }

        TimeSpan cpu;
        using (var proc = System.Diagnostics.Process.GetCurrentProcess())
        {
            cpu = proc.TotalProcessorTime;
        }

        long? drop = long.TryParse(MpvNative.GetPropertyAndFree(EngineMpvHandle, "frame-drop-count"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) ? d : null;
        if (_diagSummaryUtc == DateTime.MinValue)
        {
            (_diagSummaryUtc, _diagSummaryDrop, _diagSummaryCpu) = (now, drop, cpu);
            return;
        }

        double? dropRate = drop is long cur && _diagSummaryDrop is long prev && cur >= prev ? (cur - prev) / wall.TotalSeconds : null;
        var voPasses = MpvNative.GetPropertyAndFree(EngineMpvHandle, "vo-passes");
        var freshMs = DiagMpvOptions.SumFreshAvgMs(voPasses);
        var cpuPct = DiagMpvOptions.CpuPercent(cpu - _diagSummaryCpu, wall, Environment.ProcessorCount);
        // vo-drop-rate counts frame-drop-count (VO drops only; decoder drops are not included).
        // vo-passes-fmt=json|other|none is an L2 marker: if fresh-avg-ms stays (n/a) with fmt=other, switch to the node API.
        _logger.Log("info", "diag_summary", $"window={DiagMpvOptions.Fmt(wall.TotalSeconds)}s vo-drop-rate={DiagMpvOptions.Fmt(dropRate)}/s fresh-avg-ms={DiagMpvOptions.Fmt(freshMs)} vo-passes-fmt={DiagMpvOptions.VoPassesFormat(voPasses)} process-cpu={DiagMpvOptions.Fmt(cpuPct)}%");
        (_diagSummaryUtc, _diagSummaryDrop, _diagSummaryCpu) = (now, drop, cpu);
    }
#endif

    private void LogPlaybackMetrics(string phase)
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var now = DateTime.UtcNow;
        _lastMetricsUtc = now;

        var vo = MpvNative.GetPropertyAndFree(EngineMpvHandle, "current-vo")
                 ?? MpvNative.GetPropertyAndFree(EngineMpvHandle, "vo")
                 ?? "(unknown)";
        var gpuContext = MpvNative.GetPropertyAndFree(EngineMpvHandle, "gpu-context") ?? "(unknown)";
        var hwdec = MpvNative.GetPropertyAndFree(EngineMpvHandle, "hwdec-current") ?? "(unknown)";
        var frameDropRaw = MpvNative.GetPropertyAndFree(EngineMpvHandle, "frame-drop-count")
                           ?? MpvNative.GetPropertyAndFree(EngineMpvHandle, "drop-frame-count");
        var decoderDropRaw = MpvNative.GetPropertyAndFree(EngineMpvHandle, "decoder-frame-drop-count");
        var voDropRaw = MpvNative.GetPropertyAndFree(EngineMpvHandle, "vo-delayed-frame-count");

        var frameDrop = frameDropRaw ?? "(n/a)";
        var decoderDrop = decoderDropRaw ?? "(n/a)";
        var voDrop = voDropRaw ?? "(n/a)";
        var deltaPart = FormatDropDeltas(now, frameDropRaw, decoderDropRaw, voDropRaw);

        // S72 diagnostics: extra render_path items, omitted when mpv cannot read them (vo-delayed-frame-count is already vo-drop).
        foreach (var key in new[] { "container-fps", "estimated-vf-fps", "display-fps", "video-params/w", "video-params/h", "video-params/pixelformat", "video-sync", "avsync", "mistimed-frame-count",
                                  "video-codec", "estimated-display-fps", "vsync-jitter", "display-sync-active", "dwidth", "dheight", "osd-dimensions/w", "osd-dimensions/h", "hwdec-interop",
                                  "video-params/hw-pixelformat", "scale", "cscale", "dscale" })
        {
            var val = MpvNative.GetPropertyAndFree(EngineMpvHandle, key);
            if (val != null)
            {
                deltaPart += $" {key}={val}";
            }
        }

        _logger.Log(
            "info",
            "render_path",
            $"phase={phase} vo={vo} gpu-context={gpuContext} hwdec-current={hwdec} "
            + $"frame-drop={frameDrop} decoder-drop={decoderDrop} vo-drop={voDrop}{deltaPart}");
    }

    private void ResetDropBaselines()
    {
        _prevFrameDrop = null;
        _prevDecoderDrop = null;
        _prevVoDrop = null;
        _prevDropSampleUtc = DateTime.MinValue;
    }

    /// <summary>
    /// KI-014 Soft: log Δ and /s rate between samples. Cumulative frame-drop-count is not stutter.
    /// </summary>
    private string FormatDropDeltas(DateTime now, string? frameRaw, string? decoderRaw, string? voRaw)
    {
        static bool TryParseLong(string? s, out long v) =>
            long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);

        var hasPrev = _prevDropSampleUtc != DateTime.MinValue
                      && _prevFrameDrop.HasValue;
        var dt = hasPrev ? (now - _prevDropSampleUtc).TotalSeconds : 0;

        string FormatOne(string name, string? raw, long? prev)
        {
            if (!TryParseLong(raw, out var cur) || !hasPrev || prev is null || dt <= 0)
            {
                return $" {name}-delta=(n/a) {name}-rate=(n/a)";
            }

            var d = cur - prev.Value;
            var reset = d < 0; // K1: mpv resets drop counters on seek; report current value instead.
            d = reset ? cur : d;
            var rate = d / dt;
            return $" {name}-delta={d.ToString(CultureInfo.InvariantCulture)}"
                   + $" {name}-rate={rate.ToString("0.###", CultureInfo.InvariantCulture)}/s{(reset ? $" {name}-reset=1" : "")}";
        }

        var part = FormatOne("frame-drop", frameRaw, _prevFrameDrop)
                   + FormatOne("decoder-drop", decoderRaw, _prevDecoderDrop)
                   + FormatOne("vo-drop", voRaw, _prevVoDrop);

        if (TryParseLong(frameRaw, out var fd))
        {
            _prevFrameDrop = fd;
        }

        if (TryParseLong(decoderRaw, out var dd))
        {
            _prevDecoderDrop = dd;
        }

        if (TryParseLong(voRaw, out var vd))
        {
            _prevVoDrop = vd;
        }

        _prevDropSampleUtc = now;
        return part;
    }

    private void ReportHwdec()
    {
        if (!HasMpvHandle)
        {
            return;
        }

        var current = MpvNative.GetPropertyAndFree(EngineMpvHandle, "hwdec-current") ?? "unknown";
        var active = !string.Equals(current, "no", StringComparison.OrdinalIgnoreCase)
                     && !string.Equals(current, "none", StringComparison.OrdinalIgnoreCase)
                     && !string.IsNullOrWhiteSpace(current)
                     && !string.Equals(current, "unknown", StringComparison.OrdinalIgnoreCase);
        var reason = active
            ? $"hwdec-current={current}"
            : $"hwdec-current={current} (software/inactive)";
        Raise(o => o.OnHardwareAccelChanged(active, reason));
        if (active)
        {
            _logger.HwdecActive(reason);
        }
        else
        {
            _logger.HwdecFallback(reason);
        }
    }

    private void SetState(PlaybackState state)
    {
        lock (_stateGate)
        {
            if (_state == state)
            {
                return;
            }

            _state = state;
        }

        _logger.State(state.ToString());
        Raise(o => o.OnStateChanged(state));
        if (HasMpvHandle)
        {
            LogPlaybackMetrics($"state:{state}");
        }
    }

    private void RaiseError(string code, string message, bool recoverable)
    {
        _logger.Error(code, message, recoverable);
        Raise(o => o.OnError(code, message, recoverable));
    }

    // --- Phase C-3: IAudioControl ---

    public AudioPreset SetSoundPreset(AudioPreset preset)
    {
        if (_disposed)
        {
            return AudioPreset.Off;
        }

        var normalized = Enum.IsDefined(preset) ? preset : AudioPreset.Off;
        if (!HasMpvHandle)
        {
            lock (_audioGate)
            {
                _requestedPreset = normalized;
                _pendingPreset = normalized;
                _effectivePreset = normalized;
                _filterFailed = false;
            }

            return normalized;
        }

        return ApplySoundPresetWithHandle(normalized, stage: "set");
    }

    public AudioControlState GetAudioControlState()
    {
        AudioPreset req;
        AudioPreset eff;
        bool failed;
        bool unavailable;
        lock (_audioGate)
        {
            req = _requestedPreset;
            eff = _effectivePreset;
            failed = _filterFailed;
            unavailable = _audioDeviceMonitor.IsUnavailable;
        }

        var playbackState = GetState();
        var hasAudio = HasMpvHandle
            && playbackState is not (PlaybackState.Idle or PlaybackState.Stopped)
            && ListTracks().Any(t => t.Kind == MediaTrackKind.Audio);

        return new AudioControlState(
            RequestedPreset: req,
            EffectivePreset: eff,
            FilterFailed: failed,
            OutputUnavailable: unavailable,
            CurrentOutputDescription: null,
            HasAudioTrack: hasAudio,
            PlaybackState: playbackState);
    }

    public IReadOnlyList<AudioDeviceInfo> ListAudioDevices()
    {
        lock (_audioGate)
        {
            return _audioDeviceMonitor.CurrentDevices;
        }
    }

    private void ApplyPendingSoundPresetOnEngineThread()
    {
        AudioPreset? pending;
        lock (_audioGate)
        {
            pending = _pendingPreset;
            _pendingPreset = null;
        }

        if (pending is { } p && p != AudioPreset.Off)
        {
            ApplySoundPresetWithHandle(p, stage: "init");
        }
    }

    private void ReverifySoundPresetOnFileLoaded()
    {
        AudioPreset eff;
        string applied;
        lock (_audioGate)
        {
            eff = _effectivePreset;
            applied = _appliedAf;
        }

        if (eff == AudioPreset.Off || string.IsNullOrEmpty(applied) || !HasMpvHandle)
        {
            return;
        }

        var readback = MpvNative.GetPropertyAndFree(EngineMpvHandle, "af");
        var matched = AudioFilterPolicy.MatchesReadback(readback, applied);
        _logger.Log("info", "audio_filter_readback", $"preset={eff} stage=file_loaded matched={(matched ? "yes" : "no")}");
    }

    private AudioPreset ApplySoundPresetWithHandle(AudioPreset preset, string stage)
    {
        var target = AudioFilterPolicy.BuildAf(preset);
        if (preset != AudioPreset.Off && string.IsNullOrEmpty(target))
        {
            lock (_audioGate)
            {
                _requestedPreset = preset;
                _effectivePreset = AudioPreset.Off;
                _appliedAf = string.Empty;
                _filterFailed = true;
            }

            _logger.Log("warn", "audio_filter_fallback", $"preset={preset} rc=-1 stage=policy");
            RaiseAudio(o => o.OnSoundPresetFallback(preset, AudioPreset.Off, SoundPresetFallbackReason.SetRejected));
            return AudioPreset.Off;
        }

        lock (_audioGate)
        {
            _requestedPreset = preset;
            _pendingPreset = null;
            if (!_filterFailed && string.Equals(target, _appliedAf, StringComparison.Ordinal))
            {
                _effectivePreset = preset;
                return preset;
            }
        }

        var (hasHandle, rc, readback) = WithMpvHandle(
            (false, -1, (string?)null),
            h =>
            {
                var setRc = MpvNative.mpv_set_property_string(h, "af", target);
                var rb = MpvNative.GetPropertyAndFree(h, "af");
                if (setRc < 0)
                {
                    _ = MpvNative.mpv_set_property_string(h, "af", string.Empty);
                }

                return (true, setRc, rb);
            });

        if (!hasHandle)
        {
            lock (_audioGate)
            {
                _pendingPreset = preset;
            }

            return preset;
        }

        var matched = AudioFilterPolicy.MatchesReadback(readback, target);
        _logger.Log("info", "audio_filter_readback", $"preset={preset} stage={stage} rc={rc} matched={(matched ? "yes" : "no")}");

        // SAA14 §4.6 O-1: rc < 0 is failure; read-back is logged for Windows verification.
        if (rc < 0)
        {
            lock (_audioGate)
            {
                _effectivePreset = AudioPreset.Off;
                _appliedAf = string.Empty;
                _filterFailed = true;
            }

            _logger.Log("warn", "audio_filter_fallback", $"preset={preset} rc={rc} stage={stage}");
            RaiseAudio(o => o.OnSoundPresetFallback(preset, AudioPreset.Off, SoundPresetFallbackReason.SetRejected));
            return AudioPreset.Off;
        }

        lock (_audioGate)
        {
            _appliedAf = target;
            _effectivePreset = preset;
            _filterFailed = false;
        }

        _logger.Log("info", "audio_filter_applied", $"preset={preset}");
        return preset;
    }

    private void HandleAudioFailureLog(string? prefix, string? text)
    {
        var kind = AudioFailureLogClassifier.Classify(prefix, text);
        if (kind == AudioFailureLogKind.None)
        {
            return;
        }

        if (kind == AudioFailureLogKind.OutputFailure)
        {
            AudioOutputChange? change;
            lock (_audioGate)
            {
                change = _audioDeviceMonitor.OnOutputInitFailure();
            }

            _logger.Log("warn", "audio_output_unavailable", "stage=log");
            if (change is not null)
            {
                RaiseAudio(o => o.OnAudioOutputChanged(change));
            }

            return;
        }

        AudioPreset requested;
        bool shouldFallback;
        lock (_audioGate)
        {
            requested = _requestedPreset;
            shouldFallback = _effectivePreset != AudioPreset.Off || !string.IsNullOrEmpty(_appliedAf);
            _effectivePreset = AudioPreset.Off;
            _appliedAf = string.Empty;
            _filterFailed = true;
        }

        if (HasMpvHandle)
        {
            _ = MpvNative.mpv_set_property_string(EngineMpvHandle, "af", string.Empty);
        }

        if (!shouldFallback)
        {
            return;
        }

        var stage = kind == AudioFailureLogKind.LoadFilterFailure ? "load" : "runtime";
        var reason = kind == AudioFailureLogKind.LoadFilterFailure
            ? SoundPresetFallbackReason.LoadFailure
            : SoundPresetFallbackReason.RuntimeFailure;
        _logger.Log("warn", "audio_filter_fallback", $"preset={requested} rc=0 stage={stage}");
        RaiseAudio(o => o.OnSoundPresetFallback(requested, AudioPreset.Off, reason));
    }

    private void HandleAudioDeviceListRaw(string? rawJson)
    {
        if (!AudioDeviceListParser.TryParse(rawJson, out var devices))
        {
            _logger.Log("warn", "audio_device_list_parse_failed", "reason=invalid_json");
            return;
        }

        AudioOutputChange? change;
        lock (_audioGate)
        {
            change = _audioDeviceMonitor.OnDeviceListObserved(devices);
        }

        if (change is not null)
        {
            _logger.Log("info", "audio_output_changed", $"kind={change.Kind} count={devices.Count}");
            RaiseAudio(o => o.OnAudioOutputChanged(change));
        }
    }

    private void RaiseAudio(Action<IAudioControlObserver> call)
    {
        var observer = _audioObserver;
        if (observer is null)
        {
            return;
        }

        try
        {
            call(observer);
        }
        catch (Exception ex)
        {
            _logger.Log("warn", "audio_observer_exception", $"{ex.GetType().Name}");
        }
    }

    // --- Phase C-2: IVideoRenderControl ---

    public ToneMappingMode SetToneMapping(ToneMappingMode mode)
    {
        if (_disposed)
        {
            return ToneMappingMode.Auto;
        }

        var normalized = HdrToneMappingPolicy.NormalizeMode(mode);
        if (!HasMpvHandle)
        {
            lock (_renderGate)
            {
                _requestedToneMapping = normalized;
                _pendingToneMapping = normalized;
                _effectiveToneMapping = normalized;
                _toneMappingFallbackReason = ToneMappingFallbackReason.None;
                _toneMappingApplyFailed = false;
            }

            NotifyRenderStateIfChanged(rendererChanged: false, contentChanged: false);
            return normalized;
        }

        return ApplyToneMappingWithHandle(normalized, stage: "set");
    }

    public VideoRenderState GetVideoRenderState()
    {
        if (_disposed)
        {
            return new VideoRenderState(
                ToneMappingMode.Auto,
                ToneMappingMode.Auto,
                HdrToneMappingPolicy.CurveAuto,
                RendererKind.Unknown,
                HdrTransferKind.Unknown,
                OutputTransferKind.Unknown,
                false,
                false,
                ToneMappingFallbackReason.None,
                false,
                false,
                PlaybackState.Idle);
        }

        var playbackState = GetState();
        lock (_renderGate)
        {
            return BuildVideoRenderStateLocked(playbackState);
        }
    }

    private VideoRenderState BuildVideoRenderStateLocked(PlaybackState playbackState)
    {
        var curve = string.IsNullOrEmpty(_appliedToneMappingCurve)
            ? HdrToneMappingPolicy.ToMpvValue(_effectiveToneMapping)
            : _appliedToneMappingCurve;
        return new VideoRenderState(
            RequestedMode: _requestedToneMapping,
            EffectiveMode: _effectiveToneMapping,
            EffectiveCurve: curve,
            Renderer: _rendererKind,
            Content: _contentTransfer,
            Output: _outputTransfer,
            SourceIsBt2020: _sourceIsBt2020,
            HardwareDecoded: _hardwareDecoded,
            FallbackReason: _toneMappingFallbackReason,
            ApplyFailed: _toneMappingApplyFailed,
            HasVideo: _hasVideo,
            PlaybackState: playbackState);
    }

    private void ApplyPendingToneMappingOnEngineThread()
    {
        ToneMappingMode? pending;
        lock (_renderGate)
        {
            pending = _pendingToneMapping;
            _pendingToneMapping = null;
        }

        if (pending is { } mode)
        {
            ApplyToneMappingWithHandle(mode, stage: "init");
        }
    }

    private void RefreshRenderStateOnEngineThread(bool reapplyOnRendererChange)
    {
        if (!HasMpvHandle || _disposed)
        {
            return;
        }

        var h = EngineMpvHandle;
        var currentVo = MpvNative.GetPropertyAndFree(h, "current-vo");
        var vid = MpvNative.GetPropertyAndFree(h, "vid");
        var hasVideo = !string.IsNullOrWhiteSpace(vid)
                       && !string.Equals(vid.Trim(), "no", StringComparison.OrdinalIgnoreCase);
        var gamma = MpvNative.GetPropertyAndFree(h, "video-params/gamma");
        var primaries = MpvNative.GetPropertyAndFree(h, "video-params/primaries");
        var targetGamma = MpvNative.GetPropertyAndFree(h, "video-target-params/gamma");
        var hwdec = MpvNative.GetPropertyAndFree(h, "hwdec-current");

        var renderer = HdrToneMappingPolicy.ClassifyRenderer(currentVo);
        var content = HdrToneMappingPolicy.ClassifyContent(gamma, hasVideo);
        var output = HdrToneMappingPolicy.ClassifyOutput(targetGamma);
        var isBt2020 = HdrToneMappingPolicy.IsBt2020(primaries);
        var hwDecoded = HdrToneMappingPolicy.IsHardwareDecoded(hwdec);

        bool rendererChanged;
        bool contentChanged;
        ToneMappingMode requested;
        lock (_renderGate)
        {
            rendererChanged = renderer != _rendererKind;
            contentChanged = content != _contentTransfer;
            _rendererKind = renderer;
            _contentTransfer = content;
            _outputTransfer = output;
            _sourceIsBt2020 = isBt2020;
            _hardwareDecoded = hwDecoded;
            _hasVideo = hasVideo;
            requested = _requestedToneMapping;
        }

        if (reapplyOnRendererChange && rendererChanged)
        {
            ApplyToneMappingWithHandle(requested, stage: "renderer_changed");
        }

        NotifyRenderStateIfChanged(rendererChanged, contentChanged);
    }

    private ToneMappingMode ApplyToneMappingWithHandle(ToneMappingMode requested, string stage)
    {
        var normalized = HdrToneMappingPolicy.NormalizeMode(requested);

        var (hasHandle, currentVo) = WithMpvHandle(
            (false, (string?)null),
            h => (true, MpvNative.GetPropertyAndFree(h, "current-vo")));

        if (!hasHandle)
        {
            lock (_renderGate)
            {
                _requestedToneMapping = normalized;
                _pendingToneMapping = normalized;
            }

            return normalized;
        }

        var renderer = HdrToneMappingPolicy.ClassifyRenderer(currentVo);
        var resolution = HdrToneMappingPolicy.ResolveCurve(normalized, renderer);

        if (!resolution.ShouldApply)
        {
            bool rendererChanged;
            lock (_renderGate)
            {
                rendererChanged = renderer != _rendererKind;
                _rendererKind = renderer;
                _requestedToneMapping = normalized;
                _pendingToneMapping = null;
                _effectiveToneMapping = ToneMappingMode.Auto;
                _toneMappingFallbackReason = resolution.FallbackReason;
                _toneMappingApplyFailed = false;
            }

            NotifyRenderStateIfChanged(rendererChanged, contentChanged: false);
            return ToneMappingMode.Auto;
        }

        bool skipMpvCall;
        bool rendererChangedBefore;
        bool notifySkippedDowngrade;
        lock (_renderGate)
        {
            var previousFallbackReason = _toneMappingFallbackReason;
            var previousRequested = _requestedToneMapping;
            rendererChangedBefore = renderer != _rendererKind;
            _rendererKind = renderer;
            _requestedToneMapping = normalized;
            _pendingToneMapping = null;
            skipMpvCall = !_toneMappingApplyFailed
                          && !string.IsNullOrEmpty(_appliedToneMappingCurve)
                          && string.Equals(resolution.TargetCurve, _appliedToneMappingCurve, StringComparison.Ordinal);
            if (skipMpvCall)
            {
                _effectiveToneMapping = resolution.EffectiveMode;
                _toneMappingFallbackReason = resolution.FallbackReason;
            }

            notifySkippedDowngrade = skipMpvCall
                && HdrToneMappingPolicy.ShouldNotifyPreemptiveDowngrade(
                    resolution.FallbackReason,
                    previousFallbackReason,
                    previousRequested,
                    normalized);
        }

        if (skipMpvCall)
        {
            if (notifySkippedDowngrade)
            {
                RaiseRender(o => o.OnToneMappingFallback(normalized, resolution.EffectiveMode, resolution.FallbackReason));
            }

            NotifyRenderStateIfChanged(rendererChangedBefore, contentChanged: false);
            return resolution.EffectiveMode;
        }

        var (appliedHandle, rc, readback) = WithMpvHandle(
            (false, -1, (string?)null),
            h =>
            {
                var setRc = MpvNative.mpv_set_property_string(h, "tone-mapping", resolution.TargetCurve);
                var rb = MpvNative.GetPropertyAndFree(h, "tone-mapping");
                if ((setRc < 0 || !HdrToneMappingPolicy.MatchesReadback(rb, resolution.TargetCurve))
                    && HdrToneMappingPolicy.ShouldResetToAutoAfterFailure(resolution.TargetCurve))
                {
                    _ = MpvNative.mpv_set_property_string(h, "tone-mapping", HdrToneMappingPolicy.CurveAuto);
                }

                return (true, setRc, rb);
            });

        if (!appliedHandle)
        {
            lock (_renderGate)
            {
                _pendingToneMapping = normalized;
            }

            return normalized;
        }

        var matched = HdrToneMappingPolicy.MatchesReadback(readback, resolution.TargetCurve);
        _logger.Log(
            "info",
            "tone_mapping_readback",
            $"mode={normalized} renderer={renderer} target={resolution.TargetCurve} rc={rc} matched={(matched ? "yes" : "no")} stage={stage}");

        if (rc < 0 || !matched)
        {
            lock (_renderGate)
            {
                _effectiveToneMapping = ToneMappingMode.Auto;
                _appliedToneMappingCurve = HdrToneMappingPolicy.CurveAuto;
                _toneMappingFallbackReason = ToneMappingFallbackReason.SetRejected;
                _toneMappingApplyFailed = true;
            }

            _logger.Log("warn", "tone_mapping_fallback", $"mode={normalized} rc={rc} stage={stage}");
            RaiseRender(o => o.OnToneMappingFallback(normalized, ToneMappingMode.Auto, ToneMappingFallbackReason.SetRejected));
            NotifyRenderStateIfChanged(rendererChangedBefore, contentChanged: false);
            return ToneMappingMode.Auto;
        }

        lock (_renderGate)
        {
            _effectiveToneMapping = resolution.EffectiveMode;
            _appliedToneMappingCurve = resolution.TargetCurve;
            _toneMappingFallbackReason = resolution.FallbackReason;
            _toneMappingApplyFailed = false;
        }

        _logger.Log("info", "tone_mapping_applied", $"mode={resolution.EffectiveMode} curve={resolution.TargetCurve}");
        if (resolution.FallbackReason == ToneMappingFallbackReason.RendererUnsupportedCurve)
        {
            RaiseRender(o => o.OnToneMappingFallback(normalized, resolution.EffectiveMode, resolution.FallbackReason));
        }

        NotifyRenderStateIfChanged(rendererChangedBefore, contentChanged: false);
        return resolution.EffectiveMode;
    }

    private void NotifyRenderStateIfChanged(bool rendererChanged, bool contentChanged)
    {
        if (_disposed)
        {
            return;
        }

        var playbackState = GetState();
        VideoRenderChange? change = null;
        lock (_renderGate)
        {
            var current = BuildVideoRenderStateLocked(playbackState);
            if (!Equals(current, _lastNotifiedRenderState))
            {
                _lastNotifiedRenderState = current;
                change = new VideoRenderChange(current, rendererChanged, contentChanged);
            }
        }

        if (change is not null)
        {
            RaiseRender(o => o.OnVideoRenderChanged(change));
        }
    }

    private void RaiseRender(Action<IVideoRenderObserver> call)
    {
        var observer = _renderObserver;
        if (observer is null)
        {
            return;
        }

        try
        {
            call(observer);
        }
        catch (Exception ex)
        {
            _logger.Log("warn", "render_observer_exception", $"{ex.GetType().Name}");
        }
    }

    private void Raise(Action<IPlaybackObserver> call)
    {
        var observer = Observer;
        if (observer is null)
        {
            return;
        }
        void Invoke()
        {
            try
            {
                call(observer);
            }
            catch (Exception ex)
            {
                // Observer must not kill the engine thread.
                _logger.Log("warn", "observer_exception", $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        if (_sync is not null)
        {
            _sync.Post(_ => Invoke(), null);
        }
        else
        {
            Invoke();
        }
    }

    private void Check(int rc, string what)
    {
        if (rc < 0)
        {
            RaiseError($"mpv.{what}", MpvNative.GetErrorString(rc), recoverable: true);
        }
    }

    private void DestroyMpv()
    {
        _transition.OnStopRequested();
        // S102: atomically take ownership so only one caller destroys the handle.
        // S104: take the handle under _handleGate so no getter is mid-call; destroy outside the lock (no UI-thread wait).
        MpvSafeHandle? h;
        lock (_handleGate)
        {
            h = Interlocked.Exchange(ref _mpv, null);
        }
        if (h is null)
        {
            return;
        }

        try
        {
            h.Dispose();
        }
        catch (Exception ex)
        {
            _logger.Log("warn", "mpv_destroy_failed", $"{ex.GetType().Name}: {ex.Message}");
            // Best-effort shutdown.
        }
    }
}

internal static partial class NativeMethods
{
    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetWindowPos(nint hwnd, nint hwndInsertAfter, int x, int y, int cx, int cy, uint flags);
}
