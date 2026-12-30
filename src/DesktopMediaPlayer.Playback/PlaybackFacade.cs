using System.Threading;
using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Playback;

/// <summary>
/// Facade over an inner <see cref="IPlaybackEngine"/> with volume clamping,
/// path validation, observer fan-out, and native health probe (KI-010).
/// </summary>
public sealed class PlaybackFacade : IPlaybackEngine, IPlaybackObserver, INativeRuntimeProbe, ISeekTelemetry,
                                     IAudioControl, IAudioControlObserver,
                                     IVideoRenderControl, IVideoRenderObserver
{
    private readonly IPlaybackEngine _inner;
    private long _seekSeq;
    private INativeRuntimeProbe? _probe;
    private readonly object _observersGate = new();
    private readonly List<IPlaybackObserver> _observers = new();
    private readonly object _audioObserversGate = new();
    private readonly List<IAudioControlObserver> _audioObservers = new();
    private readonly object _renderObserversGate = new();
    private readonly List<IVideoRenderObserver> _renderObservers = new();
    private readonly object _positionGate = new();
    private readonly object _positionDeliverGate = new();
    private readonly Queue<(double Position, double Duration)> _positionDeliverQueue = new();
    private static readonly TimeSpan PositionThrottle = TimeSpan.FromMilliseconds(100);
    private readonly Timer _positionTimer;
    private DateTime _lastPositionFanOutUtc = DateTime.MinValue;
    private double _pendingPosition;
    private double _pendingDuration;
    private double _lastDeliveredPosition = double.NaN;
    private double _lastDeliveredDuration = double.NaN;
    private bool _positionPending;
    private bool _positionTimerArmed;
    private bool _disposed;

    public PlaybackFacade(IPlaybackEngine inner, params IPlaybackObserver[] observers)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _probe = inner as INativeRuntimeProbe;
        _positionTimer = new Timer(PositionTimerCallback, null, Timeout.Infinite, Timeout.Infinite);
        if (observers is { Length: > 0 })
        {
            foreach (var o in observers)
            {
                if (o is not null)
                {
                    _observers.Add(o);
                }
            }
        }
    }

    /// <summary>Optional render host exposed by the inner engine.</summary>
    public IRenderHost? RenderHost { get; set; }

    /// <summary>Override native probe (KI-010). Defaults to inner if it implements <see cref="INativeRuntimeProbe"/>.</summary>
    public INativeRuntimeProbe? NativeProbe
    {
        get => _probe;
        set => _probe = value;
    }

    public void AddObserver(IPlaybackObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_observersGate)
        {
            if (!_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }
    }

    public void RemoveObserver(IPlaybackObserver observer)
    {
        if (observer is null)
        {
            return;
        }

        lock (_observersGate)
        {
            _observers.Remove(observer);
        }
    }

    public bool TryProbe(out string? detail)
    {
        ThrowIfDisposed();
        if (_probe is null)
        {
            detail = "No native runtime probe registered.";
            return false;
        }

        return _probe.TryProbe(out detail);
    }

    public void Open(string path)
    {
        ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(path))
        {
            OnError("invalid_path", "Open path is null or empty.", recoverable: true);
            return;
        }

        _inner.Open(path);
    }

    public void Close()
    {
        ThrowIfDisposed();
        _inner.Close();
    }

    public void Play()
    {
        ThrowIfDisposed();
        _inner.Play();
    }

    public void Pause()
    {
        ThrowIfDisposed();
        _inner.Pause();
    }

    public void Stop()
    {
        ThrowIfDisposed();
        _inner.Stop();
    }

    public long NextSeekSeq() => Interlocked.Increment(ref _seekSeq);

    public void Seek(double seconds)
    {
        ThrowIfDisposed();
        _inner.Seek(seconds);
    }

    public void Seek(double seconds, SeekTag tag)
    {
        ThrowIfDisposed();
        if (_inner is ISeekTelemetry telemetry)
        {
            telemetry.Seek(seconds, EnsureSeq(tag));
            return;
        }

        _inner.Seek(seconds);
    }

    public void SeekPreview(double seconds, SeekTag tag)
    {
        ThrowIfDisposed();
        if (_inner is ISeekTelemetry telemetry)
        {
            telemetry.SeekPreview(seconds, EnsureSeq(tag));
            return;
        }

        _inner.Seek(seconds);
    }

    public void SeekRelative(double deltaSeconds, SeekPrecision precision)
    {
        ThrowIfDisposed();
        _inner.SeekRelative(deltaSeconds, precision);
    }

    public void SeekRelative(double deltaSeconds, SeekPrecision precision, SeekTag tag)
    {
        ThrowIfDisposed();
        if (_inner is ISeekTelemetry telemetry)
        {
            telemetry.SeekRelative(deltaSeconds, precision, EnsureSeq(tag));
            return;
        }

        _inner.SeekRelative(deltaSeconds, precision);
    }

    private SeekTag EnsureSeq(SeekTag tag) =>
        tag.Seq > 0 ? tag : tag with { Seq = NextSeekSeq() };

    public void SetVolume(int volume)
    {
        ThrowIfDisposed();
        _inner.SetVolume(Math.Clamp(volume, 0, 100));
    }

    public PlaybackState GetState()
    {
        ThrowIfDisposed();
        return _inner.GetState();
    }

    public void FrameStep(int steps)
    {
        ThrowIfDisposed();
        _inner.FrameStep(steps);
    }

    public void SetMute(bool mute)
    {
        ThrowIfDisposed();
        _inner.SetMute(mute);
    }

    public bool GetMute()
    {
        ThrowIfDisposed();
        return _inner.GetMute();
    }

    public double GetPosition()
    {
        ThrowIfDisposed();
        return _inner.GetPosition();
    }

    public double GetDuration()
    {
        ThrowIfDisposed();
        return _inner.GetDuration();
    }

    public IReadOnlyList<MediaTrackInfo> ListTracks()
    {
        ThrowIfDisposed();
        return _inner.ListTracks();
    }

    public void SelectTrack(MediaTrackKind kind, int id)
    {
        ThrowIfDisposed();
        _inner.SelectTrack(kind, id);
    }

    public void LoadExternalSubtitle(string path)
    {
        ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(path))
        {
            OnError("invalid_path", "Subtitle path is null or empty.", recoverable: true);
            return;
        }

        _inner.LoadExternalSubtitle(path);
    }

    public void SetSubtitleOffset(double seconds)
    {
        ThrowIfDisposed();
        _inner.SetSubtitleOffset(seconds);
    }

    public void Screenshot(string path)
    {
        ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(path))
        {
            OnError("invalid_path", "Screenshot path is null or empty.", recoverable: true);
            return;
        }

        _inner.Screenshot(path);
    }

    public MediaInfoBasics GetMediaInfo()
    {
        ThrowIfDisposed();
        return _inner.GetMediaInfo();
    }

    public double GetBufferedEndSeconds()
    {
        ThrowIfDisposed();
        return _inner.GetBufferedEndSeconds();
    }

    public void OnFirstFrame() => FanOut(o => o.OnFirstFrame());

    public void OnStateChanged(PlaybackState state) => FanOut(o => o.OnStateChanged(state));

    public void OnError(string code, string message, bool recoverable) =>
        FanOut(o => o.OnError(code, message, recoverable));

    public void OnHardwareAccelChanged(bool active, string reason) =>
        FanOut(o => o.OnHardwareAccelChanged(active, reason));

    /// <summary>S13 Soft: fan-out ≤100ms; suppress identical (pos,dur); always deliver latest pending.</summary>
    public void OnPositionChanged(double positionSeconds, double durationSeconds)
    {
        var shouldDrain = false;
        lock (_positionGate)
        {
            if (_disposed)
            {
                return;
            }

            // Identical to pending or last delivered → suppress.
            if ((_positionPending
                 && NearlyEqual(_pendingPosition, positionSeconds)
                 && NearlyEqual(_pendingDuration, durationSeconds))
                || (NearlyEqual(_lastDeliveredPosition, positionSeconds)
                    && NearlyEqual(_lastDeliveredDuration, durationSeconds)))
            {
                return;
            }

            _pendingPosition = positionSeconds;
            _pendingDuration = durationSeconds;
            _positionPending = true;

            var elapsed = DateTime.UtcNow - _lastPositionFanOutUtc;
            if (elapsed >= PositionThrottle)
            {
                EnqueuePendingPositionLocked();
                shouldDrain = true;
            }
            else if (!_positionTimerArmed)
            {
                var delay = PositionThrottle - elapsed;
                if (delay < TimeSpan.Zero)
                {
                    delay = TimeSpan.Zero;
                }

                _positionTimerArmed = true;
                _positionTimer.Change(delay, Timeout.InfiniteTimeSpan);
            }
        }

        if (shouldDrain)
        {
            DrainPositionDeliveries();
        }
    }

    private void PositionTimerCallback(object? state)
    {
        var shouldDrain = false;
        lock (_positionGate)
        {
            _positionTimerArmed = false;
            if (_disposed || !_positionPending)
            {
                return;
            }

            EnqueuePendingPositionLocked();
            shouldDrain = true;
        }

        if (shouldDrain)
        {
            DrainPositionDeliveries();
        }
    }

    private void EnqueuePendingPositionLocked()
    {
        var pos = _pendingPosition;
        var dur = _pendingDuration;
        _positionPending = false;
        _lastDeliveredPosition = pos;
        _lastDeliveredDuration = dur;
        _lastPositionFanOutUtc = DateTime.UtcNow;
        _positionDeliverQueue.Enqueue((pos, dur));
    }

    private void DrainPositionDeliveries()
    {
        // A2: serialize observer fan-out outside _positionGate so no observer callback
        // ever executes while holding _positionGate.
        lock (_positionDeliverGate)
        {
            while (true)
            {
                (double Position, double Duration) next;
                lock (_positionGate)
                {
                    if (_disposed || _positionDeliverQueue.Count == 0)
                    {
                        return;
                    }

                    next = _positionDeliverQueue.Dequeue();
                }

                FanOut(o => o.OnPositionChanged(next.Position, next.Duration));
            }
        }
    }

    private static bool NearlyEqual(double a, double b) =>
        (double.IsNaN(a) && double.IsNaN(b))
        || Math.Abs(a - b) < 1e-9;

    private void FanOut(Action<IPlaybackObserver> action)
    {
        IPlaybackObserver[] snapshot;
        lock (_observersGate)
        {
            snapshot = _observers.ToArray();
        }

        foreach (var observer in snapshot)
        {
            try
            {
                action(observer);
            }
            catch
            {
                // Observer exceptions must not break playback.
            }
        }
    }

    // --- Phase C-3: IAudioControl / IAudioControlObserver (additive-only) ---

    public void AddAudioObserver(IAudioControlObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_audioObserversGate)
        {
            if (!_disposed && !_audioObservers.Contains(observer))
            {
                _audioObservers.Add(observer);
            }
        }
    }

    public void RemoveAudioObserver(IAudioControlObserver observer)
    {
        if (observer is null)
        {
            return;
        }

        lock (_audioObserversGate)
        {
            _audioObservers.Remove(observer);
        }
    }

    public AudioPreset SetSoundPreset(AudioPreset preset)
    {
        if (_disposed)
        {
            return AudioPreset.Off;
        }

        return _inner is IAudioControl audio ? audio.SetSoundPreset(preset) : AudioPreset.Off;
    }

    public AudioControlState GetAudioControlState()
    {
        if (_disposed)
        {
            return new AudioControlState(AudioPreset.Off, AudioPreset.Off, false, false, null, false, PlaybackState.Idle);
        }

        return _inner is IAudioControl audio
            ? audio.GetAudioControlState()
            : new AudioControlState(AudioPreset.Off, AudioPreset.Off, false, false, null, false, GetState());
    }

    public IReadOnlyList<AudioDeviceInfo> ListAudioDevices()
    {
        if (_disposed)
        {
            return Array.Empty<AudioDeviceInfo>();
        }

        return _inner is IAudioControl audio ? audio.ListAudioDevices() : Array.Empty<AudioDeviceInfo>();
    }

    public void OnAudioOutputChanged(AudioOutputChange change)
    {
        if (_disposed || change is null)
        {
            return;
        }

        FanOutAudio(o => o.OnAudioOutputChanged(change));
    }

    public void OnSoundPresetFallback(AudioPreset requested, AudioPreset effective, SoundPresetFallbackReason reason)
    {
        if (_disposed)
        {
            return;
        }

        FanOutAudio(o => o.OnSoundPresetFallback(requested, effective, reason));
    }

    private void FanOutAudio(Action<IAudioControlObserver> action)
    {
        IAudioControlObserver[] snapshot;
        lock (_audioObserversGate)
        {
            if (_disposed || _audioObservers.Count == 0)
            {
                return;
            }

            snapshot = _audioObservers.ToArray();
        }

        foreach (var observer in snapshot)
        {
            try
            {
                action(observer);
            }
            catch
            {
                // Observer exceptions must not break playback.
            }
        }
    }

    // --- Phase C-2: IVideoRenderControl / IVideoRenderObserver (additive-only) ---

    public void AddRenderObserver(IVideoRenderObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_renderObserversGate)
        {
            if (!_disposed && !_renderObservers.Contains(observer))
            {
                _renderObservers.Add(observer);
            }
        }
    }

    public void RemoveRenderObserver(IVideoRenderObserver observer)
    {
        if (observer is null)
        {
            return;
        }

        lock (_renderObserversGate)
        {
            _renderObservers.Remove(observer);
        }
    }

    public ToneMappingMode SetToneMapping(ToneMappingMode mode)
    {
        if (_disposed)
        {
            return ToneMappingMode.Auto;
        }

        return _inner is IVideoRenderControl render ? render.SetToneMapping(mode) : ToneMappingMode.Auto;
    }

    public VideoRenderState GetVideoRenderState()
    {
        if (_disposed)
        {
            return new VideoRenderState(
                ToneMappingMode.Auto,
                ToneMappingMode.Auto,
                "auto",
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

        return _inner is IVideoRenderControl render
            ? render.GetVideoRenderState()
            : new VideoRenderState(
                ToneMappingMode.Auto,
                ToneMappingMode.Auto,
                "auto",
                RendererKind.Unknown,
                HdrTransferKind.Unknown,
                OutputTransferKind.Unknown,
                false,
                false,
                ToneMappingFallbackReason.None,
                false,
                false,
                GetState());
    }

    public void OnVideoRenderChanged(VideoRenderChange change)
    {
        if (_disposed || change is null)
        {
            return;
        }

        FanOutRender(o => o.OnVideoRenderChanged(change));
    }

    public void OnToneMappingFallback(ToneMappingMode requested, ToneMappingMode effective, ToneMappingFallbackReason reason)
    {
        if (_disposed)
        {
            return;
        }

        FanOutRender(o => o.OnToneMappingFallback(requested, effective, reason));
    }

    private void FanOutRender(Action<IVideoRenderObserver> action)
    {
        IVideoRenderObserver[] snapshot;
        lock (_renderObserversGate)
        {
            if (_disposed || _renderObservers.Count == 0)
            {
                return;
            }

            snapshot = _renderObservers.ToArray();
        }

        foreach (var observer in snapshot)
        {
            try
            {
                action(observer);
            }
            catch
            {
                // Observer exceptions must not break playback.
            }
        }
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    public void Dispose()
    {
        var hasFinalPending = false;
        double finalPos = 0;
        double finalDur = 0;

        lock (_positionGate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _positionTimerArmed = false;
            _positionTimer.Change(Timeout.Infinite, Timeout.Infinite);
            if (_positionPending)
            {
                finalPos = _pendingPosition;
                finalDur = _pendingDuration;
                _positionPending = false;
                _lastDeliveredPosition = finalPos;
                _lastDeliveredDuration = finalDur;
                _lastPositionFanOutUtc = DateTime.UtcNow;
                hasFinalPending = true;
            }

            _positionDeliverQueue.Clear();
            _positionTimer.Dispose();
        }

        if (hasFinalPending)
        {
            // A2: Dispose must not wait on _positionDeliverGate (prevents UI/timer deadlock).
            if (Monitor.TryEnter(_positionDeliverGate))
            {
                try
                {
                    FanOut(o => o.OnPositionChanged(finalPos, finalDur));
                }
                finally
                {
                    Monitor.Exit(_positionDeliverGate);
                }
            }
        }

        _inner.Dispose();
        lock (_observersGate)
        {
            _observers.Clear();
        }

        lock (_audioObserversGate)
        {
            _audioObservers.Clear();
        }

        lock (_renderObserversGate)
        {
            _renderObservers.Clear();
        }
    }
}
