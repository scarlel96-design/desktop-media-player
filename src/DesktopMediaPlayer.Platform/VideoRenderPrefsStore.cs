using System.Text.Json;
using System.Text.Json.Serialization;
using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Platform;

/// <summary>Phase C-2: HDR tone-mapping preference persisted in render-prefs.json.</summary>
public readonly record struct VideoRenderPrefs(ToneMappingMode ToneMapping)
{
    public static VideoRenderPrefs Default => new(ToneMappingMode.Auto);
}

/// <summary>
/// Phase C-2: atomic persistence for render-prefs.json under AppDataPaths.Current.Settings (--data-dir isolated).
/// Corrupt JSON is quarantined to .corrupt-&lt;UTC&gt;; valid JSON with unknown values falls back safely without quarantine.
/// </summary>
public static class VideoRenderPrefsStore
{
    public const string FileName = "render-prefs.json";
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
        [property: JsonPropertyName("toneMapping")] string? ToneMapping);

    public static string DefaultFilePath => Path.Combine(AppDataPaths.Current.Settings, FileName);

    public static VideoRenderPrefs Load(string? path = null, Action<string, string, string>? log = null)
    {
        TryLoad(out var prefs, path, log);
        return prefs;
    }

    /// <summary>
    /// Startup load that materializes the default render-prefs.json when the file is absent,
    /// or after a corrupt file was quarantined to .corrupt-&lt;UTC&gt;. An existing valid file
    /// (including valid JSON with unrecognized values or future schemaVersion) is never rewritten.
    /// </summary>
    public static VideoRenderPrefs LoadOrCreate(string? path = null, Action<string, string, string>? log = null)
    {
        var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
        bool existedBefore;
        try
        {
            existedBefore = File.Exists(targetPath);
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_load_failed", $"VideoRenderPrefsStore: {ex.GetType().Name}");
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
                Persist(VideoRenderPrefs.Default, targetPath, log);
            }
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_persist_failed", $"VideoRenderPrefsStore: {ex.GetType().Name}");
        }

        return prefs;
    }

    public static bool TryLoad(out VideoRenderPrefs prefs, string? path = null, Action<string, string, string>? log = null)
    {
        prefs = VideoRenderPrefs.Default;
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
                        $"VideoRenderPrefsStore: {error.GetType().Name}{suffix}");
                }

                return false;
            }

            if (dto is null)
            {
                return false;
            }

            var mode = TryParseMode(dto.ToneMapping, out var parsed)
                ? parsed
                : ToneMappingMode.Auto;

            prefs = new VideoRenderPrefs(mode);
            return true;
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_load_failed", $"VideoRenderPrefsStore: {ex.GetType().Name}");
            return false;
        }
    }

    public static void Persist(VideoRenderPrefs prefs, string? path = null, Action<string, string, string>? log = null)
    {
        try
        {
            var targetPath = string.IsNullOrWhiteSpace(path) ? DefaultFilePath : path;
            var normalized = Enum.IsDefined(prefs.ToneMapping) ? prefs.ToneMapping : ToneMappingMode.Auto;
            var dto = new PrefsDto(CurrentSchemaVersion, normalized.ToString());
            var json = JsonSerializer.Serialize(dto, WriteOptions);
            AtomicFileWriter.WriteAllText(targetPath, json);
        }
        catch (Exception ex)
        {
            log?.Invoke("warn", "prefs_persist_failed", $"VideoRenderPrefsStore: {ex.GetType().Name}");
        }
    }

    public static bool TryParseMode(string? text, out ToneMappingMode mode)
    {
        mode = ToneMappingMode.Auto;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (string.Equals(trimmed, nameof(ToneMappingMode.Auto), StringComparison.OrdinalIgnoreCase))
        {
            mode = ToneMappingMode.Auto;
            return true;
        }

        if (string.Equals(trimmed, nameof(ToneMappingMode.Bt2390), StringComparison.OrdinalIgnoreCase))
        {
            mode = ToneMappingMode.Bt2390;
            return true;
        }

        if (string.Equals(trimmed, nameof(ToneMappingMode.Spline), StringComparison.OrdinalIgnoreCase))
        {
            mode = ToneMappingMode.Spline;
            return true;
        }

        if (string.Equals(trimmed, nameof(ToneMappingMode.Reinhard), StringComparison.OrdinalIgnoreCase))
        {
            mode = ToneMappingMode.Reinhard;
            return true;
        }

        if (string.Equals(trimmed, nameof(ToneMappingMode.Clip), StringComparison.OrdinalIgnoreCase))
        {
            mode = ToneMappingMode.Clip;
            return true;
        }

        return false;
    }
}
