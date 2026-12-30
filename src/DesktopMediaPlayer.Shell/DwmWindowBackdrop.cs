using System.Runtime.InteropServices;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Shell;

/// <summary>
/// Phase C-1 G2: Win32 DWM attribute wrapper using [LibraryImport("dwmapi.dll")].
/// Applies DWMWA_USE_IMMERSIVE_DARK_MODE (20) and DWMWA_SYSTEMBACKDROP_TYPE (38) with safe fallback.
/// </summary>
internal static partial class DwmWindowBackdrop
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaSystemBackdropType = 38;
    private const int IntSize = 4;

    // PC1-F1: load dwmapi.dll only from System32 (block app-directory DLL sideloading).
    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(
        nint hwnd,
        int dwAttribute,
        ref int pvAttribute,
        int cbAttribute);

    /// <summary>
    /// Applies DWM dark title bar (when supported) and system backdrop type (when supported).
    /// Returns true if the requested backdrop attribute succeeded (or no backdrop was requested).
    /// </summary>
    public static bool TryApply(
        nint hwnd,
        bool useDarkTitleBar,
        bool supportsDarkTitleBar,
        EffectiveBackdrop backdrop,
        bool supportsSystemBackdrop,
        out int lastHresult)
    {
        lastHresult = 0;
        if (hwnd == nint.Zero)
        {
            return false;
        }

        try
        {
            if (supportsDarkTitleBar)
            {
                var darkValue = useDarkTitleBar ? 1 : 0;
                var darkHr = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref darkValue, IntSize);
                if (darkHr < 0)
                {
                    lastHresult = darkHr;
                }
            }

            if (!supportsSystemBackdrop)
            {
                return backdrop == EffectiveBackdrop.None;
            }

            var backdropValue = WindowBackdropPolicy.ToDwmBackdropValue(backdrop);
            var backdropHr = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdropValue, IntSize);
            if (backdropHr < 0)
            {
                lastHresult = backdropHr;
                return false;
            }

            return true;
        }
        catch (DllNotFoundException)
        {
            lastHresult = unchecked((int)0x8007007E); // ERROR_MOD_NOT_FOUND
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            lastHresult = unchecked((int)0x8007007F); // ERROR_PROC_NOT_FOUND
            return false;
        }
    }
}
