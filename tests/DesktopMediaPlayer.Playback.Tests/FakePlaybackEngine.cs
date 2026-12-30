using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Playback.Tests;

internal sealed class FakePlaybackEngine : IPlaybackEngine, INativeRuntimeProbe
{
    private PlaybackState _state = PlaybackState.Idle;
    private bool _mute;
    private double _position;
    private double _duration = 120;
    private readonly List<MediaTrackInfo> _tracks = new();

    public int LastVolume { get; private set; } = 100;
    public string? LastOpenedPath { get; private set; }
    public double LastSeekSeconds { get; private set; }
    public bool Disposed { get; private set; }
    public bool ProbeResult { get; set; } = true;
    public string? ProbeDetail { get; set; } = "fake-ok";
    public List<string> Calls { get; } = new();

    public void Open(string path)
    {
        Calls.Add($"Open:{path}");
        LastOpenedPath = path;
        _state = PlaybackState.Opening;
        _position = 0;
    }

    public void Close()
    {
        Calls.Add("Close");
        _state = PlaybackState.Idle;
    }

    public void Play()
    {
        Calls.Add("Play");
        _state = PlaybackState.Playing;
    }

    public void Pause()
    {
        Calls.Add("Pause");
        _state = PlaybackState.Paused;
    }

    public void Stop()
    {
        Calls.Add("Stop");
        _state = PlaybackState.Stopped;
        _position = 0;
    }

    public void Seek(double seconds)
    {
        Calls.Add($"Seek:{seconds}");
        LastSeekSeconds = seconds;
        _position = seconds;
    }

    public void SeekRelative(double deltaSeconds, SeekPrecision precision) { Calls.Add($"SeekRelative:{deltaSeconds}:{precision}"); _position = Math.Max(0, _position + deltaSeconds); }

    public void SetVolume(int volume)
    {
        Calls.Add($"SetVolume:{volume}");
        LastVolume = volume;
    }

    public PlaybackState GetState() => _state;

    public void FrameStep(int steps)
    {
        Calls.Add($"FrameStep:{steps}");
        _position = Math.Max(0, _position + (steps * (1.0 / 30.0)));
    }

    public void SetMute(bool mute)
    {
        Calls.Add($"SetMute:{mute}");
        _mute = mute;
    }

    public bool GetMute() => _mute;

    public double GetPosition() => _position;

    public double GetDuration() => _duration;

    public double GetBufferedEndSeconds() => Math.Min(_duration, _position + 30);

    public IReadOnlyList<MediaTrackInfo> ListTracks() => _tracks.ToArray();

    public void SelectTrack(MediaTrackKind kind, int id)
    {
        Calls.Add($"SelectTrack:{kind}:{id}");
    }

    public void LoadExternalSubtitle(string path)
    {
        Calls.Add($"LoadExternalSubtitle:{path}");
    }

    public void SetSubtitleOffset(double seconds)
    {
        Calls.Add($"SetSubtitleOffset:{seconds}");
    }

    public void Screenshot(string path)
    {
        Calls.Add($"Screenshot:{path}");
    }

    public MediaInfoBasics GetMediaInfo() =>
        new(LastOpenedPath, "fake", "mp4", "h264", "aac", 1920, 1080, _duration);

    public bool TryProbe(out string? detail)
    {
        detail = ProbeDetail;
        return ProbeResult;
    }

    public void Dispose()
    {
        Disposed = true;
        Calls.Add("Dispose");
    }
}

internal sealed class FakeAudioPlaybackEngine : IPlaybackEngine, IAudioControl
{
    private readonly FakePlaybackEngine _inner = new();
    private AudioPreset _requested = AudioPreset.Off;
    private AudioPreset _effective = AudioPreset.Off;
    private IReadOnlyList<AudioDeviceInfo> _devices = Array.Empty<AudioDeviceInfo>();

    public Func<AudioPreset, AudioPreset>? OnSetSoundPreset { get; set; }
    public bool FilterFailed { get; set; }
    public bool OutputUnavailable { get; set; }
    public bool HasAudioTrack { get; set; } = true;
    public List<AudioPreset> SoundPresetCalls { get; } = new();

    public void SetDevices(IReadOnlyList<AudioDeviceInfo> devices) => _devices = devices;

    public AudioPreset SetSoundPreset(AudioPreset preset)
    {
        SoundPresetCalls.Add(preset);
        _requested = preset;
        _effective = OnSetSoundPreset is not null ? OnSetSoundPreset(preset) : preset;
        return _effective;
    }

    public AudioControlState GetAudioControlState() => new(
        _requested,
        _effective,
        FilterFailed,
        OutputUnavailable,
        null,
        HasAudioTrack,
        _inner.GetState());

    public IReadOnlyList<AudioDeviceInfo> ListAudioDevices() => _devices;

