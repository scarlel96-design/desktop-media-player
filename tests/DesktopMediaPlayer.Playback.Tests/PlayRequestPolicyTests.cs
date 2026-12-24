using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Playback;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class PlayRequestPolicyTests
{
    [Theory]
    [InlineData(PlaybackState.Idle, 2, 1, 1)]
    [InlineData(PlaybackState.Idle, 2, 0, 0)]
    [InlineData(PlaybackState.Idle, 2, -1, 0)]
    [InlineData(PlaybackState.Idle, 2, 5, 0)]
    [InlineData(PlaybackState.Idle, 2, 2, 0)]
    [InlineData(PlaybackState.Stopped, 2, 1, 1)]
    [InlineData(PlaybackState.Stopped, 1, 0, 0)]
    [InlineData(PlaybackState.Stopped, 2, -1, 0)]
    [InlineData(PlaybackState.Stopped, 2, 5, 0)]
    [InlineData(PlaybackState.Error, 2, 1, 1)]
    [InlineData(PlaybackState.Error, 1, 0, 0)]
    [InlineData(PlaybackState.Error, 2, -1, 0)]
    [InlineData(PlaybackState.Error, 2, 5, 0)]
    public void Decide_UnloadedWithPlaylist_OpensExpectedItem(
        PlaybackState state, int playlistCount, int currentIndex, int expectedTarget)
    {
        var action = PlayRequestPolicy.Decide(state, playlistCount, currentIndex, out var targetIndex);

        Assert.Equal(PlayRequestAction.OpenPlaylistItem, action);
        Assert.Equal(expectedTarget, targetIndex);
    }

    [Theory]
    [InlineData(PlaybackState.Idle, 0, -1)]
    [InlineData(PlaybackState.Idle, 0, 0)]
    [InlineData(PlaybackState.Idle, -1, 0)]
    [InlineData(PlaybackState.Stopped, 0, -1)]
    [InlineData(PlaybackState.Error, 0, -1)]
    public void Decide_UnloadedEmptyPlaylist_ReturnsNoOpUnloaded(
        PlaybackState state, int playlistCount, int currentIndex)
    {
        var action = PlayRequestPolicy.Decide(state, playlistCount, currentIndex, out var targetIndex);

        Assert.Equal(PlayRequestAction.NoOpUnloaded, action);
        Assert.Equal(-1, targetIndex);
    }

    [Theory]
    [InlineData(PlaybackState.Paused, 2, 1)]
    [InlineData(PlaybackState.Paused, 0, -1)]
    [InlineData(PlaybackState.Opening, 2, 1)]
    [InlineData(PlaybackState.Ended, 2, 1)]
    [InlineData(PlaybackState.Playing, 2, 1)]
    public void Decide_LoadedOrTransitioningStates_ResumesLoaded(
        PlaybackState state, int playlistCount, int currentIndex)
    {
        var action = PlayRequestPolicy.Decide(state, playlistCount, currentIndex, out var targetIndex);

        Assert.Equal(PlayRequestAction.ResumeLoaded, action);
        Assert.Equal(-1, targetIndex);
    }

    // D3 (P1-2-F1): Space/MediaPlayPause OSD is shown only when a play/open action actually runs.
    [Theory]
    [InlineData(PlaybackState.Idle, 0, -1, false)]
    [InlineData(PlaybackState.Stopped, 0, -1, false)]
    [InlineData(PlaybackState.Error, 0, -1, false)]
    [InlineData(PlaybackState.Idle, 1, 0, true)]
    [InlineData(PlaybackState.Stopped, 2, -1, true)]
    [InlineData(PlaybackState.Paused, 0, -1, true)]
    [InlineData(PlaybackState.Ended, 1, 0, true)]
    public void Decide_D3PlayActionProducesOsdOnlyWhenNotNoOp(
        PlaybackState state, int playlistCount, int currentIndex, bool expectedActionTaken)
    {
        var action = PlayRequestPolicy.Decide(state, playlistCount, currentIndex, out _);
        var actionTaken = action != PlayRequestAction.NoOpUnloaded;

        Assert.Equal(expectedActionTaken, actionTaken);
    }
}
