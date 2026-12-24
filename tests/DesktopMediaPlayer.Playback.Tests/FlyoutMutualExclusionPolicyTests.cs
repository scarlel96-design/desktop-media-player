using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class FlyoutMutualExclusionPolicyTests
{
    [Fact]
    public void OpenMediaInfo_ClosesTrackFlyout()
    {
        var initial = new FlyoutVisibilityState(TrackOpen: true, MediaInfoOpen: false, PlaylistOpen: false);

        var next = FlyoutMutualExclusionPolicy.Open(initial, FlyoutSlot.MediaInfo);

        Assert.False(next.TrackOpen);
        Assert.True(next.MediaInfoOpen);
        Assert.False(next.PlaylistOpen);
        Assert.True(next.AnyOpen);
    }

    [Fact]
    public void OpenTrack_ClosesMediaInfoAndPlaylist()
    {
        var initial = new FlyoutVisibilityState(TrackOpen: false, MediaInfoOpen: true, PlaylistOpen: true);

        var next = FlyoutMutualExclusionPolicy.Open(initial, FlyoutSlot.Track);

        Assert.True(next.TrackOpen);
        Assert.False(next.MediaInfoOpen);
        Assert.False(next.PlaylistOpen);
        Assert.True(next.AnyOpen);
    }

    [Fact]
    public void OpenPlaylist_ClosesTrackFlyout()
    {
        var initial = new FlyoutVisibilityState(TrackOpen: true, MediaInfoOpen: false, PlaylistOpen: false);

        var next = FlyoutMutualExclusionPolicy.Open(initial, FlyoutSlot.Playlist);

        Assert.False(next.TrackOpen);
        Assert.False(next.MediaInfoOpen);
        Assert.True(next.PlaylistOpen);
    }

    [Fact]
    public void Close_OnlyClosesTargetSlot()
    {
        var initial = new FlyoutVisibilityState(TrackOpen: false, MediaInfoOpen: true, PlaylistOpen: true);

        var afterCloseInfo = FlyoutMutualExclusionPolicy.Close(initial, FlyoutSlot.MediaInfo);
        Assert.False(afterCloseInfo.MediaInfoOpen);
        Assert.True(afterCloseInfo.PlaylistOpen);
        Assert.True(afterCloseInfo.AnyOpen);

        var afterClosePlaylist = FlyoutMutualExclusionPolicy.Close(afterCloseInfo, FlyoutSlot.Playlist);
        Assert.False(afterClosePlaylist.AnyOpen);
    }

    [Fact]
    public void DismissAll_ClosesEverySlot()
    {
        var next = FlyoutMutualExclusionPolicy.DismissAll();

        Assert.False(next.TrackOpen);
        Assert.False(next.MediaInfoOpen);
        Assert.False(next.PlaylistOpen);
        Assert.False(next.AnyOpen);
    }
}
