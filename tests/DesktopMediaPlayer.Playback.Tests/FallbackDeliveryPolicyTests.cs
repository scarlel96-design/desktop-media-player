using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class FallbackDeliveryPolicyTests
{
    private static DecoderFallbackNotice Armed(string mode = "d3d11va")
    {
        var policy = new DecoderFallbackNotice();
        Assert.False(policy.Observe(1, 1, true, mode, 0, 0));
        return policy;
    }

    private static long Confirm(DecoderFallbackNotice policy, long generation = 1, int track = 1, long at = 100)
    {
        Assert.False(policy.Observe(generation, track, true, "no", at, at / 1000d));
        Assert.True(policy.Observe(generation, track, true, "no", at + 500, (at + 500) / 1000d));
        Assert.NotEqual(0, policy.PendingAttempt);
        return policy.PendingAttempt;
    }

    [Fact]
    public void NullTrackInterruptsButRetainsHardwareForSameTrack()
    {
        var policy = Armed();
        Assert.False(policy.Observe(1, 1, true, "no", 100, 0.1));
        Assert.False(policy.Observe(1, null, true, "no", 400, 0.4));
        Assert.True(policy.HasPendingConfirmation);
        Confirm(policy, at: 600);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void KnownDifferentTrackCannotInheritHardwareHistory(int next)
    {
        var policy = Armed();
        Assert.False(policy.Observe(1, null, true, "no", 100, 0.1));
        Assert.False(policy.Observe(1, next, true, "no", 200, 0.2));
        Assert.False(policy.Observe(1, next, true, "no", 800, 0.8));
        Assert.False(policy.HasPendingConfirmation);
    }

    [Fact]
    public void CanceledAttemptCanRetryButSuccessfulAttemptIsConsumed()
    {
        var policy = Armed();
        var first = Confirm(policy);
        Assert.False(policy.HasPendingConfirmation);
        Assert.False(policy.Observe(1, 1, true, "no", 700, 0.7));
        policy.CompleteDelivery(1, first, false);
        Assert.True(policy.HasPendingConfirmation);
        var second = Confirm(policy, at: 1000);
        Assert.NotEqual(first, second);
        policy.CompleteDelivery(1, first, true); // Late acknowledgment of the canceled attempt.
        Assert.Equal(second, policy.PendingAttempt);
        policy.CompleteDelivery(1, second, true);
        Assert.False(policy.Observe(1, 1, true, "d3d11va-copy", 1600, 1.6));
        Assert.False(policy.Observe(1, 1, true, "no", 1700, 1.7));
        Assert.False(policy.Observe(1, 1, true, "no", 2300, 2.3));
    }

    [Fact]
    public void OldAcknowledgementCannotConsumeNewMedia()
    {
        var policy = Armed();
        var oldAttempt = Confirm(policy);
        Assert.False(policy.Observe(2, 1, true, "d3d11va", 700, 0));
        var nextAttempt = Confirm(policy, 2, at: 800);
        policy.CompleteDelivery(1, oldAttempt, true);
        Assert.Equal(nextAttempt, policy.PendingAttempt);
        policy.CompleteDelivery(2, nextAttempt, true);
        Assert.Equal(0, policy.PendingAttempt);
    }

    [Fact]
    public void ObservationsFromOldGenerationCannotEraseNewHardwareHistory()
    {
        var policy = Armed();
        Assert.False(policy.Observe(2, 1, true, "d3d11va", 100, 0));
        Assert.False(policy.Observe(1, 9, true, "no", 130, 0.13));
        Confirm(policy, 2, at: 200);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    [InlineData("software")]
    public void UnrecognizedSignalCannotConfirm(string? decoder)
    {
        var policy = Armed();
        Assert.False(policy.Observe(1, 1, true, "no", 100, 0.1));
        Assert.False(policy.Observe(1, 1, true, decoder, 700, 0.7));
        Assert.False(policy.HasPendingConfirmation);
        Confirm(policy, at: 800);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(-1.0)]
    public void InvalidPositionInterrupts(double position)
    {
        var policy = Armed();
        Assert.False(policy.Observe(1, 1, true, "no", 100, 0.1));
        Assert.False(policy.Observe(1, 1, true, "no", 700, position));
        Assert.False(policy.HasPendingConfirmation);
        Confirm(policy, at: 800);
    }

    [Theory]
    [InlineData(700, 0.0)]
    [InlineData(700, 90.0)]
    [InlineData(1601, 1.6)]
    public void SeekLikeDiscontinuityOrLongGapCannotConfirm(long tick, double pos)
    {
        var policy = Armed();
        Assert.False(policy.Observe(1, 1, true, "no", 100, 0.1));
        Assert.False(policy.Observe(1, 1, true, "no", tick, pos));
        policy.Interrupt();
        Confirm(policy, at: 1800);
    }

    [Fact]
    public void SoftwareFromStartAndAudioOnlyDoNotNotify()
    {
        var policy = new DecoderFallbackNotice();
        Assert.False(policy.Observe(1, 1, true, "no", 0, 0));
        Assert.False(policy.Observe(1, 1, true, "no", 600, 0.6));
        Assert.False(policy.Observe(1, null, true, "d3d11va", 700, 0.7));
        Assert.False(policy.Observe(1, null, true, "no", 1400, 1.4));
        Assert.False(policy.HasPendingConfirmation);
    }

    [Theory]
    [InlineData(1, 1, false, true, true)]
    [InlineData(1, 2, false, true, false)]
    [InlineData(1, 1, false, false, false)]
    [InlineData(1, 1, true, true, false)]
    public void DeliveryRequiresSameGenerationAndLivePlayback(long sample, long current, bool disposed, bool playing, bool expected)
        => Assert.Equal(expected, DecoderFallbackNotice.CanDeliver(sample, current, disposed, playing));
}
