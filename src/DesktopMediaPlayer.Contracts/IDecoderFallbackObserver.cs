namespace DesktopMediaPlayer.Contracts;

/// <summary>Optional UI notification for an observed switch to software video decoding.</summary>
public interface IDecoderFallbackObserver
{
    void OnDecoderFallback();
}
