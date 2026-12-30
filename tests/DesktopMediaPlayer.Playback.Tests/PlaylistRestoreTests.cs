using DesktopMediaPlayer.Playback;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class PlaylistRestoreTests
{
    [Fact]
    public void MapIndex_NormalRestore_ReturnsSameIndex()
    {
        var paths = new[] { @"C:\media\a.mp4", @"C:\media\b.mp4", @"C:\media\c.mp4" };

        var restored = PlaylistRestoreMap.MapIndex(paths, 1, static _ => true);

        Assert.Equal(1, restored);
    }

    [Fact]
    public void MapIndex_MissingItemsBeforeTarget_ShiftsIndexDown()
    {
        var paths = new[] { @"C:\media\missing1.mp4", @"C:\media\a.mp4", @"C:\media\missing2.mp4", @"C:\media\target.mp4" };
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            @"C:\media\a.mp4",
            @"C:\media\target.mp4"
        };

        var restored = PlaylistRestoreMap.MapIndex(paths, 3, existing.Contains);

        Assert.Equal(1, restored);
    }

    [Fact]
    public void MapIndex_BlankPathsBeforeTarget_ShiftsIndexDown()
    {
        var paths = new[] { "", "   ", @"C:\media\target.mp4" };

        var restored = PlaylistRestoreMap.MapIndex(paths, 2, static _ => true);

        Assert.Equal(0, restored);
    }

    [Fact]
    public void MapIndex_TargetDeletedOrNotKept_ReturnsMinusOne()
    {
        var paths = new[] { @"C:\media\a.mp4", @"C:\media\deleted.mp4", @"C:\media\c.mp4" };
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            @"C:\media\a.mp4",
            @"C:\media\c.mp4"
        };

        var restored = PlaylistRestoreMap.MapIndex(paths, 1, existing.Contains);

        Assert.Equal(-1, restored);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    [InlineData(2)]
    [InlineData(99)]
    public void MapIndex_OutOfRange_ReturnsMinusOne(int savedIndex)
    {
        var paths = new[] { @"C:\media\a.mp4", @"C:\media\b.mp4" };

        var restored = PlaylistRestoreMap.MapIndex(paths, savedIndex, static _ => true);

        Assert.Equal(-1, restored);
    }

    [Fact]
    public void MapIndex_NullOrEmptyList_ReturnsMinusOne()
    {
        Assert.Equal(-1, PlaylistRestoreMap.MapIndex(null, 0, static _ => true));
        Assert.Equal(-1, PlaylistRestoreMap.MapIndex(Array.Empty<string>(), 0, static _ => true));
        Assert.Equal(-1, PlaylistRestoreMap.MapIndex(Array.Empty<string>(), -1, static _ => true));
    }

    [Fact]
    public void RestoreCurrent_ValidIndex_SetsSelectionWithoutCallingOpen()
    {
        var fake = new FakePlaybackEngine();
        using var facade = new PlaybackFacade(fake);
        var playlist = new MinimalPlaylistService(facade);
        playlist.Add(@"C:\media\a.mp4");
        playlist.Add(@"C:\media\b.mp4");
        playlist.Add(@"C:\media\c.mp4");

        playlist.RestoreCurrent(1);

        Assert.Equal(1, playlist.CurrentIndex);
        Assert.Empty(fake.Calls);
        Assert.Null(fake.LastOpenedPath);
    }

    [Fact]
    public void RestoreCurrent_UpdatesCanPlayPreviousAndCanPlayNext()
    {
        var fake = new FakePlaybackEngine();
        using var facade = new PlaybackFacade(fake);
        var playlist = new MinimalPlaylistService(facade);
        playlist.Add(@"C:\media\a.mp4");
        playlist.Add(@"C:\media\b.mp4");
        playlist.Add(@"C:\media\c.mp4");

        playlist.RestoreCurrent(0);
        Assert.False(playlist.CanPlayPrevious);
        Assert.True(playlist.CanPlayNext);

        playlist.RestoreCurrent(1);
        Assert.True(playlist.CanPlayPrevious);
        Assert.True(playlist.CanPlayNext);

        playlist.RestoreCurrent(2);
        Assert.True(playlist.CanPlayPrevious);
        Assert.False(playlist.CanPlayNext);

        playlist.RestoreCurrent(99);
        Assert.Equal(-1, playlist.CurrentIndex);
        Assert.False(playlist.CanPlayPrevious);
        Assert.False(playlist.CanPlayNext);
        Assert.Empty(fake.Calls);
    }

    [Fact]
    public void RestoreCurrent_OutOfRangeOrEmpty_ResetsToMinusOne()
    {
        var fake = new FakePlaybackEngine();
        using var facade = new PlaybackFacade(fake);
        var playlist = new MinimalPlaylistService(facade);

        playlist.RestoreCurrent(0);
        Assert.Equal(-1, playlist.CurrentIndex);

        playlist.Add(@"C:\media\a.mp4");
        playlist.RestoreCurrent(0);
        Assert.Equal(0, playlist.CurrentIndex);

        playlist.RestoreCurrent(-1);
        Assert.Equal(-1, playlist.CurrentIndex);

        playlist.RestoreCurrent(1);
        Assert.Equal(-1, playlist.CurrentIndex);
        Assert.Empty(fake.Calls);
    }
}
