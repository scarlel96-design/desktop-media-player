using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesktopMediaPlayer.Platform;

/// <summary>Phase C-1 G1: UI backdrop and motion preferences persisted in ui-prefs.json.</summary>
public readonly record struct UiPrefs(BackdropPreference Backdrop, MotionPreference Motion)
{
    public static UiPrefs Default => new(BackdropPreference.Auto, MotionPreference.System);
}

/// <summary>
/// Phase C-1 G1: atomic persistence for ui-prefs.json under AppDataPaths.Current.Settings (--data-dir isolated).
/// Corrupt JSON is quarantined to .corrupt-&lt;UTC&gt;; valid JSON with unknown values falls back safely without quarantine.
/// </summary>
public static class UiPrefsStore
{
    public const string FileName = "ui-prefs.json";

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = false
    };

    private sealed record PrefsDto(
        [property: JsonPropertyName("backdrop")] string? Backdrop,
        [property: JsonPropertyName("motion")] string? Motion);

    public static string DefaultFilePath => Path.Combine(AppDataPaths.Current.Settings, FileName);

    public static UiPrefs Load(string? path = null, Action<string, string, string>? log = null)
    {
        TryLoad(out var prefs, path, log);
        return prefs;
    }

    /// <summary>
    /// FAIL-1/FAIL-2: startup load that also materializes the default ui-prefs.json (Auto/System) when the file is
    /// absent, or after a corrupt file was quarantined to .corrupt-&lt;UTC&gt;. An existing valid file (including valid
    /// JSON with unrecognized values) is never rewritten. Write failures are swallowed by Persist.
    /// Read-only Load/TryLoad keep their no-write behavior.
    /// </summary>
    public static UiPrefs LoadOrCreate(string? path = null, Action<string, string, string>? log = null)
    {
        var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
        bool existedBefore;
        try
        {
            existedBefore = File.Exists(targetPath);
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_load_failed", $"UiPrefsStore: {ex.GetType().Name}: {ex.Message}");
            existedBefore = true;
        }

        var ok = TryLoad(out var prefs, targetPath, log);
        if (ok)
        {
            return prefs;
        }

        // Create defaults only when no file remains at the path (absent, or corrupt and successfully quarantined).
        // A corrupt file that could not be quarantined, or an unreadable file, is left untouched.
        try
        {
            if (!existedBefore || !File.Exists(targetPath))
            {
                Persist(UiPrefs.Default, targetPath, log);
            }
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_persist_failed", $"UiPrefsStore: {ex.GetType().Name}: {ex.Message}");
        }

        return prefs;
    }

    public static bool TryLoad(out UiPrefs prefs, string? path = null, Action<string, string, string>? log = null)
    {
        prefs = UiPrefs.Default;
        try
        {
            var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
            if (!AtomicFileWriter.TryReadJson<PrefsDto>(targetPath, ReadOptions, out var dto, out var quarantinedPath, out var error))
            {
                if (error is not null)
                {
                    var suffix = quarantinedPath is not null
                        ? $" (quarantined: {Path.GetFileName(quarantinedPath)})"
                        : string.Empty;
                    log?.Invoke(
                        "warn",
                        "prefs_load_failed",
                        $"UiPrefsStore: {error.GetType().Name}: {error.Message}{suffix}");
                }

                return false;
            }

            if (dto is null)
            {
                return false;
            }

            var backdrop = WindowBackdropPolicy.TryParsePreference(dto.Backdrop, out var parsedBackdrop)
                ? parsedBackdrop
                : BackdropPreference.Auto;

            var motion = MotionPolicy.TryParsePreference(dto.Motion, out var parsedMotion)
                ? parsedMotion
                : MotionPreference.System;

            prefs = new UiPrefs(backdrop, motion);
            return true;
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_load_failed", $"UiPrefsStore: {ex.GetType().Name}: {ex.Message}");
            prefs = UiPrefs.Default;
            return false;
        }
    }

    public static void Persist(UiPrefs prefs, string? path = null, Action<string, string, string>? log = null)
    {
        try
        {
            var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
            var dto = new PrefsDto(prefs.Backdrop.ToString(), prefs.Motion.ToString());
            AtomicFileWriter.WriteAllText(targetPath, JsonSerializer.Serialize(dto, WriteOptions));
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_persist_failed", $"UiPrefsStore: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
