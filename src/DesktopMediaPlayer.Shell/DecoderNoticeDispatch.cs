namespace DesktopMediaPlayer.Shell;

/// <summary>Enqueues a notice without blocking playback and skips it during teardown.</summary>
internal static class DecoderNoticeDispatch
{
    internal static void Post(Action<Action> beginInvoke, Func<bool> isUnavailable, Action display, Action? rejected = null)
    {
        if (isUnavailable())
        {
            rejected?.Invoke();
            return;
        }
        try
        {
            beginInvoke(() =>
            {
                if (!isUnavailable()) display();
                else rejected?.Invoke();
            });
        }
        catch (InvalidOperationException) when (isUnavailable())
        {
            // Closing or dispatcher shutdown raced the enqueue.
            rejected?.Invoke();
        }
    }
}
