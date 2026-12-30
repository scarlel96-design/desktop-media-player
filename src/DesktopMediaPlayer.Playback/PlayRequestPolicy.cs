using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Playback;

public enum PlayRequestAction
{
    ResumeLoaded,
    OpenPlaylistItem,
    NoOpUnloaded,
}

/// <summary>
/// C1: Pure policy for user Play requests. When no media is loaded (Idle/Stopped/Error),
/// opens the selected playlist item (or index 0 if none is selected) instead of sending Play to an idle engine.
/// </summary>
public static class PlayRequestPolicy
{
    /// <summary>targetIndex: index to open when OpenPlaylistItem, otherwise -1.</summary>
    public static PlayRequestAction Decide(
        PlaybackState state,
        int playlistCount,
        int currentIndex,
        out int targetIndex)
    {
        if (state is PlaybackState.Idle or PlaybackState.Stopped or PlaybackState.Error)
        {
            if (playlistCount <= 0)
            {
                targetIndex = -1;
                return PlayRequestAction.NoOpUnloaded;
            }

            targetIndex = currentIndex >= 0 && currentIndex < playlistCount ? currentIndex : 0;
            return PlayRequestAction.OpenPlaylistItem;
        }

        targetIndex = -1;
        return PlayRequestAction.ResumeLoaded;
    }
}