    public void Open(string path) => _inner.Open(path);
    public void Play() => _inner.Play();
    public void Pause() => _inner.Pause();
    public void Stop() => _inner.Stop();
    public void Close() => _inner.Close();
    public void Seek(double positionSeconds) => _inner.Seek(positionSeconds);
    public void SeekRelative(double deltaSeconds, SeekPrecision precision = SeekPrecision.Keyframe) => _inner.SeekRelative(deltaSeconds, precision);
    public void FrameStep(int frames) => _inner.FrameStep(frames);
    public void SetVolume(int volume0To100) => _inner.SetVolume(volume0To100);
    public void SetMute(bool mute) => _inner.SetMute(mute);
    public bool GetMute() => _inner.GetMute();
    public PlaybackState GetState() => _inner.GetState();
    public double GetPosition() => _inner.GetPosition();
    public double GetDuration() => _inner.GetDuration();
    public IReadOnlyList<MediaTrackInfo> ListTracks() => _inner.ListTracks();
    public void SelectTrack(MediaTrackKind kind, int id) => _inner.SelectTrack(kind, id);
    public void LoadExternalSubtitle(string path) => _inner.LoadExternalSubtitle(path);
    public void SetSubtitleOffset(double seconds) => _inner.SetSubtitleOffset(seconds);
    public void Screenshot(string path) => _inner.Screenshot(path);
    public MediaInfoBasics GetMediaInfo() => _inner.GetMediaInfo();
    public double GetBufferedEndSeconds() => _inner.GetBufferedEndSeconds();
    public void Dispose() => _inner.Dispose();
}

internal sealed class FakeVideoRenderPlaybackEngine : IPlaybackEngine, IVideoRenderControl
{
    private readonly FakePlaybackEngine _inner = new();
    private ToneMappingMode _requested = ToneMappingMode.Auto;
    private ToneMappingMode _effective = ToneMappingMode.Auto;

    public Func<ToneMappingMode, ToneMappingMode>? OnSetToneMapping { get; set; }
    public string EffectiveCurve { get; set; } = "auto";
    public RendererKind Renderer { get; set; } = RendererKind.GpuNext;
    public HdrTransferKind Content { get; set; } = HdrTransferKind.Pq;
    public OutputTransferKind Output { get; set; } = OutputTransferKind.Sdr;
    public bool SourceIsBt2020 { get; set; }
    public bool HardwareDecoded { get; set; } = true;
    public ToneMappingFallbackReason FallbackReason { get; set; } = ToneMappingFallbackReason.None;
    public bool ApplyFailed { get; set; }
    public bool HasVideo { get; set; } = true;
    public List<ToneMappingMode> ToneMappingCalls { get; } = new();

    public ToneMappingMode SetToneMapping(ToneMappingMode mode)
    {
        ToneMappingCalls.Add(mode);
        _requested = mode;
        _effective = OnSetToneMapping is not null ? OnSetToneMapping(mode) : mode;
        return _effective;
    }

    public VideoRenderState GetVideoRenderState() => new(
        _requested,
        _effective,
        EffectiveCurve,
        Renderer,
        Content,
        Output,
        SourceIsBt2020,
        HardwareDecoded,
        FallbackReason,
        ApplyFailed,
        HasVideo,
        _inner.GetState());

    public void Open(string path) => _inner.Open(path);
    public void Play() => _inner.Play();
    public void Pause() => _inner.Pause();
    public void Stop() => _inner.Stop();
    public void Close() => _inner.Close();
    public void Seek(double positionSeconds) => _inner.Seek(positionSeconds);
    public void SeekRelative(double deltaSeconds, SeekPrecision precision = SeekPrecision.Keyframe) => _inner.SeekRelative(deltaSeconds, precision);
    public void FrameStep(int frames) => _inner.FrameStep(frames);
    public void SetVolume(int volume0To100) => _inner.SetVolume(volume0To100);
    public void SetMute(bool mute) => _inner.SetMute(mute);
    public bool GetMute() => _inner.GetMute();
    public PlaybackState GetState() => _inner.GetState();
    public double GetPosition() => _inner.GetPosition();
    public double GetDuration() => _inner.GetDuration();
    public IReadOnlyList<MediaTrackInfo> ListTracks() => _inner.ListTracks();
    public void SelectTrack(MediaTrackKind kind, int id) => _inner.SelectTrack(kind, id);
    public void LoadExternalSubtitle(string path) => _inner.LoadExternalSubtitle(path);
    public void SetSubtitleOffset(double seconds) => _inner.SetSubtitleOffset(seconds);
    public void Screenshot(string path) => _inner.Screenshot(path);
    public MediaInfoBasics GetMediaInfo() => _inner.GetMediaInfo();
    public double GetBufferedEndSeconds() => _inner.GetBufferedEndSeconds();
    public void Dispose() => _inner.Dispose();
}
