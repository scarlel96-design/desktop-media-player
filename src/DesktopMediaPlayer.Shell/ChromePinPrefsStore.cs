using System.IO;
using System.Text.Json;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Shell;

/// <summary>S36 Soft: persist/restore chrome pin Soft under LocalAppData (Shell-only).</summary>
internal static class ChromePinPrefsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private sealed record PrefsDto(bool Pinned);

    private static string FilePath
    {
        get
        {
            var dir = AppDataPaths.Current.Settings;
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "chrome-pin-prefs.json");
        }
    }

    public static bool TryLoad(out bool pinned)
    {
        pinned = false;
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
                        $"ChromePinPrefsStore: {error.GetType().Name}: {error.Message}{suffix}");
                }

                return false;
            }

            if (dto is null)
            {
                return false;
            }

            pinned = dto.Pinned;
            return true;
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_load_failed", $"ChromePinPrefsStore: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public static void Persist(bool pinned)
    {
        try
        {
            var dto = new PrefsDto(pinned);
            AtomicFileWriter.WriteAllText(FilePath, JsonSerializer.Serialize(dto, JsonOptions));
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_persist_failed", $"ChromePinPrefsStore: {ex.GetType().Name}: {ex.Message}");
            // Ignore IO failures.
        }
    }
}
