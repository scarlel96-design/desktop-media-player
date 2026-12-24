using System.IO;
using System.Text.Json;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Shell;

/// <summary>S19 Soft: persist/restore AppThemeMode under LocalAppData (Shell-only).</summary>
internal static class ThemePrefsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private sealed record PrefsDto(string Theme);

    private static string FilePath
    {
        get
        {
            var dir = AppDataPaths.Current.Settings;
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "theme-prefs.json");
        }
    }

    public static bool TryLoad(out AppThemeMode theme)
    {
        theme = AppThemeMode.Dark;
        try
        {
            var path = FilePath;
            if (!AtomicFileWriter.TryReadJson<PrefsDto>(path, JsonOptions, out var dto, out var quarantinedPath, out var error))
            {
                if (error is not null)
                {
                    var suffix = quarantinedPath is not null
                        ? $" (quarantined: {Path.GetFileName(quarantinedPath)})"
                        : string.Empty;
                    (System.Windows.Application.Current as App)?.Logger?.Log(
                        "warn",
                        "prefs_load_failed",
                        $"ThemePrefsStore: {error.GetType().Name}: {error.Message}{suffix}");
                }

                return false;
            }

            if (dto is null || string.IsNullOrWhiteSpace(dto.Theme))
            {
                return false;
            }

            if (!Enum.TryParse<AppThemeMode>(dto.Theme, ignoreCase: true, out theme))
            {
                theme = AppThemeMode.Dark;
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_load_failed", $"ThemePrefsStore: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public static void Persist(AppThemeMode theme)
    {
        try
        {
            var dto = new PrefsDto(theme.ToString());
            AtomicFileWriter.WriteAllText(FilePath, JsonSerializer.Serialize(dto, JsonOptions));
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_persist_failed", $"ThemePrefsStore: {ex.GetType().Name}: {ex.Message}");
            // Ignore IO failures.
        }
    }
}
