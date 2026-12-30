using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class MpvCommandStateTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(-1, false)]
    [InlineData(-5, false)]
    [InlineData(-12, false)]
    public void ShouldApplyCommandState_TrueOnlyWhenRcNonNegative(int rc, bool expected)
    {
        Assert.Equal(expected, MpvPlaybackEngine.ShouldApplyCommandState(rc));
    }

    [Theory]
    [InlineData(PlaybackState.Paused, PlaybackState.Playing, 0, PlaybackState.Playing)]
    [InlineData(PlaybackState.Paused, PlaybackState.Playing, -1, PlaybackState.Paused)]
    [InlineData(PlaybackState.Playing, PlaybackState.Paused, 0, PlaybackState.Paused)]
    [InlineData(PlaybackState.Playing, PlaybackState.Paused, -12, PlaybackState.Playing)]
    [InlineData(PlaybackState.Playing, PlaybackState.Stopped, 0, PlaybackState.Stopped)]
    [InlineData(PlaybackState.Playing, PlaybackState.Stopped, -1, PlaybackState.Playing)]
    [InlineData(PlaybackState.Playing, PlaybackState.Idle, 0, PlaybackState.Idle)]
    [InlineData(PlaybackState.Playing, PlaybackState.Idle, -5, PlaybackState.Playing)]
    public void ResolveCommandState_TransitionsOnlyWhenRcNonNegative(
        PlaybackState current,
        PlaybackState target,
        int rc,
        PlaybackState expected)
    {
        Assert.Equal(expected, MpvPlaybackEngine.ResolveCommandState(current, target, rc));
    }
}
