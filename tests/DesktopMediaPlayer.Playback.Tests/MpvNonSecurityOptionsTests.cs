using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class MpvNonSecurityOptionsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void NonSecurityOptionFailure_RcNonNegative_ReturnsNull(int rc)
    {
        Assert.Null(MpvPlaybackEngine.NonSecurityOptionFailure("hwdec", rc, string.Empty, "pre_init"));
        Assert.Null(MpvPlaybackEngine.NonSecurityOptionFailure("pause", rc, string.Empty, "observe"));
    }

    [Theory]
    [InlineData("hwdec", -5, "option not found", "pre_init")]
    [InlineData("gpu-shader-cache-dir", -6, "option format", "pre_init_cache")]
    [InlineData("wid", -7, "option error", "wid")]
    [InlineData("d3d11-adapter", -5, "option not found", "gpu_policy")]
    [InlineData("vo", -7, "option error", "diag")]
    [InlineData("pause", -5, "property not found", "observe")]
    [InlineData("volume", -6, "property format", "post_init")]
    [InlineData("log-level", -7, "invalid parameter", "log_level")]
    public void NonSecurityOptionFailure_RcNegative_FormatsNameRcErrorPhase(
        string name, int rc, string errorText, string phase)
    {
        var msg = MpvPlaybackEngine.NonSecurityOptionFailure(name, rc, errorText, phase);

        Assert.Equal($"name={name} rc={rc} error={errorText} phase={phase}", msg);
    }

    [Fact]
    public void NonSecurityOptionFailure_DoesNotIncludeValue()
    {
        var msg = MpvPlaybackEngine.NonSecurityOptionFailure(
            "gpu-shader-cache-dir",
            -7,
            "error setting option",
            "pre_init_cache");

        Assert.NotNull(msg);
        Assert.DoesNotContain("value=", msg, System.StringComparison.Ordinal);
        Assert.Equal("name=gpu-shader-cache-dir rc=-7 error=error setting option phase=pre_init_cache", msg);
    }

    [Fact]
    public void ClassifyNonSecurityOption_OscNotFound_ReturnsAbsent()
    {
        Assert.Equal(
            MpvPlaybackEngine.NonSecurityOptionResult.Absent,
            MpvPlaybackEngine.ClassifyNonSecurityOption("osc", MpvPlaybackEngine.MpvErrorOptionNotFound));
    }

    [Theory]
    [InlineData("osc", 0)]
    [InlineData("osc", 1)]
    [InlineData("hwdec", 0)]
    public void ClassifyNonSecurityOption_NonNegativeRc_ReturnsOk(string name, int rc)
    {
        Assert.Equal(
            MpvPlaybackEngine.NonSecurityOptionResult.Ok,
            MpvPlaybackEngine.ClassifyNonSecurityOption(name, rc));
    }

    [Theory]
    [InlineData("osc", -7)]
    [InlineData("hwdec", -5)]
    [InlineData("vo", -5)]
    [InlineData("ytdl", -5)]
    public void ClassifyNonSecurityOption_OtherErrorsOrUntoleratedNames_ReturnsFailed(string name, int rc)
    {
        Assert.Equal(
            MpvPlaybackEngine.NonSecurityOptionResult.Failed,
            MpvPlaybackEngine.ClassifyNonSecurityOption(name, rc));
    }

    [Fact]
    public void ClassifySecurityOption_RemainsSeparateFromNonSecurityAbsentList()
    {
        Assert.Equal(
            MpvPlaybackEngine.SecurityOptionResult.Absent,
            MpvPlaybackEngine.ClassifySecurityOption("ytdl", MpvPlaybackEngine.MpvErrorOptionNotFound));
        Assert.Equal(
            MpvPlaybackEngine.SecurityOptionResult.Failed,
            MpvPlaybackEngine.ClassifySecurityOption("osc", MpvPlaybackEngine.MpvErrorOptionNotFound));
    }

    [Fact]
    public void ShouldLogEndFile_SkipsOnlyStale()
    {
        Assert.False(MpvPlaybackEngine.ShouldLogEndFile(EndFileAction.IgnoreStale));
        Assert.True(MpvPlaybackEngine.ShouldLogEndFile(EndFileAction.Process));
    }
}
