namespace DesktopMediaPlayer.Contracts;

/// <summary>One entry of mpv audio-device-list. Name is the mpv device id ("auto" or "wasapi/...").</summary>
public sealed record AudioDeviceInfo(string Name, string Description, bool IsAuto);

/// <summary>Reason why an audio sound preset fell back to Off.</summary>
public enum SoundPresetFallbackReason
{
    None = 0,
    SetRejected,
    RuntimeFailure,
    LoadFailure,
}

/// <summary>Kind of engine-level audio output change.</summary>
public enum AudioOutputChangeKind
{
    Changed = 0,
    DeviceLostFallback,
    Unavailable,
    Recovered,
}

/// <summary>Engine-level output change (not coalesced). DeviceDescription is a friendly description, never a path.</summary>
public sealed record AudioOutputChange(
    AudioOutputChangeKind Kind,
    string? DeviceDescription,
    bool IsDefaultRoute,
    IReadOnlyList<AudioDeviceInfo> Devices);

/// <summary>Snapshot for UI rendering of audio preset and output state.</summary>
public sealed record AudioControlState(
    AudioPreset RequestedPreset,
    AudioPreset EffectivePreset,
    bool FilterFailed,
    bool OutputUnavailable,
    string? CurrentOutputDescription,
    bool HasAudioTrack,
    PlaybackState PlaybackState);
