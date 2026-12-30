namespace DesktopMediaPlayer.Platform;

/// <summary>Phase C-1 G3: user preference for time-based Opacity UI motion.</summary>
public enum MotionPreference
{
    System,
    Full,
    Reduced
}

/// <summary>
/// Phase C-1 G3: pure, OS-neutral policy resolving time-based Opacity animation durations.
/// Honors OS Reduce Motion (ClientAreaAnimation == false) by resolving durations to 0ms.
/// </summary>
public static class MotionPolicy
{
    public const int FastMs = 120;          // Lumen.Motion.Fast (flyout close, seek thumb, spinner)
    public const int BaseMs = 150;          // Lumen.Motion.Base (control bar show, flyout open)
    public const int SlowMs = 180;          // Lumen.Motion.Slow (control bar hide)
    public const int OsdFadeOutMs = 300;    // Preserves VD-01b 300ms OSD fade duration

    public const int ChromeShowMs = BaseMs;
    public const int ChromeHideMs = SlowMs;
    public const int FlyoutOpenMs = BaseMs;
    public const int FlyoutCloseMs = FastMs;
    public const int SeekThumbMs = FastMs;

    public static bool IsAnimationEnabled(MotionPreference preference, bool osClientAreaAnimation) =>
        preference switch
        {
            MotionPreference.Full => true,
            MotionPreference.Reduced => false,
            _ => osClientAreaAnimation
        };

    public static int ResolveDurationMs(int nominalMs, MotionPreference preference, bool osClientAreaAnimation) =>
        IsAnimationEnabled(preference, osClientAreaAnimation) ? Math.Max(0, nominalMs) : 0;

    /// <summary>
    /// Parses a motion preference string from ui-prefs.json.
    /// Accepts "System", "Full", "Reduced". Rejects numeric strings.
    /// </summary>
    public static bool TryParsePreference(string? raw, out MotionPreference preference)
    {
        preference = MotionPreference.System;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var trimmed = raw.Trim();
        if (int.TryParse(trimmed, out _))
        {
            return false;
        }

        if (!Enum.TryParse<MotionPreference>(trimmed, ignoreCase: true, out var parsed)
            || !Enum.IsDefined(parsed))
        {
            return false;
        }

        preference = parsed;
        return true;
    }
}
