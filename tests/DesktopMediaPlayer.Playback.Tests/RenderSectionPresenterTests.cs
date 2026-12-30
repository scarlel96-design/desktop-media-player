using Xunit;
using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class RenderSectionPresenterTests
{
    private static VideoRenderState MakeState(
        ToneMappingMode requested = ToneMappingMode.Auto,
        ToneMappingMode effective = ToneMappingMode.Auto,
        string curve = "auto",
        RendererKind renderer = RendererKind.GpuNext,
        HdrTransferKind content = HdrTransferKind.Pq,
        OutputTransferKind output = OutputTransferKind.Sdr,
        bool bt2020 = true,
        bool hwdec = true,
        ToneMappingFallbackReason reason = ToneMappingFallbackReason.None,
        bool applyFailed = false,
        bool hasVideo = true,
        PlaybackState playback = PlaybackState.Playing) =>
        new(requested, effective, curve, renderer, content, output, bt2020, hwdec, reason, applyFailed, hasVideo, playback);

    [Theory]
    [InlineData(PlaybackState.Idle)]
    [InlineData(PlaybackState.Stopped)]
    public void Present_IdleOrStoppedNoMedia_ShowsDashAndEnabledWithPrompt(PlaybackState playback)
    {
        var view = RenderSectionPresenter.Present(MakeState(
            renderer: RendererKind.Unknown,
            content: HdrTransferKind.Unknown,
            output: OutputTransferKind.Unknown,
            hasVideo: false,
            playback: playback));

        Assert.Equal("렌더러: 확인 중", view.RendererText);
        Assert.Equal("콘텐츠: —", view.ContentText);
        Assert.Equal("출력: 확인 중", view.DisplayText);
        Assert.Equal("톤매핑: —", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Equal(RenderSectionPresenter.ReasonNoMedia, view.ReasonText);
    }

    [Fact]
    public void Present_OpeningOrUnknownContent_ShowsChecking()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            content: HdrTransferKind.Unknown,
            output: OutputTransferKind.Unknown,
            playback: PlaybackState.Opening));

        Assert.Equal("콘텐츠: 확인 중", view.ContentText);
        Assert.Equal("톤매핑: 확인 중", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Equal(RenderSectionPresenter.ReasonChecking, view.ReasonText);
    }

    [Fact]
    public void Present_SdrContent_ShowsNotApplicableAndSdrReasonAndKeepsOptionsEnabled()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            content: HdrTransferKind.Sdr,
            output: OutputTransferKind.Sdr));

        Assert.Equal("렌더러: gpu-next", view.RendererText);
        Assert.Equal("콘텐츠: SDR", view.ContentText);
        Assert.Equal("출력: SDR 출력", view.DisplayText);
        Assert.Equal("톤매핑: 해당 없음", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Equal(RenderSectionPresenter.ReasonSdr, view.ReasonText);
    }

    [Fact]
    public void Present_PqToSdr_ShowsHdr10AndEffectiveLabelWithoutReason()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            requested: ToneMappingMode.Spline,
            effective: ToneMappingMode.Spline,
            curve: "spline",
            content: HdrTransferKind.Pq,
            output: OutputTransferKind.Sdr));

        Assert.Equal("콘텐츠: HDR10", view.ContentText);
        Assert.Equal("출력: SDR 출력", view.DisplayText);
        Assert.Equal("톤매핑: 스플라인", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Null(view.ReasonText);
    }

    [Fact]
    public void Present_HlgToSdr_ShowsHlgAndEffectiveLabel()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            requested: ToneMappingMode.Reinhard,
            effective: ToneMappingMode.Reinhard,
            curve: "reinhard",
            content: HdrTransferKind.Hlg,
            output: OutputTransferKind.Sdr));

        Assert.Equal("콘텐츠: HLG", view.ContentText);
        Assert.Equal("톤매핑: 라인하르트", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Null(view.ReasonText);
    }

    [Fact]
    public void Present_HdrContentToHdrOutput_ShowsHdrOutputWithEffectiveLabel()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            requested: ToneMappingMode.Bt2390,
            effective: ToneMappingMode.Bt2390,
            curve: "bt.2390",
            content: HdrTransferKind.Pq,
            output: OutputTransferKind.Hdr));

        Assert.Equal("출력: HDR 출력", view.DisplayText);
        Assert.Equal("HDR 출력 (톤매핑: BT.2390)", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Null(view.ReasonText);
    }

    [Fact]
    public void Present_GpuWithSplineFallback_ShowsBt2390AndFallbackReason()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            requested: ToneMappingMode.Spline,
            effective: ToneMappingMode.Bt2390,
            curve: "bt.2390",
            renderer: RendererKind.Gpu,
            content: HdrTransferKind.Pq,
            output: OutputTransferKind.Sdr,
            reason: ToneMappingFallbackReason.RendererUnsupportedCurve));

        Assert.Equal("렌더러: gpu (호환)", view.RendererText);
        Assert.Equal("톤매핑: BT.2390", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Equal(RenderSectionPresenter.ReasonGpuSplineFallback, view.ReasonText);
    }

    [Fact]
    public void Present_OtherRenderer_DisablesOptionsAndShowsUnsupportedReason()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            renderer: RendererKind.Other,
            reason: ToneMappingFallbackReason.RendererUnsupported));

        Assert.Equal("렌더러: 지원되지 않음", view.RendererText);
        Assert.Equal("톤매핑: 지원되지 않음", view.ProcessingText);
        Assert.False(view.OptionsEnabled);
        Assert.Equal(RenderSectionPresenter.ReasonRendererUnsupported, view.ReasonText);
    }

    [Fact]
    public void Present_ApplyFailed_ShowsAutoAndFailureReason()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            requested: ToneMappingMode.Clip,
            effective: ToneMappingMode.Auto,
            curve: "auto",
            reason: ToneMappingFallbackReason.SetRejected,
            applyFailed: true));

        Assert.Equal("톤매핑: 자동", view.ProcessingText);
        Assert.True(view.OptionsEnabled);
        Assert.Equal(RenderSectionPresenter.ReasonApplyFailed, view.ReasonText);
    }

    [Fact]
    public void Present_SoftwareDecoded_DoesNotAppendSoftwareDecodeLabel()
    {
        var view = RenderSectionPresenter.Present(MakeState(
            requested: ToneMappingMode.Auto,
            effective: ToneMappingMode.Auto,
            content: HdrTransferKind.Pq,
            output: OutputTransferKind.Sdr,
            hwdec: false));

        Assert.Equal("톤매핑: 자동", view.ProcessingText);
        Assert.DoesNotContain("소프트웨어", view.ProcessingText);
    }
}
