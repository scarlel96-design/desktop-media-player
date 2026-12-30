using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class MotionPolicyTests
{
    [Fact]
    public void LockedDurationConstants_MatchDesignGate()
    {
        Assert.Equal(150, MotionPolicy.ChromeShowMs);
        Assert.Equal(180, MotionPolicy.ChromeHideMs);
        Assert.Equal(150, MotionPolicy.FlyoutOpenMs);
        Assert.Equal(120, MotionPolicy.FlyoutCloseMs);
        Assert.Equal(120, MotionPolicy.SeekThumbMs);
        Assert.Equal(300, MotionPolicy.OsdFadeOutMs);
    }

    [Theory]
    [InlineData(MotionPolicy.FastMs)]
    [InlineData(MotionPolicy.BaseMs)]
    [InlineData(MotionPolicy.SlowMs)]
    [InlineData(MotionPolicy.OsdFadeOutMs)]
    public void ResolveDurationMs_System_FollowsOsClientAreaAnimation(int nominalMs)
    {
        Assert.Equal(nominalMs, MotionPolicy.ResolveDurationMs(nominalMs, MotionPreference.System, osClientAreaAnimation: true));
        Assert.Equal(0, MotionPolicy.ResolveDurationMs(nominalMs, MotionPreference.System, osClientAreaAnimation: false));
    }

    [Fact]
    public void ResolveDurationMs_Full_IgnoresOsReduceMotion()
    {
        Assert.True(MotionPolicy.IsAnimationEnabled(MotionPreference.Full, osClientAreaAnimation: false));
        Assert.Equal(150, MotionPolicy.ResolveDurationMs(150, MotionPreference.Full, osClientAreaAnimation: false));
    }

    [Fact]
    public void ResolveDurationMs_Reduced_AlwaysReturnsZero()
    {
        Assert.False(MotionPolicy.IsAnimationEnabled(MotionPreference.Reduced, osClientAreaAnimation: true));
        Assert.Equal(0, MotionPolicy.ResolveDurationMs(180, MotionPreference.Reduced, osClientAreaAnimation: true));
        Assert.Equal(0, MotionPolicy.ResolveDurationMs(180, MotionPreference.Reduced, osClientAreaAnimation: false));
    }

    [Fact]
    public void ResolveDurationMs_NegativeNominal_ClampsToZero()
    {
        Assert.Equal(0, MotionPolicy.ResolveDurationMs(-50, MotionPreference.Full, osClientAreaAnimation: true));
    }

    [Theory]
    [InlineData("System", MotionPreference.System)]
    [InlineData("full", MotionPreference.Full)]
    [InlineData("Reduced", MotionPreference.Reduced)]
    public void TryParsePreference_ValidStrings_Succeeds(string raw, MotionPreference expected)
    {
        Assert.True(MotionPolicy.TryParsePreference(raw, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("None")]
    [InlineData("1")]
    public void TryParsePreference_InvalidStrings_ReturnsFalse(string? raw)
    {
        Assert.False(MotionPolicy.TryParsePreference(raw, out _));
    }
}
