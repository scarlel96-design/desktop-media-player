namespace DesktopMediaPlayer.Contracts;

/// <summary>Additive-only Phase C-3 notifications. Callbacks arrive on the engine thread; UI must marshal to Dispatcher.</summary>
public interface IAudioControlObserver
{
    void OnAudioOutputChanged(AudioOutputChange change);

    void OnSoundPresetFallback(AudioPreset requested, AudioPreset effective, SoundPresetFallbackReason reason);
}
