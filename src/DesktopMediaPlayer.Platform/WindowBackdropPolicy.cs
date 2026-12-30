namespace DesktopMediaPlayer.Platform;

/// <summary>Phase C-1 G2: user preference for Windows DWM system backdrop.</summary>
public enum BackdropPreference
{
    Auto,
    Mica,
    MicaAlt,
    None
}

/// <summary>Phase C-1 G2: resolved effective DWM system backdrop.</summary>
public enum EffectiveBackdrop
{
    None,
    Mica,
    MicaAlt
}

/// <summary>
/// Phase C-1 G2: pure, OS-neutral policy deciding DWM system backdrop and dark title bar support.
/// </summary>
public static class WindowBackdropPolicy
{
    /// <summary>Windows 11 22H2 (Build 22621) introduces DWMWA_SYSTEMBACKDROP_TYPE (38).</summary>
    public const int Win1122H2Build = 22621;

    /// <summary>Windows 10 2004 (Build 19041) stabilizes DWMWA_USE_IMMERSIVE_DARK_MODE (20).</summary>
    public const int Win10DarkTitleBarBuild = 19041;

    public static EffectiveBackdrop Resolve(
        BackdropPreference preference,
        int osMajor,
        int osBuild,
        bool isHighContrast,
        bool isFullscreen)
    {
        if (isHighContrast || isFullscreen || preference == BackdropPreference.None)
        {
            return EffectiveBackdrop.None;
        }

        if (osMajor < 10 || osBuild < Win1122H2Build)
        {
            return EffectiveBackdrop.None;
        }

        return preference switch
        {
            BackdropPreference.MicaAlt => EffectiveBackdrop.MicaAlt,
            BackdropPreference.Mica or BackdropPreference.Auto => EffectiveBackdrop.Mica,
            _ => EffectiveBackdrop.None
        };
    }

    public static bool SupportsImmersiveDarkMode(int osMajor, int osBuild) =>
        osMajor >= 10 && osBuild >= Win10DarkTitleBarBuild;

    public static bool SupportsSystemBackdrop(int osMajor, int osBuild) =>
        osMajor >= 10 && osBuild >= Win1122H2Build;

    /// <summary>DWM_SYSTEMBACKDROP_TYPE: DWMSBT_NONE=1, DWMSBT_MAINWINDOW=2 (Mica), DWMSBT_TABBEDWINDOW=4 (MicaAlt).</summary>
    public static int ToDwmBackdropValue(EffectiveBackdrop backdrop) => backdrop switch
    {
        EffectiveBackdrop.Mica => 2,
        EffectiveBackdrop.MicaAlt => 4,
        _ => 1
    };

    /// <summary>
    /// Parses a backdrop preference string from ui-prefs.json.
    /// Accepts "Auto", "Mica", "MicaAlt", "None", and "Off" (alias for None). Rejects numeric strings.
    /// </summary>
    public static bool TryParsePreference(string? raw, out BackdropPreference preference)
    {
        preference = BackdropPreference.Auto;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var trimmed = raw.Trim();
        if (string.Equals(trimmed, "Off", StringComparison.OrdinalIgnoreCase))
        {
            preference = BackdropPreference.None;
            return true;
        }

        if (int.TryParse(trimmed, out _))
        {
            return false;
        }

        if (!Enum.TryParse<BackdropPreference>(trimmed, ignoreCase: true, out var parsed)
            || !Enum.IsDefined(parsed))
        {
            return false;
        }

        preference = parsed;
        return true;
    }
}
