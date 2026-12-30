namespace DesktopMediaPlayer.Platform;

/// <summary>Phase C-1: flyout/panel slots managed for mutual exclusion.</summary>
public enum FlyoutSlot
{
    Track,
    MediaInfo,
    Playlist
}

/// <summary>Phase C-1: logical open/closed state of Shell flyouts and playlist panel.</summary>
public readonly record struct FlyoutVisibilityState(
    bool TrackOpen,
    bool MediaInfoOpen,
    bool PlaylistOpen)
{
    public bool AnyOpen => TrackOpen || MediaInfoOpen || PlaylistOpen;
}

/// <summary>
/// Phase C-1: pure mutual-exclusion rules for TrackFlyout, MediaInfoFlyout, and PlaylistPanel.
/// Opening TrackFlyout closes MediaInfoFlyout and PlaylistPanel.
/// Opening MediaInfoFlyout closes TrackFlyout.
/// Opening PlaylistPanel closes TrackFlyout.
/// </summary>
public static class FlyoutMutualExclusionPolicy
{
    public static FlyoutVisibilityState Open(FlyoutVisibilityState current, FlyoutSlot target) =>
        target switch
        {
            FlyoutSlot.Track => new FlyoutVisibilityState(
                TrackOpen: true,
                MediaInfoOpen: false,
                PlaylistOpen: false),
            FlyoutSlot.MediaInfo => new FlyoutVisibilityState(
                TrackOpen: false,
                MediaInfoOpen: true,
                PlaylistOpen: current.PlaylistOpen),
            FlyoutSlot.Playlist => new FlyoutVisibilityState(
                TrackOpen: false,
                MediaInfoOpen: current.MediaInfoOpen,
                PlaylistOpen: true),
            _ => current
        };

    public static FlyoutVisibilityState Close(FlyoutVisibilityState current, FlyoutSlot target) =>
        target switch
        {
            FlyoutSlot.Track => current with { TrackOpen = false },
            FlyoutSlot.MediaInfo => current with { MediaInfoOpen = false },
            FlyoutSlot.Playlist => current with { PlaylistOpen = false },
            _ => current
        };

    public static FlyoutVisibilityState DismissAll() =>
        new(TrackOpen: false, MediaInfoOpen: false, PlaylistOpen: false);

    /// <summary>
    /// PC1-F3: Escape is absorbed when any flyout/panel is logically open, or when TrackFlyout / MediaInfoFlyout /
    /// PlaylistPanel is still visible while its close animation is running (logical state already closed).
    /// Prevents a second Escape during the 120ms close fade from falling through to exit fullscreen.
    /// </summary>
    public static bool ShouldAbsorbEscape(
        FlyoutVisibilityState logicalState,
        bool trackFlyoutVisible,
        bool mediaInfoFlyoutVisible,
        bool playlistPanelVisible) =>
        logicalState.AnyOpen || trackFlyoutVisible || mediaInfoFlyoutVisible || playlistPanelVisible;
}
