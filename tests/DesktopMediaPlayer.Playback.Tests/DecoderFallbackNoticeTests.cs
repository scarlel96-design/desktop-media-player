using DesktopMediaPlayer.Engine.Mpv;
using DesktopMediaPlayer.Shell;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class DecoderFallbackNoticeTests
{
    [Fact]
    public void RepeatedSeeksBelowConfirmationWindowDoNotAccumulate()
    {
        var notice = new DecoderFallbackNotice();
        Assert.False(notice.Observe(1, 1, true, "d3d11va", 0, 0));
        for (long t = 100; t <= 1300; t += 300)
        {
            Assert.False(notice.Observe(1, 1, true, "no", t, t / 1000d));
            Assert.False(notice.Observe(1, 1, true, "no", t + 250, (t + 250) / 1000d));
            notice.Interrupt();
        }

        Assert.False(notice.Observe(1, 1, true, "no", 1600, 1.6));
        Assert.False(notice.Observe(1, 1, true, "no", 2099, 2.099));
        Assert.True(notice.Observe(1, 1, true, "no", 2100, 2.1));
        Assert.False(notice.Observe(1, 1, true, "no", 2700, 2.7));
    }

    [Fact]
    public void PausedSoftwareReportCannotConfirmOrLeakElapsedTimeIntoResume()
    {
        var notice = new DecoderFallbackNotice();
        Assert.False(notice.Observe(1, 1, true, "d3d11va", 0, 0));
        Assert.False(notice.Observe(1, 1, true, "no", 100, 0.1));
        Assert.False(notice.Observe(1, 1, false, "no", 250, 0.2));
        Assert.False(notice.Observe(1, 1, false, "no", 700, 0.2));
        Assert.False(notice.HasPendingConfirmation);
        Assert.False(notice.Observe(1, 1, true, "no", 800, 0.2));
        Assert.False(notice.Observe(1, 1, true, "no", 1300, 0.2));
        Assert.True(notice.Observe(1, 1, true, "no", 1400, 0.4));
    }

    [Theory]
    [InlineData("d3d11va", "d3d11va-copy")]
    [InlineData("d3d11va-copy", "d3d11va")]
    public void HardwareToHardwareCancelsTransientSoftwareCandidate(string first, string next)
    {
        var notice = new DecoderFallbackNotice();
        Assert.False(notice.Observe(1, 1, true, first, 0, 0));
        Assert.False(notice.Observe(1, 1, true, "no", 100, 0.1));
        Assert.False(notice.Observe(1, 1, true, next, 400, 0.4));
        Assert.False(notice.HasPendingConfirmation);
        Assert.False(notice.Observe(1, 1, true, "no", 700, 0.7));
        Assert.True(notice.Observe(1, 1, true, "no", 1200, 1.2));
    }

    [Fact]
    public void ClosedBeforeEnqueueNeverPosts()
    {
        DecoderNoticeDispatch.Post(_ => Assert.Fail("Enqueued after close"),
            () => true, () => Assert.Fail("Displayed after close"));
    }

    [Fact]
    public void ShutdownWhileEnqueuingIsIgnored()
    {
        var closed = false;
        DecoderNoticeDispatch.Post(_ =>
        {
            closed = true;
            throw new InvalidOperationException();
        }, () => closed, () => Assert.Fail("Displayed during shutdown"));
        Assert.True(closed);
    }

    [Fact]
    public void CloseAfterEnqueueSuppressesDisplay()
    {
        var closed = false;
        Action? pending = null;
        DecoderNoticeDispatch.Post(action => pending = action,
            () => closed, () => Assert.Fail("Displayed after close"));
        var callback = Assert.IsType<Action>(pending);
        closed = true;
        callback();
    }

    [Fact]
    public void LiveWindowDisplaysOnlyWhenDispatcherRunsCallback()
    {
        Action? pending = null;
        var count = 0;
        DecoderNoticeDispatch.Post(action => pending = action, () => false, () => count++);
        Assert.Equal(0, count);
        Assert.IsType<Action>(pending)();
        Assert.Equal(1, count);
    }

    [Fact]
    public void UnrelatedEnqueueFailureIsNotSilenced()
    {
        Assert.Throws<InvalidOperationException>(() =>
            DecoderNoticeDispatch.Post(_ => throw new InvalidOperationException(),
                () => false, () => Assert.Fail("Displayed after failure")));
    }
}
