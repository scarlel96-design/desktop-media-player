using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DesktopMediaPlayer.Platform;

/// <summary>
/// A4: crash-safe same-directory atomic file writer (temp -&gt; Flush(true) -&gt; Replace/Move)
/// and corrupt JSON quarantine helper (&lt;file&gt;.corrupt-&lt;UTC&gt;).
/// </summary>
public static class AtomicFileWriter
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static void WriteAllText(string targetPath, string content, Encoding? encoding = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPath);
        ArgumentNullException.ThrowIfNull(content);

        var fullTarget = Path.GetFullPath(targetPath);
        var dir = Path.GetDirectoryName(fullTarget);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempDir = string.IsNullOrEmpty(dir) ? "." : dir;
        var fileName = Path.GetFileName(fullTarget);
        var tempPath = Path.Combine(tempDir, $".{fileName}.{Guid.NewGuid():N}.tmp");
        var bytes = (encoding ?? Utf8NoBom).GetBytes(content);

        try
        {
            using (var fs = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.None))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(flushToDisk: true);
            }

            if (File.Exists(fullTarget))
            {
                try
                {
                    File.Replace(tempPath, fullTarget, destinationBackupFileName: null, ignoreMetadataErrors: true);
                }
                catch (FileNotFoundException) when (!File.Exists(fullTarget))
                {
                    // P0-F4: target disappeared between File.Exists and File.Replace — move into place.
                    File.Move(tempPath, fullTarget, overwrite: true);
                }
            }
            else
            {
                try
                {
                    File.Move(tempPath, fullTarget);
                }
                catch (IOException) when (File.Exists(fullTarget))
                {
                    try
                    {
                        File.Replace(tempPath, fullTarget, destinationBackupFileName: null, ignoreMetadataErrors: true);
                    }
                    catch (FileNotFoundException) when (!File.Exists(fullTarget))
                    {
                        // P0-F4: same race on the concurrent-create fallback path.
                        File.Move(tempPath, fullTarget, overwrite: true);
                    }
                }
            }
        }
        catch
        {
            TryDeleteQuietly(tempPath);
            throw;
        }
    }

    public static string? QuarantineCorrupt(string targetPath, DateTimeOffset? utcNow = null)
    {
        if (string.IsNullOrWhiteSpace(targetPath) || !File.Exists(targetPath))
        {
            return null;
        }

        var stamp = (utcNow ?? DateTimeOffset.UtcNow).ToString("yyyyMMddTHHmmssfffZ", CultureInfo.InvariantCulture);
        var baseDest = $"{targetPath}.corrupt-{stamp}";

        for (var attempt = 0; attempt < 100; attempt++)
        {
            var dest = attempt == 0 ? baseDest : $"{baseDest}-{attempt}";
            if (File.Exists(dest))
            {
                continue;
            }

            try
            {
                File.Move(targetPath, dest);
                return dest;
            }
            catch (IOException) when (File.Exists(dest))
            {
                continue;
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    public static bool TryReadJson<T>(
        string targetPath,
        JsonSerializerOptions? options,
        out T? value,
        out string? quarantinedPath,
        out Exception? error)
    {
        value = default;
        quarantinedPath = null;
        error = null;

        if (string.IsNullOrWhiteSpace(targetPath) || !File.Exists(targetPath))
        {
            return false;
        }

        try
        {
            var json = File.ReadAllText(targetPath);
            var deserialized = JsonSerializer.Deserialize<T>(json, options);
            if (deserialized is null)
            {
                quarantinedPath = QuarantineCorrupt(targetPath);
                error = new JsonException("Deserialized JSON payload was null.");
                return false;
            }

            value = deserialized;
            return true;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            quarantinedPath = QuarantineCorrupt(targetPath);
            error = ex;
            return false;
        }
        catch (Exception ex)
        {
            error = ex;
            return false;
        }
    }

    private static void TryDeleteQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort temp cleanup.
        }
    }
}
