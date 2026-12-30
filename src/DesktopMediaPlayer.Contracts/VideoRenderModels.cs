namespace DesktopMediaPlayer.Contracts;

/// <summary>Active video output driver (mpv current-vo).</summary>
public enum RendererKind
{
    Unknown = 0,   // current-vo unavailable (no VO yet / idle)
    GpuNext = 1,   // "gpu-next"
    Gpu = 2,       // "gpu"
    Other = 3,     // any other driver name
}

/// <summary>Source content transfer classification (mpv video-params/gamma).</summary>
public enum HdrTransferKind
{
    Unknown = 0,   // video-params unavailable (no media / before first frame)
    Sdr = 1,       // bt.1886, srgb, gamma*, linear, auto, log curves, ...
    Pq = 2,        // "pq"  (HDR10 / HDR10+)
    Hlg = 3,       // "hlg"
}

/// <summary>Render target transfer classification (mpv video-target-params/gamma).</summary>
public enum OutputTransferKind
{
    Unknown = 0,
    Sdr = 1,
    Hdr = 2,       // target gamma pq or hlg
}

/// <summary>Reason why the effective tone-mapping curve differs from the user's requested mode.</summary>
public enum ToneMappingFallbackReason
{
    None = 0,
    RendererUnsupportedCurve, // requested Spline while current-vo=gpu -> bt.2390
    SetRejected,              // rc < 0 or read-back mismatch -> auto
    RendererUnsupported,      // current-vo is Other -> control disabled, no tone-mapping option applied
}

/// <summary>Snapshot for the rendering section. RequestedMode is the user's stored choice.</summary>
public sealed record VideoRenderState(
    ToneMappingMode RequestedMode,
    ToneMappingMode EffectiveMode,
    string EffectiveCurve,
    RendererKind Renderer,
    HdrTransferKind Content,
    OutputTransferKind Output,
    bool SourceIsBt2020,
    bool HardwareDecoded,
    ToneMappingFallbackReason FallbackReason,
    bool ApplyFailed,
    bool HasVideo,
    PlaybackState PlaybackState);

/// <summary>Engine-level render state change notification.</summary>
public sealed record VideoRenderChange(VideoRenderState State, bool RendererChanged, bool ContentChanged);
