using DesktopMediaPlayer.Playback;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class ScrubCoalescerTests
{
    [Fact]
    public void DefaultThrottleMs_Is100Ms_PerG3()
    {
        Assert.Equal(100, ScrubCoalescer.DefaultThrottleMs);
        Assert.True(ScrubCoalescer.DefaultThrottleTicks >= 1);
    }

    [Fact]
    public void SingleClick_EmitsZeroPreviewsAndOneFinal()
    {
        var c = new ScrubCoalescer(throttleTicks: 100);
        c.OnPress(25.0, timestamp: 1000);

        Assert.Equal(ScrubState.Pressed, c.State);

        var release = c.OnRelease(25.0, timestamp: 1020);

        Assert.Equal(ScrubActionKind.IssueFinal, release.Kind);
        Assert.Equal(25.0, release.TargetSeconds);
        Assert.Equal(1020, release.InputTimestamp);
        Assert.Equal(0, release.CoalescedCount);
        Assert.Equal(ScrubState.Idle, c.State);
    }

    [Fact]
    public void PressWithSameValueMove_RemainsSingleClick()
    {
        var c = new ScrubCoalescer(throttleTicks: 100);
        c.OnPress(10.0, timestamp: 1000);

        var same = c.OnMove(10.0, timestamp: 1005);
        Assert.Equal(ScrubActionKind.None, same.Kind);
        Assert.Equal(ScrubState.Pressed, c.State);

        var release = c.OnRelease(10.0, timestamp: 1010);
        Assert.Equal(ScrubActionKind.IssueFinal, release.Kind);
        Assert.Equal(0, release.CoalescedCount);
    }

    [Fact]
    public void ContinuousDrag_ThrottlesPreviewsAndAlwaysEmitsLatestValue()
    {
        var c = new ScrubCoalescer(throttleTicks: 100);
        c.OnPress(10.0, timestamp: 1000);

        // First move issues preview immediately
        var p1 = c.OnMove(12.0, timestamp: 1010);
        Assert.Equal(ScrubActionKind.IssuePreview, p1.Kind);
        Assert.Equal(12.0, p1.TargetSeconds);
        Assert.Equal(0, p1.CoalescedCount);

        // Rapid moves within 100 ticks are coalesced
        Assert.Equal(ScrubActionKind.None, c.OnMove(15.0, timestamp: 1030).Kind);
        Assert.Equal(ScrubActionKind.None, c.OnMove(20.0, timestamp: 1060).Kind);
        Assert.Equal(ScrubActionKind.None, c.OnMove(24.0, timestamp: 1090).Kind);
        Assert.True(c.HasPendingPreview);

        // Move at >= 100 ticks after p1 emits latest value (30.0) with 3 coalesced
        var p2 = c.OnMove(30.0, timestamp: 1110);
        Assert.Equal(ScrubActionKind.IssuePreview, p2.Kind);
        Assert.Equal(30.0, p2.TargetSeconds);
        Assert.Equal(1110, p2.InputTimestamp);
        Assert.Equal(3, p2.CoalescedCount);
        Assert.False(c.HasPendingPreview);
    }

    [Fact]
    public void PausedDrag_OnTickEmitsPendingPreviewOnceThrottleElapsed()
    {
        var c = new ScrubCoalescer(throttleTicks: 100);
        c.OnPress(0.0, timestamp: 1000);
        Assert.Equal(ScrubActionKind.IssuePreview, c.OnMove(5.0, timestamp: 1010).Kind);

        Assert.Equal(ScrubActionKind.None, c.OnMove(18.0, timestamp: 1040).Kind);
        Assert.Equal(ScrubActionKind.None, c.OnTick(timestamp: 1080).Kind);

        var tickDecision = c.OnTick(timestamp: 1110);
        Assert.Equal(ScrubActionKind.IssuePreview, tickDecision.Kind);
        Assert.Equal(18.0, tickDecision.TargetSeconds);
        Assert.Equal(1040, tickDecision.InputTimestamp);
        Assert.Equal(0, tickDecision.CoalescedCount);

        // Subsequent tick with no new move emits nothing
        Assert.Equal(ScrubActionKind.None, c.OnTick(timestamp: 1300).Kind);
    }

    [Fact]
    public void ReleaseDuringDrag_CancelsPendingPreviewAndEmitsOneFinalWithCoalescedCount()
    {
        var c = new ScrubCoalescer(throttleTicks: 100);
        c.OnPress(0.0, timestamp: 1000);
        Assert.Equal(ScrubActionKind.IssuePreview, c.OnMove(10.0, timestamp: 1010).Kind);

        Assert.Equal(ScrubActionKind.None, c.OnMove(20.0, timestamp: 1030).Kind);
        Assert.Equal(ScrubActionKind.None, c.OnMove(35.0, timestamp: 1050).Kind);

        var final = c.OnRelease(40.0, timestamp: 1070);
        Assert.Equal(ScrubActionKind.IssueFinal, final.Kind);
        Assert.Equal(40.0, final.TargetSeconds);
        Assert.Equal(1070, final.InputTimestamp);
        Assert.Equal(2, final.CoalescedCount);
        Assert.Equal(ScrubState.Idle, c.State);

        // Pending preview must not fire after release
        Assert.Equal(ScrubActionKind.None, c.OnTick(timestamp: 1500).Kind);
    }

    [Fact]
    public void UpFollowedByLostCapture_EmitsFinalStrictlyOnce()
    {
        var c = new ScrubCoalescer(throttleTicks: 100);
        c.OnPress(5.0, timestamp: 1000);
        c.OnMove(15.0, timestamp: 1010);

        var first = c.OnRelease(15.0, timestamp: 1020);
        var duplicate = c.OnRelease(15.0, timestamp: 1021);

        Assert.Equal(ScrubActionKind.IssueFinal, first.Kind);
        Assert.Equal(ScrubActionKind.None, duplicate.Kind);
    }

    [Fact]
    public void Cancel_ClearsPendingPreviewAndSuppressesFinal()
    {
        var c = new ScrubCoalescer(throttleTicks: 100);
        c.OnPress(0.0, timestamp: 1000);
        c.OnMove(5.0, timestamp: 1010);
        c.OnMove(12.0, timestamp: 1030);
        Assert.True(c.HasPendingPreview);

        c.Cancel();

        Assert.Equal(ScrubState.Idle, c.State);
        Assert.False(c.HasPendingPreview);
        Assert.Equal(ScrubActionKind.None, c.OnTick(timestamp: 2000).Kind);
        Assert.Equal(ScrubActionKind.None, c.OnRelease(12.0, timestamp: 2010).Kind);
    }
}
