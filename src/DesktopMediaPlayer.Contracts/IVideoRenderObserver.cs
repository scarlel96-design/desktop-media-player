namespace DesktopMediaPlayer.Contracts;

/// <summary>Additive-only Phase C-2 notifications. Callbacks arrive on the engine thread; UI must marshal to Dispatcher.</summary>
public interface IVideoRenderObserver
{
    void OnVideoRenderChanged(VideoRenderChange change);

    void OnToneMappingFallback(ToneMappingMode requested, ToneMappingMode effective, ToneMappingFallbackReason reason);
}
