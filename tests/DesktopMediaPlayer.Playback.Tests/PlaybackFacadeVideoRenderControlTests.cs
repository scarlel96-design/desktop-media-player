using Xunit;
using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class PlaybackFacadeVideoRenderControlTests
{
    private sealed class RecordingRenderObserver : IVideoRenderObserver
    {
        public List<VideoRenderChange> Changes { get; } = new();
        public List<(ToneMappingMode Requested, ToneMappingMode Effective, ToneMappingFallbackReason Reason)> Fallbacks { get; } = new();

        public void OnVideoRenderChanged(VideoRenderChange change) => Changes.Add(change);

        public void OnToneMappingFallback(ToneMappingMode requested, ToneMappingMode effective, ToneMappingFallbackReason reason) =>
            Fallbacks.Add((requested, effective, reason));
    }

    private sealed class ThrowingRenderObserver : IVideoRenderObserver
    {
        public void OnVideoRenderChanged(VideoRenderChange change) => throw new InvalidOperationException("boom");
        public void OnToneMappingFallback(ToneMappingMode requested, ToneMappingMode effective, ToneMappingFallbackReason reason) => throw new InvalidOperationException("boom");
    }

    [Fact]
    public void SetToneMapping_AndGetVideoRenderState_DelegateWhenInnerImplementsIVideoRenderControl()
    {
        var inner = new FakeVideoRenderPlaybackEngine
        {
            Renderer = RendererKind.GpuNext,
            Content = HdrTransferKind.Pq,
            Output = OutputTransferKind.Sdr,
            EffectiveCurve = "spline",
            OnSetToneMapping = m => m,
        };
        using var facade = new PlaybackFacade(inner);

        var effective = facade.SetToneMapping(ToneMappingMode.Spline);
        var state = facade.GetVideoRenderState();

        Assert.Equal(ToneMappingMode.Spline, effective);
        Assert.Equal(new[] { ToneMappingMode.Spline }, inner.ToneMappingCalls);
        Assert.Equal(ToneMappingMode.Spline, state.RequestedMode);
        Assert.Equal(ToneMappingMode.Spline, state.EffectiveMode);
        Assert.Equal(RendererKind.GpuNext, state.Renderer);
        Assert.Equal(HdrTransferKind.Pq, state.Content);
    }

    [Fact]
    public void WhenInnerDoesNotImplementIVideoRenderControl_ReturnsSafeDefaults()
    {
        var inner = new FakePlaybackEngine();
        using var facade = new PlaybackFacade(inner);

        var effective = facade.SetToneMapping(ToneMappingMode.Bt2390);
        var state = facade.GetVideoRenderState();

        Assert.Equal(ToneMappingMode.Auto, effective);
        Assert.Equal(ToneMappingMode.Auto, state.RequestedMode);
        Assert.Equal(ToneMappingMode.Auto, state.EffectiveMode);
        Assert.Equal("auto", state.EffectiveCurve);
        Assert.Equal(RendererKind.Unknown, state.Renderer);
        Assert.Equal(HdrTransferKind.Unknown, state.Content);
        Assert.Equal(OutputTransferKind.Unknown, state.Output);
        Assert.False(state.ApplyFailed);
    }

    [Fact]
    public void AfterDispose_RenderControlAndObserversAreSafeNoOps()
    {
        var inner = new FakeVideoRenderPlaybackEngine();
        var facade = new PlaybackFacade(inner);
        var observer = new RecordingRenderObserver();
        facade.AddRenderObserver(observer);

        facade.Dispose();

        Assert.Equal(ToneMappingMode.Auto, facade.SetToneMapping(ToneMappingMode.Clip));
        Assert.Empty(inner.ToneMappingCalls);

        var state = facade.GetVideoRenderState();
        Assert.Equal(ToneMappingMode.Auto, state.EffectiveMode);
        Assert.Equal(PlaybackState.Idle, state.PlaybackState);

        var lateObserver = new RecordingRenderObserver();
        facade.AddRenderObserver(lateObserver);
        facade.OnVideoRenderChanged(new VideoRenderChange(state, true, false));
        facade.OnToneMappingFallback(ToneMappingMode.Spline, ToneMappingMode.Bt2390, ToneMappingFallbackReason.RendererUnsupportedCurve);
        facade.RemoveRenderObserver(lateObserver);

        Assert.Empty(observer.Changes);
        Assert.Empty(observer.Fallbacks);
        Assert.Empty(lateObserver.Changes);
        Assert.Empty(lateObserver.Fallbacks);
    }

    [Fact]
    public void Observers_FanOutAndIsolateExceptions()
    {
        var inner = new FakeVideoRenderPlaybackEngine();
        using var facade = new PlaybackFacade(inner);
        var throwing = new ThrowingRenderObserver();
        var recording = new RecordingRenderObserver();
        facade.AddRenderObserver(throwing);
        facade.AddRenderObserver(recording);

        var snapshot = inner.GetVideoRenderState();
        facade.OnVideoRenderChanged(new VideoRenderChange(snapshot, RendererChanged: true, ContentChanged: true));
        facade.OnToneMappingFallback(ToneMappingMode.Spline, ToneMappingMode.Bt2390, ToneMappingFallbackReason.RendererUnsupportedCurve);

        Assert.Single(recording.Changes);
        Assert.True(recording.Changes[0].RendererChanged);
        Assert.True(recording.Changes[0].ContentChanged);
        Assert.Single(recording.Fallbacks);
        Assert.Equal((ToneMappingMode.Spline, ToneMappingMode.Bt2390, ToneMappingFallbackReason.RendererUnsupportedCurve), recording.Fallbacks[0]);
    }
}
