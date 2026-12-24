using System.IO;
using System.Text.Json;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Shell;

/// <summary>S20 Soft: persist/restore playlist paths (+ CurrentIndex Soft) under LocalAppData (Shell-only).</summary>
internal static class PlaylistPrefsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private sealed record PrefsDto(string[] Paths, int CurrentIndex);

    private static string FilePath
    {
        get
        {
            var dir = AppDataPaths.Current.Settings;
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "playlist-prefs.json");
        }
    }

    public static bool TryLoad(out IReadOnlyList<string> paths, out int currentIndex)
    {
        paths = Array.Empty<string>();
        currentIndex = -1;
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
                        $"PlaylistPrefsStore: {error.GetType().Name}: {error.Message}{suffix}");
                }

                return false;
            }

            if (dto is null)
            {
                return false;
            }

            paths = dto.Paths ?? Array.Empty<string>();
            currentIndex = dto.CurrentIndex;
            return true;
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_load_failed", $"PlaylistPrefsStore: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public static void Persist(IReadOnlyList<string> paths, int currentIndex)
    {
        try
        {
            var list = paths?.ToArray() ?? Array.Empty<string>();
            var idx = list.Length == 0
                ? -1
                : Math.Clamp(currentIndex, -1, list.Length - 1);
            var dto = new PrefsDto(list, idx);
            AtomicFileWriter.WriteAllText(FilePath, JsonSerializer.Serialize(dto, JsonOptions));
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_persist_failed", $"PlaylistPrefsStore: {ex.GetType().Name}: {ex.Message}");
            // Ignore IO failures.
        }
    }
}
