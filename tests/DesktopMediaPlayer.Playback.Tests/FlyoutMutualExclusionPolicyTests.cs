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
    public void ShouldAbsorbEscape_LogicalOpen_IsAbsorbed()
    {
        var open = new FlyoutVisibilityState(TrackOpen: true, MediaInfoOpen: false, PlaylistOpen: false);

        Assert.True(FlyoutMutualExclusionPolicy.ShouldAbsorbEscape(open, trackFlyoutVisible: true, mediaInfoFlyoutVisible: false, playlistPanelVisible: false));
    }

    [Theory]
    [InlineData(true, false, false)]  // TrackFlyout close fade still running
    [InlineData(false, true, false)]  // MediaInfoFlyout close fade still running
    [InlineData(false, false, true)]  // PlaylistPanel close fade still running
    public void ShouldAbsorbEscape_DuringCloseAnimation_IsAbsorbed(bool trackVisible, bool infoVisible, bool playlistVisible)
    {
        // Logical state closed by the first Escape, but the element stays Visible until the 120ms fade completes.
        var closed = FlyoutMutualExclusionPolicy.DismissAll();

        Assert.True(FlyoutMutualExclusionPolicy.ShouldAbsorbEscape(closed, trackVisible, infoVisible, playlistVisible));
    }

    [Fact]
    public void ShouldAbsorbEscape_NothingOpenOrVisible_FallsThroughToFullscreenExit()
    {
        var closed = FlyoutMutualExclusionPolicy.DismissAll();

        Assert.False(FlyoutMutualExclusionPolicy.ShouldAbsorbEscape(closed, trackFlyoutVisible: false, mediaInfoFlyoutVisible: false, playlistPanelVisible: false));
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
