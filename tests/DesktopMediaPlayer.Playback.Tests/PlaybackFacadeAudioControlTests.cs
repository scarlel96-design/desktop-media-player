using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Playback;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class PlaybackFacadeAudioControlTests
{
    private sealed class RecordingAudioObserver : IAudioControlObserver
    {
        public bool ThrowOnCallback { get; set; }
        public List<AudioOutputChange> Changes { get; } = new();
        public List<(AudioPreset Req, AudioPreset Eff, SoundPresetFallbackReason Reason)> Fallbacks { get; } = new();

        public void OnAudioOutputChanged(AudioOutputChange change)
        {
            if (ThrowOnCallback)
            {
                throw new InvalidOperationException("boom");
            }

            Changes.Add(change);
        }

        public void OnSoundPresetFallback(AudioPreset requested, AudioPreset effective, SoundPresetFallbackReason reason)
        {
            if (ThrowOnCallback)
            {
                throw new InvalidOperationException("boom");
            }

            Fallbacks.Add((requested, effective, reason));
        }
    }

    [Fact]
    public void InnerImplementingIAudioControl_DelegatesAllCalls()
    {
        var inner = new FakeAudioPlaybackEngine();
        var devices = new[]
        {
            new AudioDeviceInfo("auto", "Autoselect device", true),
            new AudioDeviceInfo("wasapi/{1}", "스피커", false),
        };
        inner.SetDevices(devices);
        using var facade = new PlaybackFacade(inner);

        var applied = facade.SetSoundPreset(AudioPreset.Night);
        Assert.Equal(AudioPreset.Night, applied);
        Assert.Equal(new[] { AudioPreset.Night }, inner.SoundPresetCalls);

        var state = facade.GetAudioControlState();
        Assert.Equal(AudioPreset.Night, state.EffectivePreset);
        Assert.True(state.HasAudioTrack);

        Assert.Equal(2, facade.ListAudioDevices().Count);
    }

    [Fact]
    public void InnerWithoutIAudioControl_ReturnsSafeDefaults()
    {
        var inner = new FakePlaybackEngine();
        using var facade = new PlaybackFacade(inner);

        Assert.Equal(AudioPreset.Off, facade.SetSoundPreset(AudioPreset.Voice));
        Assert.Empty(facade.ListAudioDevices());
        var state = facade.GetAudioControlState();
        Assert.Equal(AudioPreset.Off, state.EffectivePreset);
        Assert.False(state.FilterFailed);
        Assert.False(state.OutputUnavailable);
    }

    [Fact]
    public void AudioObserverFanOut_DeliversToAllAndIsolatesExceptions()
    {
        var inner = new FakeAudioPlaybackEngine();
        using var facade = new PlaybackFacade(inner);
        var throwing = new RecordingAudioObserver { ThrowOnCallback = true };
        var healthy = new RecordingAudioObserver();
        facade.AddAudioObserver(throwing);
        facade.AddAudioObserver(healthy);

        var change = new AudioOutputChange(AudioOutputChangeKind.Changed, null, true, Array.Empty<AudioDeviceInfo>());
        facade.OnAudioOutputChanged(change);
        facade.OnSoundPresetFallback(AudioPreset.Voice, AudioPreset.Off, SoundPresetFallbackReason.RuntimeFailure);

        Assert.Single(healthy.Changes);
        Assert.Single(healthy.Fallbacks);
        Assert.Equal(SoundPresetFallbackReason.RuntimeFailure, healthy.Fallbacks[0].Reason);
    }

    [Fact]
    public void AfterDispose_AudioMethodsAndCallbacksAreSafeNoOps()
    {
        var inner = new FakeAudioPlaybackEngine();
        var facade = new PlaybackFacade(inner);
        var obs = new RecordingAudioObserver();
        facade.AddAudioObserver(obs);

        facade.Dispose();

        Assert.Equal(AudioPreset.Off, facade.SetSoundPreset(AudioPreset.Night));
        Assert.Empty(facade.ListAudioDevices());
        var state = facade.GetAudioControlState();
        Assert.Equal(AudioPreset.Off, state.EffectivePreset);

        facade.OnAudioOutputChanged(new AudioOutputChange(AudioOutputChangeKind.Changed, null, true, Array.Empty<AudioDeviceInfo>()));
        facade.OnSoundPresetFallback(AudioPreset.Night, AudioPreset.Off, SoundPresetFallbackReason.SetRejected);
        Assert.Empty(obs.Changes);
        Assert.Empty(obs.Fallbacks);
    }
}
