using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Engine.Mpv;

/// <summary>
/// Phase C-2 pure policy for tone-mapping curve resolution, renderer/content/output classification,
/// and read-back verification against mpv v0.40.0 semantics (SAA-15).
/// </summary>
public static class HdrToneMappingPolicy
{
    public const string CurveAuto = "auto";
    public const string CurveBt2390 = "bt.2390";
    public const string CurveSpline = "spline";
    public const string CurveReinhard = "reinhard";
    public const string CurveClip = "clip";

    public readonly record struct CurveResolution(
        bool ShouldApply,
        ToneMappingMode EffectiveMode,
        string TargetCurve,
        ToneMappingFallbackReason FallbackReason);

    public static ToneMappingMode NormalizeMode(ToneMappingMode mode) =>
        Enum.IsDefined(mode) ? mode : ToneMappingMode.Auto;

    public static string ToMpvValue(ToneMappingMode mode) => NormalizeMode(mode) switch
    {
        ToneMappingMode.Auto => CurveAuto,
        ToneMappingMode.Bt2390 => CurveBt2390,
        ToneMappingMode.Spline => CurveSpline,
        ToneMappingMode.Reinhard => CurveReinhard,
        ToneMappingMode.Clip => CurveClip,
        _ => CurveAuto,
    };

    public static CurveResolution ResolveCurve(ToneMappingMode requested, RendererKind renderer)
    {
        var normalized = NormalizeMode(requested);
        if (renderer == RendererKind.Other)
        {
            return new CurveResolution(
                ShouldApply: false,
                EffectiveMode: ToneMappingMode.Auto,
                TargetCurve: CurveAuto,
                FallbackReason: ToneMappingFallbackReason.RendererUnsupported);
        }

        if (renderer == RendererKind.Gpu && normalized == ToneMappingMode.Spline)
        {
            return new CurveResolution(
                ShouldApply: true,
                EffectiveMode: ToneMappingMode.Bt2390,
                TargetCurve: CurveBt2390,
                FallbackReason: ToneMappingFallbackReason.RendererUnsupportedCurve);
        }

        return new CurveResolution(
            ShouldApply: true,
            EffectiveMode: normalized,
            TargetCurve: ToMpvValue(normalized),
            FallbackReason: ToneMappingFallbackReason.None);
    }

    public static RendererKind ClassifyRenderer(string? currentVo)
    {
        if (string.IsNullOrWhiteSpace(currentVo))
        {
            return RendererKind.Unknown;
        }

        var trimmed = currentVo.Trim();
        if (string.Equals(trimmed, "gpu-next", StringComparison.OrdinalIgnoreCase))
        {
            return RendererKind.GpuNext;
        }

        if (string.Equals(trimmed, "gpu", StringComparison.OrdinalIgnoreCase))
        {
            return RendererKind.Gpu;
        }

        return RendererKind.Other;
    }

    public static HdrTransferKind ClassifyContent(string? gamma, bool hasVideo = true)
    {
        if (!hasVideo || string.IsNullOrWhiteSpace(gamma))
        {
            return HdrTransferKind.Unknown;
        }

        var trimmed = gamma.Trim();
        if (string.Equals(trimmed, "pq", StringComparison.OrdinalIgnoreCase))
        {
            return HdrTransferKind.Pq;
        }

        if (string.Equals(trimmed, "hlg", StringComparison.OrdinalIgnoreCase))
        {
            return HdrTransferKind.Hlg;
        }

        return HdrTransferKind.Sdr;
    }

    public static OutputTransferKind ClassifyOutput(string? targetGamma)
    {
        if (string.IsNullOrWhiteSpace(targetGamma))
        {
            return OutputTransferKind.Unknown;
        }

        var trimmed = targetGamma.Trim();
        if (string.Equals(trimmed, "pq", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, "hlg", StringComparison.OrdinalIgnoreCase))
        {
            return OutputTransferKind.Hdr;
        }

        return OutputTransferKind.Sdr;
    }

    public static bool IsBt2020(string? primaries) =>
        !string.IsNullOrWhiteSpace(primaries)
        && string.Equals(primaries.Trim(), "bt.2020", StringComparison.OrdinalIgnoreCase);

    public static bool IsHardwareDecoded(string? hwdecCurrent)
    {
        if (string.IsNullOrWhiteSpace(hwdecCurrent))
        {
            return false;
        }

        var trimmed = hwdecCurrent.Trim();
        return !string.Equals(trimmed, "no", StringComparison.OrdinalIgnoreCase)
               && !string.Equals(trimmed, "none", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// PC2-F2: true when a preemptive renderer downgrade (RendererUnsupportedCurve) newly starts for this
    /// request, so a skipped mpv call still notifies once; re-evaluating the same downgraded request does not repeat it.
    /// </summary>
    public static bool ShouldNotifyPreemptiveDowngrade(
        ToneMappingFallbackReason newReason,
        ToneMappingFallbackReason previousReason,
        ToneMappingMode previousRequested,
        ToneMappingMode newRequested) =>
        newReason == ToneMappingFallbackReason.RendererUnsupportedCurve
        && (previousReason != ToneMappingFallbackReason.RendererUnsupportedCurve
            || previousRequested != newRequested);

    /// <summary>PC2-F3: after a failed set, reset to "auto" only when the failed target was not already "auto".</summary>
    public static bool ShouldResetToAutoAfterFailure(string targetCurve) =>
        !string.Equals(targetCurve, CurveAuto, StringComparison.Ordinal);

    public static bool MatchesReadback(string? readback, string targetCurve) =>
        !string.IsNullOrWhiteSpace(readback)
        && string.Equals(readback.Trim(), targetCurve, StringComparison.OrdinalIgnoreCase);
}
