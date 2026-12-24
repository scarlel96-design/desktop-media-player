using Xunit;
using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Engine.Mpv;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class HdrToneMappingPolicyTests
{
    [Theory]
    [InlineData(ToneMappingMode.Auto, "auto")]
    [InlineData(ToneMappingMode.Bt2390, "bt.2390")]
    [InlineData(ToneMappingMode.Spline, "spline")]
    [InlineData(ToneMappingMode.Reinhard, "reinhard")]
    [InlineData(ToneMappingMode.Clip, "clip")]
    public void ToMpvValue_AllFiveModes_MatchExactMpvStrings(ToneMappingMode mode, string expected)
    {
        Assert.Equal(expected, HdrToneMappingPolicy.ToMpvValue(mode));
    }

    [Theory]
    [InlineData((ToneMappingMode)(-1))]
    [InlineData((ToneMappingMode)99)]
    public void NormalizeMode_UndefinedEnum_FallsBackToAuto(ToneMappingMode invalid)
    {
        Assert.Equal(ToneMappingMode.Auto, HdrToneMappingPolicy.NormalizeMode(invalid));
        Assert.Equal("auto", HdrToneMappingPolicy.ToMpvValue(invalid));
    }

    [Theory]
    [InlineData(ToneMappingMode.Auto, "auto")]
    [InlineData(ToneMappingMode.Bt2390, "bt.2390")]
    [InlineData(ToneMappingMode.Spline, "spline")]
    [InlineData(ToneMappingMode.Reinhard, "reinhard")]
    [InlineData(ToneMappingMode.Clip, "clip")]
    public void ResolveCurve_GpuNext_AllModesSupportedWithoutFallback(ToneMappingMode mode, string expectedCurve)
    {
        var r = HdrToneMappingPolicy.ResolveCurve(mode, RendererKind.GpuNext);
        Assert.True(r.ShouldApply);
        Assert.Equal(mode, r.EffectiveMode);
        Assert.Equal(expectedCurve, r.TargetCurve);
        Assert.Equal(ToneMappingFallbackReason.None, r.FallbackReason);
    }

    [Fact]
    public void ResolveCurve_GpuWithSpline_MapsToBt2390WithRendererUnsupportedCurve()
    {
        var r = HdrToneMappingPolicy.ResolveCurve(ToneMappingMode.Spline, RendererKind.Gpu);
        Assert.True(r.ShouldApply);
        Assert.Equal(ToneMappingMode.Bt2390, r.EffectiveMode);
        Assert.Equal("bt.2390", r.TargetCurve);
        Assert.Equal(ToneMappingFallbackReason.RendererUnsupportedCurve, r.FallbackReason);
    }

    [Theory]
    [InlineData(ToneMappingMode.Auto, "auto")]
    [InlineData(ToneMappingMode.Bt2390, "bt.2390")]
    [InlineData(ToneMappingMode.Reinhard, "reinhard")]
    [InlineData(ToneMappingMode.Clip, "clip")]
    public void ResolveCurve_GpuWithOtherFourModes_UsesRequestedCurve(ToneMappingMode mode, string expectedCurve)
    {
        var r = HdrToneMappingPolicy.ResolveCurve(mode, RendererKind.Gpu);
        Assert.True(r.ShouldApply);
        Assert.Equal(mode, r.EffectiveMode);
        Assert.Equal(expectedCurve, r.TargetCurve);
        Assert.Equal(ToneMappingFallbackReason.None, r.FallbackReason);
    }

    [Theory]
    [InlineData(ToneMappingMode.Auto, "auto")]
    [InlineData(ToneMappingMode.Bt2390, "bt.2390")]
    [InlineData(ToneMappingMode.Spline, "spline")]
    [InlineData(ToneMappingMode.Reinhard, "reinhard")]
    [InlineData(ToneMappingMode.Clip, "clip")]
    public void ResolveCurve_UnknownRenderer_PreservesRequestedMode(ToneMappingMode mode, string expectedCurve)
    {
        var r = HdrToneMappingPolicy.ResolveCurve(mode, RendererKind.Unknown);
        Assert.True(r.ShouldApply);
        Assert.Equal(mode, r.EffectiveMode);
        Assert.Equal(expectedCurve, r.TargetCurve);
        Assert.Equal(ToneMappingFallbackReason.None, r.FallbackReason);
    }

    [Theory]
    [InlineData(ToneMappingMode.Auto)]
    [InlineData(ToneMappingMode.Spline)]
    [InlineData(ToneMappingMode.Bt2390)]
    public void ResolveCurve_OtherRenderer_DoesNotApplyAndReportsUnsupported(ToneMappingMode mode)
    {
        var r = HdrToneMappingPolicy.ResolveCurve(mode, RendererKind.Other);
        Assert.False(r.ShouldApply);
        Assert.Equal(ToneMappingMode.Auto, r.EffectiveMode);
        Assert.Equal(ToneMappingFallbackReason.RendererUnsupported, r.FallbackReason);
    }

    [Theory]
    [InlineData("pq", HdrTransferKind.Pq)]
    [InlineData("PQ", HdrTransferKind.Pq)]
    [InlineData("hlg", HdrTransferKind.Hlg)]
    [InlineData("HLG", HdrTransferKind.Hlg)]
    [InlineData("bt.1886", HdrTransferKind.Sdr)]
    [InlineData("srgb", HdrTransferKind.Sdr)]
    [InlineData("gamma2.2", HdrTransferKind.Sdr)]
    [InlineData("auto", HdrTransferKind.Sdr)]
    [InlineData("v-log", HdrTransferKind.Sdr)]
    [InlineData(null, HdrTransferKind.Unknown)]
    [InlineData("", HdrTransferKind.Unknown)]
    [InlineData("   ", HdrTransferKind.Unknown)]
    public void ClassifyContent_GammaValues_ClassifiedCorrectly(string? gamma, HdrTransferKind expected)
    {
        Assert.Equal(expected, HdrToneMappingPolicy.ClassifyContent(gamma, hasVideo: true));
    }

    [Fact]
    public void ClassifyContent_NoVideo_ReturnsUnknown()
    {
        Assert.Equal(HdrTransferKind.Unknown, HdrToneMappingPolicy.ClassifyContent("pq", hasVideo: false));
    }

    [Theory]
    [InlineData("pq", OutputTransferKind.Hdr)]
    [InlineData("PQ", OutputTransferKind.Hdr)]
    [InlineData("hlg", OutputTransferKind.Hdr)]
    [InlineData("HLG", OutputTransferKind.Hdr)]
    [InlineData("bt.1886", OutputTransferKind.Sdr)]
    [InlineData("srgb", OutputTransferKind.Sdr)]
    [InlineData(null, OutputTransferKind.Unknown)]
    [InlineData("", OutputTransferKind.Unknown)]
    public void ClassifyOutput_TargetGamma_ClassifiedCorrectly(string? targetGamma, OutputTransferKind expected)
    {
        Assert.Equal(expected, HdrToneMappingPolicy.ClassifyOutput(targetGamma));
    }

    [Theory]
    [InlineData("gpu-next", RendererKind.GpuNext)]
    [InlineData("GPU-NEXT", RendererKind.GpuNext)]
    [InlineData("gpu", RendererKind.Gpu)]
    [InlineData("GPU", RendererKind.Gpu)]
    [InlineData(null, RendererKind.Unknown)]
    [InlineData("", RendererKind.Unknown)]
    [InlineData("   ", RendererKind.Unknown)]
    [InlineData("gpu-next,gpu", RendererKind.Other)]
    [InlineData("direct3d", RendererKind.Other)]
    public void ClassifyRenderer_CurrentVo_ClassifiedCorrectly(string? currentVo, RendererKind expected)
    {
        Assert.Equal(expected, HdrToneMappingPolicy.ClassifyRenderer(currentVo));
    }

    [Fact]
    public void ResolveCurve_RendererTransition_GpuNextToGpuToGpuNext_RestoresSpline()
    {
        var step1 = HdrToneMappingPolicy.ResolveCurve(ToneMappingMode.Spline, RendererKind.GpuNext);
        Assert.Equal("spline", step1.TargetCurve);
        Assert.Equal(ToneMappingMode.Spline, step1.EffectiveMode);
        Assert.Equal(ToneMappingFallbackReason.None, step1.FallbackReason);

        var step2 = HdrToneMappingPolicy.ResolveCurve(ToneMappingMode.Spline, RendererKind.Gpu);
        Assert.Equal("bt.2390", step2.TargetCurve);
        Assert.Equal(ToneMappingMode.Bt2390, step2.EffectiveMode);
        Assert.Equal(ToneMappingFallbackReason.RendererUnsupportedCurve, step2.FallbackReason);

        var step3 = HdrToneMappingPolicy.ResolveCurve(ToneMappingMode.Spline, RendererKind.GpuNext);
        Assert.Equal("spline", step3.TargetCurve);
        Assert.Equal(ToneMappingMode.Spline, step3.EffectiveMode);
        Assert.Equal(ToneMappingFallbackReason.None, step3.FallbackReason);
    }

    [Theory]
    [InlineData(ToneMappingFallbackReason.None, ToneMappingMode.Bt2390, true)]
    [InlineData(ToneMappingFallbackReason.SetRejected, ToneMappingMode.Spline, true)]
    [InlineData(ToneMappingFallbackReason.RendererUnsupportedCurve, ToneMappingMode.Bt2390, true)]
    [InlineData(ToneMappingFallbackReason.RendererUnsupportedCurve, ToneMappingMode.Spline, false)]
    public void ShouldNotifyPreemptiveDowngrade_SkippedGpuSpline_NotifiesOnlyWhenDowngradeIsNew(
        ToneMappingFallbackReason previousReason,
        ToneMappingMode previousRequested,
        bool expected)
    {
        var resolution = HdrToneMappingPolicy.ResolveCurve(ToneMappingMode.Spline, RendererKind.Gpu);
        Assert.Equal(ToneMappingFallbackReason.RendererUnsupportedCurve, resolution.FallbackReason);
        Assert.Equal(
            expected,
            HdrToneMappingPolicy.ShouldNotifyPreemptiveDowngrade(
                resolution.FallbackReason,
                previousReason,
                previousRequested,
                ToneMappingMode.Spline));
    }

    [Theory]
    [InlineData(ToneMappingFallbackReason.None)]
    [InlineData(ToneMappingFallbackReason.RendererUnsupported)]
    [InlineData(ToneMappingFallbackReason.SetRejected)]
    public void ShouldNotifyPreemptiveDowngrade_WithoutPreemptiveDowngrade_ReturnsFalse(ToneMappingFallbackReason newReason)
    {
        Assert.False(HdrToneMappingPolicy.ShouldNotifyPreemptiveDowngrade(
            newReason,
            ToneMappingFallbackReason.None,
            ToneMappingMode.Auto,
            ToneMappingMode.Spline));
    }

    [Theory]
    [InlineData("bt.2390", true)]
    [InlineData("spline", true)]
    [InlineData("reinhard", true)]
    [InlineData("clip", true)]
    [InlineData("auto", false)]
    public void ShouldResetToAutoAfterFailure_SkipsRedundantResetWhenTargetIsAuto(string targetCurve, bool expected)
    {
        Assert.Equal(expected, HdrToneMappingPolicy.ShouldResetToAutoAfterFailure(targetCurve));
    }

    [Fact]
    public void ShouldResetToAutoAfterFailure_AutoModeTarget_IsCurveAuto()
    {
        var target = HdrToneMappingPolicy.ResolveCurve(ToneMappingMode.Auto, RendererKind.GpuNext).TargetCurve;
        Assert.Equal(HdrToneMappingPolicy.CurveAuto, target);
        Assert.False(HdrToneMappingPolicy.ShouldResetToAutoAfterFailure(target));
    }
}
