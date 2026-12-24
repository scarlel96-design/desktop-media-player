using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Platform;

/// <summary>Presentation model for the MediaInfoFlyout RenderSection (SAA-15 §6.3).</summary>
public sealed record RenderSectionView(
    string RendererText,
    string ContentText,
    string DisplayText,
    string ProcessingText,
    bool OptionsEnabled,
    string? ReasonText);

/// <summary>Pure presentation policy mapping VideoRenderState to Korean UI labels and control state.</summary>
public static class RenderSectionPresenter
{
    public const string ReasonNoMedia = "미디어를 열면 렌더링 상태가 표시됩니다";
    public const string ReasonChecking = "렌더링 상태를 확인하고 있습니다";
    public const string ReasonSdr = "SDR 콘텐츠에서는 톤매핑을 사용하지 않습니다";
    public const string ReasonGpuSplineFallback = "현재 렌더러(gpu)는 스플라인을 지원하지 않아 BT.2390으로 적용합니다";
    public const string ReasonRendererUnsupported = "현재 렌더러에서는 톤매핑 설정을 사용할 수 없습니다";
    public const string ReasonApplyFailed = "톤매핑 설정을 적용하지 못해 자동으로 되돌렸습니다";

    public static string FormatModeLabel(ToneMappingMode mode) => mode switch
    {
        ToneMappingMode.Auto => "자동",
        ToneMappingMode.Bt2390 => "BT.2390",
        ToneMappingMode.Spline => "스플라인",
        ToneMappingMode.Reinhard => "라인하르트",
        ToneMappingMode.Clip => "클리핑",
        _ => "자동",
    };

    public static string FormatOsd(ToneMappingMode mode) => $"HDR 톤매핑: {FormatModeLabel(mode)}";

    public static string FormatRenderer(RendererKind renderer) => renderer switch
    {
        RendererKind.GpuNext => "렌더러: gpu-next",
        RendererKind.Gpu => "렌더러: gpu (호환)",
        RendererKind.Other => "렌더러: 지원되지 않음",
        _ => "렌더러: 확인 중",
    };

    public static string FormatDisplay(OutputTransferKind output) => output switch
    {
        OutputTransferKind.Sdr => "출력: SDR 출력",
        OutputTransferKind.Hdr => "출력: HDR 출력",
        _ => "출력: 확인 중",
    };

    public static RenderSectionView Present(VideoRenderState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var rendererText = FormatRenderer(state.Renderer);
        var displayText = FormatDisplay(state.Output);
        var isIdleNoMedia = !state.HasVideo && state.PlaybackState is PlaybackState.Idle or PlaybackState.Stopped;

        string contentText;
        if (isIdleNoMedia)
        {
            contentText = "콘텐츠: —";
        }
        else if (state.PlaybackState == PlaybackState.Opening || state.Content == HdrTransferKind.Unknown)
        {
            contentText = "콘텐츠: 확인 중";
        }
        else
        {
            contentText = state.Content switch
            {
                HdrTransferKind.Sdr => "콘텐츠: SDR",
                HdrTransferKind.Pq => "콘텐츠: HDR10",
                HdrTransferKind.Hlg => "콘텐츠: HLG",
                _ => "콘텐츠: 확인 중",
            };
        }

        if (state.Renderer == RendererKind.Other)
        {
            return new RenderSectionView(
                RendererText: rendererText,
                ContentText: contentText,
                DisplayText: displayText,
                ProcessingText: "톤매핑: 지원되지 않음",
                OptionsEnabled: false,
                ReasonText: ReasonRendererUnsupported);
        }

        if (state.ApplyFailed)
        {
            return new RenderSectionView(
                RendererText: rendererText,
                ContentText: contentText,
                DisplayText: displayText,
                ProcessingText: "톤매핑: 자동",
                OptionsEnabled: true,
                ReasonText: ReasonApplyFailed);
        }

        var gpuSplineFallback = state.FallbackReason == ToneMappingFallbackReason.RendererUnsupportedCurve
            || (state.Renderer == RendererKind.Gpu && state.RequestedMode == ToneMappingMode.Spline);

        if (isIdleNoMedia)
        {
            return new RenderSectionView(
                RendererText: rendererText,
                ContentText: contentText,
                DisplayText: displayText,
                ProcessingText: "톤매핑: —",
                OptionsEnabled: true,
                ReasonText: gpuSplineFallback ? ReasonGpuSplineFallback : ReasonNoMedia);
        }

        if (state.PlaybackState == PlaybackState.Opening || state.Content == HdrTransferKind.Unknown)
        {
            return new RenderSectionView(
                RendererText: rendererText,
                ContentText: contentText,
                DisplayText: displayText,
                ProcessingText: "톤매핑: 확인 중",
                OptionsEnabled: true,
                ReasonText: gpuSplineFallback ? ReasonGpuSplineFallback : ReasonChecking);
        }

        if (state.Content == HdrTransferKind.Sdr)
        {
            return new RenderSectionView(
                RendererText: rendererText,
                ContentText: contentText,
                DisplayText: displayText,
                ProcessingText: "톤매핑: 해당 없음",
                OptionsEnabled: true,
                ReasonText: gpuSplineFallback ? ReasonGpuSplineFallback : ReasonSdr);
        }

        var effectiveMode = gpuSplineFallback ? ToneMappingMode.Bt2390 : state.EffectiveMode;
        var effectiveLabel = FormatModeLabel(effectiveMode);
        var processingText = state.Output == OutputTransferKind.Hdr
            ? $"HDR 출력 (톤매핑: {effectiveLabel})"
            : $"톤매핑: {effectiveLabel}";

        return new RenderSectionView(
            RendererText: rendererText,
            ContentText: contentText,
            DisplayText: displayText,
            ProcessingText: processingText,
            OptionsEnabled: true,
            ReasonText: gpuSplineFallback ? ReasonGpuSplineFallback : null);
    }
}
