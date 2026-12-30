namespace DesktopMediaPlayer.Contracts;

/// <summary>Additive-only Phase C-3 audio control extension. Existing IPlaybackEngine is frozen.</summary>
public interface IAudioControl
{
    /// <summary>Applies a preset. Returns the effective preset after verification/fallback.</summary>
    AudioPreset SetSoundPreset(AudioPreset preset);

    /// <summary>Returns the current audio control state snapshot for UI rendering.</summary>
    AudioControlState GetAudioControlState();

    /// <summary>Returns the latest parsed mpv audio-device-list snapshot.</summary>
    IReadOnlyList<AudioDeviceInfo> ListAudioDevices();
}
