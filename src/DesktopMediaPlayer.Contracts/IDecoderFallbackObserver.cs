namespace DesktopMediaPlayer.Contracts;

/// <summary>Optional UI notification for an observed switch to software video decoding.</summary>
public interface IDecoderFallbackObserver
{
    /// <summary>
    /// Called on the captured UI <see cref="System.Threading.SynchronizationContext"/>.
    /// A new media generation invalidates the prior notification, including a queued display.
    /// </summary>
    /// <param name="isCurrent">Must be checked again immediately before displaying.</param>
    /// <param name="complete">Report true only after displaying; report false if canceled.</param>
    void OnDecoderFallback(Func<bool> isCurrent, Action<bool> complete);
}
