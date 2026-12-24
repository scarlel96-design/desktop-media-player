using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Platform;

/// <summary>Phase C-3: audio sound preset preferences persisted in audio-prefs.json.</summary>
public readonly record struct AudioPrefs(AudioPreset SoundPreset)
{
    public static AudioPrefs Default => new(AudioPreset.Off);
}

/// <summary>
/// Phase C-3: atomic persistence for audio-prefs.json under AppDataPaths.Current.Settings (--data-dir isolated).
/// Corrupt JSON is quarantined to .corrupt-&lt;UTC&gt;; valid JSON with unknown values falls back safely without quarantine.
/// </summary>
public static class AudioPrefsStore
{
    public const string FileName = "audio-prefs.json";
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = false
    };

    private sealed record PrefsDto(
        [property: JsonPropertyName("schemaVersion")] int? SchemaVersion,
        [property: JsonPropertyName("soundPreset")] string? SoundPreset);

    public static string DefaultFilePath => Path.Combine(AppDataPaths.Current.Settings, FileName);

    public static AudioPrefs Load(string? path = null, Action<string, string, string>? log = null)
    {
        TryLoad(out var prefs, path, log);
        return prefs;
    }

    /// <summary>
    /// Startup load that materializes the default audio-prefs.json when the file is absent,
    /// or after a corrupt file was quarantined to .corrupt-&lt;UTC&gt;. An existing valid file
    /// (including valid JSON with unrecognized values or future schemaVersion) is never rewritten.
    /// </summary>
    public static AudioPrefs LoadOrCreate(string? path = null, Action<string, string, string>? log = null)
    {
        var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
        bool existedBefore;
        try
        {
            existedBefore = File.Exists(targetPath);
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_load_failed", $"AudioPrefsStore: {ex.GetType().Name}");
            existedBefore = true;
        }

        var ok = TryLoad(out var prefs, targetPath, log);
        if (ok)
        {
            return prefs;
        }

        try
        {
            if (!existedBefore || !File.Exists(targetPath))
            {
                Persist(AudioPrefs.Default, targetPath, log);
            }
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_persist_failed", $"AudioPrefsStore: {ex.GetType().Name}");
        }

        return prefs;
    }

    public static bool TryLoad(out AudioPrefs prefs, string? path = null, Action<string, string, string>? log = null)
    {
        prefs = AudioPrefs.Default;
        try
        {
            var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
            if (!AtomicFileWriter.TryReadJson<PrefsDto>(targetPath, ReadOptions, out var dto, out var quarantinedPath, out var error))
            {
                if (error is not null)
                {
                    var suffix = quarantinedPath is not null ? " quarantined=true" : string.Empty;
                    log?.Invoke(
                        "warn",
                        "prefs_load_failed",
                        $"AudioPrefsStore: {error.GetType().Name}{suffix}");
                }

                return false;
            }

            if (dto is null)
            {
                return false;
            }

            var preset = TryParsePreset(dto.SoundPreset, out var parsed)
                ? parsed
                : AudioPreset.Off;

            prefs = new AudioPrefs(preset);
            return true;
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_load_failed", $"AudioPrefsStore: {ex.GetType().Name}");
            return false;
        }
    }

    public static void Persist(AudioPrefs prefs, string? path = null, Action<string, string, string>? log = null)
    {
        try
        {
            var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
            var normalized = Enum.IsDefined(prefs.SoundPreset) ? prefs.SoundPreset : AudioPreset.Off;
            var dto = new PrefsDto(CurrentSchemaVersion, normalized.ToString());
            var json = JsonSerializer.Serialize(dto, WriteOptions);
            AtomicFileWriter.WriteAllText(targetPath, json);
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_persist_failed", $"AudioPrefsStore: {ex.GetType().Name}");
        }
    }

    public static bool TryParsePreset(string? text, out AudioPreset preset)
    {
        preset = AudioPreset.Off;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (string.Equals(trimmed, nameof(AudioPreset.Off), StringComparison.OrdinalIgnoreCase))
        {
            preset = AudioPreset.Off;
            return true;
        }

        if (string.Equals(trimmed, nameof(AudioPreset.Night), StringComparison.OrdinalIgnoreCase))
        {
            preset = AudioPreset.Night;
            return true;
        }

        if (string.Equals(trimmed, nameof(AudioPreset.Voice), StringComparison.OrdinalIgnoreCase))
        {
            preset = AudioPreset.Voice;
            return true;
        }

        if (string.Equals(trimmed, nameof(AudioPreset.Loudness), StringComparison.OrdinalIgnoreCase))
        {
            preset = AudioPreset.Loudness;
            return true;
        }

        return false;
    }
}
