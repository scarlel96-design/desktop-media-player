namespace DesktopMediaPlayer.Shell;

/// <summary>Enqueues a notice without blocking playback and skips it during teardown.</summary>
internal static class DecoderNoticeDispatch
{
    internal static void Post(Action<Action> beginInvoke, Func<bool> isUnavailable, Action display)
    {
        if (isUnavailable()) return;
        try
        {
            beginInvoke(() =>
            {
                if (!isUnavailable()) display();
            });
        }
        catch (InvalidOperationException) when (isUnavailable())
        {
            // Closing or dispatcher shutdown raced the enqueue.
        }
    }
}
