namespace DesktopMediaPlayer.Contracts;

/// <summary>Additive-only Phase C-2 extension (G8). Existing IPlaybackEngine is frozen.</summary>
public interface IVideoRenderControl
{
    /// <summary>Applies a mode. Returns the effective mode after renderer compatibility and verification/fallback.</summary>
    ToneMappingMode SetToneMapping(ToneMappingMode mode);

    /// <summary>Returns the current render state snapshot for UI rendering.</summary>
    VideoRenderState GetVideoRenderState();
}
