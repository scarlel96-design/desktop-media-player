using System.IO;
using System.Text.Json;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Shell;

/// <summary>S18 Soft: persist/restore volume (+ mute) under LocalAppData (Shell-only).</summary>
internal static class VolumePrefsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private sealed record PrefsDto(int Volume, bool Mute);

    private static string FilePath
    {
        get
        {
            var dir = AppDataPaths.Current.Settings;
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "volume-prefs.json");
        }
    }

    public static bool TryLoad(out int volume, out bool mute)
    {
        volume = 80;
        mute = false;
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
                        $"VolumePrefsStore: {error.GetType().Name}: {error.Message}{suffix}");
                }

                return false;
            }

            if (dto is null)
            {
                return false;
            }

            volume = Math.Clamp(dto.Volume, 0, 100);
            mute = dto.Mute;
            return true;
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_load_failed", $"VolumePrefsStore: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public static void Persist(int volume, bool mute)
    {
        try
        {
            var dto = new PrefsDto(Math.Clamp(volume, 0, 100), mute);
            AtomicFileWriter.WriteAllText(FilePath, JsonSerializer.Serialize(dto, JsonOptions));
        }
        catch (Exception ex)
        {
            (System.Windows.Application.Current as App)?.Logger?.Log("warn", "prefs_persist_failed", $"VolumePrefsStore: {ex.GetType().Name}: {ex.Message}");
            // Ignore IO failures.
        }
    }
}
