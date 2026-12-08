using DesktopMediaPlayer.Shell;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class OsdNoticePolicyTests
{
    [Fact]
    public void KeepsOnlyLatestNormalMessageUntilExactProtectionBoundary()
    {
        var policy = new OsdNoticePolicy();
        Assert.True(policy.Request("fallback", 0, OsdPriority.System));
        Assert.False(policy.Request("volume", 200));
        Assert.False(policy.Request("subtitle delay", 1999));
        Assert.Null(policy.TakeDeferred(1999));
        Assert.Equal(1, policy.OpacityAt(1999));
        Assert.Equal("subtitle delay", policy.TakeDeferred(2000));
        Assert.Null(policy.TakeDeferred(2000));
        Assert.True(policy.Request("subtitle delay", 2000));
        Assert.Equal(1, policy.OpacityAt(3200));
    }

    [Fact]
    public void SystemNoticeTimesOutAfterFourSecondsIncludingFade()
    {
        var policy = new OsdNoticePolicy();
        Assert.True(policy.Request("fallback", 0, OsdPriority.System));
        Assert.Null(policy.TakeDeferred(2000));
        Assert.Equal(1, policy.OpacityAt(3700));
        Assert.Equal(0.5, policy.OpacityAt(3850));
        Assert.Equal(0, policy.OpacityAt(4000));
    }

    [Fact]
    public void ErrorCancelsProtectedSystemAndDeferredMessage()
    {
        var policy = new OsdNoticePolicy();
        Assert.True(policy.Request("fallback", 0, OsdPriority.System));
        Assert.False(policy.Request("volume", 500));
        Assert.True(policy.CancelSystem());
        Assert.Equal(0, policy.OpacityAt(550));
        Assert.Null(policy.TakeDeferred(2000));
        Assert.False(policy.CancelSystem());
    }

    [Fact]
    public void DefaultNormalMessagesKeepLegacyReplaceAndFadeBehavior()
    {
        var policy = new OsdNoticePolicy();
        Assert.True(policy.Request("volume", 0));
        Assert.True(policy.Request("seek", 200));
        Assert.False(policy.CancelSystem());
        Assert.Equal(1, policy.OpacityAt(1400));
        Assert.Equal(0.5, policy.OpacityAt(1550));
        Assert.Equal(0, policy.OpacityAt(1700));
        Assert.Null(policy.TakeDeferred(1800));
    }

    [Fact]
    public void NormalMayReplaceUnprotectedSystem()
    {
        var policy = new OsdNoticePolicy();
        Assert.True(policy.Request("fallback", 0, OsdPriority.System));
        Assert.True(policy.Request("volume", 2000));
        Assert.False(policy.CancelSystem());
        Assert.Equal(0, policy.OpacityAt(3500));
    }

    [Fact]
    public void SystemImmediatelySupersedesNormal()
    {
        var policy = new OsdNoticePolicy();
        Assert.True(policy.Request("volume", 0));
        Assert.True(policy.Request("fallback", 100, OsdPriority.System));
        Assert.False(policy.Request("seek", 2000));
        Assert.Equal("seek", policy.TakeDeferred(2100));
    }
}
