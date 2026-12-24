using System.Text.Json;
using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class AtomicFileWriterAndStoreTests : IDisposable
{
    private readonly string _tempDir;

    private sealed record PlaylistPrefsDto(string[] Paths, int CurrentIndex);
    private sealed record WindowBoundsDto(double Left, double Top, double Width, double Height, string State);
    private sealed record ChromePinPrefsDto(bool Pinned);
    private sealed record LastOpenDirectoryPrefsDto(string? Directory);
    private sealed record PlaylistPanelPrefsDto(bool Open);
    private sealed record ThemePrefsDto(string Theme);
    private sealed record TopmostPrefsDto(bool Topmost);
    private sealed record VolumePrefsDto(int Volume, bool Mute);

    public AtomicFileWriterAndStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "dmp-a4-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Best-effort temp cleanup.
        }
    }

    [Fact]
    public void WriteAllText_CreatesNewFile_AndLeavesNoTempFiles()
    {
        var path = Path.Combine(_tempDir, "nested", "prefs.json");

        AtomicFileWriter.WriteAllText(path, "{\"ok\":true}");

        Assert.True(File.Exists(path));
        Assert.Equal("{\"ok\":true}", File.ReadAllText(path));
        var files = Directory.GetFiles(Path.GetDirectoryName(path) ?? _tempDir);
        Assert.Single(files);
    }

    [Fact]
    public void WriteAllText_OverwritesExistingFile_AndLeavesNoTempFiles()
    {
        var path = Path.Combine(_tempDir, "prefs.json");
        AtomicFileWriter.WriteAllText(path, "{\"v\":1}");
        AtomicFileWriter.WriteAllText(path, "{\"v\":2}");

        Assert.Equal("{\"v\":2}", File.ReadAllText(path));
        var files = Directory.GetFiles(_tempDir);
        Assert.Single(files);
        Assert.Equal(path, files[0]);
    }

    [Fact]
    public void QuarantineCorrupt_MovesFileWithUtcStamp_AndHandlesCollision()
    {
        var fixedUtc = new DateTimeOffset(2026, 12, 24, 6, 5, 1, 123, TimeSpan.Zero);
        var path = Path.Combine(_tempDir, "resume.json");

        File.WriteAllText(path, "{corrupt-1");
        var first = AtomicFileWriter.QuarantineCorrupt(path, fixedUtc);
        Assert.NotNull(first);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(first));
        Assert.EndsWith("resume.json.corrupt-20261224T060501123Z", first, StringComparison.Ordinal);
        Assert.Equal("{corrupt-1", File.ReadAllText(first));

        File.WriteAllText(path, "{corrupt-2");
        var second = AtomicFileWriter.QuarantineCorrupt(path, fixedUtc);
        Assert.NotNull(second);
        Assert.NotEqual(first, second);
        Assert.EndsWith("resume.json.corrupt-20261224T060501123Z-1", second, StringComparison.Ordinal);
        Assert.Equal("{corrupt-2", File.ReadAllText(second));
    }

    [Fact]
    public void FileResumeStore_CorruptJson_QuarantinesFileAndRecoversOnNextSave()
    {
        var resumePath = Path.Combine(_tempDir, "resume.json");
        File.WriteAllText(resumePath, "{not-valid-json");

        var store = new FileResumeStore(resumePath);

        Assert.False(File.Exists(resumePath));
        var quarantined = Directory.GetFiles(_tempDir, "resume.json.corrupt-*");
        Assert.Single(quarantined);
        Assert.Equal("{not-valid-json", File.ReadAllText(quarantined[0]));

        store.Save(@"C:\media\movie.mp4", 42.5, 120.0);

        Assert.True(File.Exists(resumePath));
        var reloaded = new FileResumeStore(resumePath);
        Assert.True(reloaded.TryLoad(@"C:\media\movie.mp4", out var pos));
        Assert.Equal(42.5, pos);
        // Quarantined corrupt file remains preserved.
        Assert.True(File.Exists(quarantined[0]));
    }

    [Fact]
    public void TryReadJson_PlaylistPrefsSchema_CorruptJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "playlist-prefs.json");
        File.WriteAllText(path, "{\"Paths\":[broken");

        var ok = AtomicFileWriter.TryReadJson<PlaylistPrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("playlist-prefs.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void TryReadJson_WindowBoundsSchema_CorruptOrNullJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "window-bounds.json");
        File.WriteAllText(path, "null");

        var ok = AtomicFileWriter.TryReadJson<WindowBoundsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("window-bounds.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void TryReadJson_ChromePinSchema_CorruptJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "chrome-pin-prefs.json");
        File.WriteAllText(path, "{\"Pinned\":tru");

        var ok = AtomicFileWriter.TryReadJson<ChromePinPrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("chrome-pin-prefs.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void TryReadJson_LastOpenDirectorySchema_CorruptJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "last-open-directory-prefs.json");
        File.WriteAllText(path, "{\"Directory\":");

        var ok = AtomicFileWriter.TryReadJson<LastOpenDirectoryPrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("last-open-directory-prefs.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void TryReadJson_PlaylistPanelSchema_NullJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "playlist-panel-prefs.json");
        File.WriteAllText(path, "null");

        var ok = AtomicFileWriter.TryReadJson<PlaylistPanelPrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("playlist-panel-prefs.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void TryReadJson_ThemeSchema_CorruptJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "theme-prefs.json");
        File.WriteAllText(path, "{\"Theme\":123");

        var ok = AtomicFileWriter.TryReadJson<ThemePrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("theme-prefs.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void TryReadJson_ThemeSchema_UnknownThemeValue_NotQuarantined()
    {
        var path = Path.Combine(_tempDir, "theme-prefs.json");
        File.WriteAllText(path, "{\"Theme\":\"UnknownMode\"}");

        var ok = AtomicFileWriter.TryReadJson<ThemePrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.True(ok);
        Assert.NotNull(dto);
        Assert.Equal("UnknownMode", dto.Theme);
        Assert.Null(quarantinedPath);
        Assert.Null(error);
        Assert.True(File.Exists(path));
        Assert.Empty(Directory.GetFiles(_tempDir, "theme-prefs.json.corrupt-*"));
    }

    [Fact]
    public void TryReadJson_TopmostSchema_CorruptJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "topmost-prefs.json");
        File.WriteAllText(path, "{bad-json");

        var ok = AtomicFileWriter.TryReadJson<TopmostPrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("topmost-prefs.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void TryReadJson_VolumeSchema_CorruptJson_QuarantinesFile()
    {
        var path = Path.Combine(_tempDir, "volume-prefs.json");
        File.WriteAllText(path, "{\"Volume\":\"not-an-int\",\"Mute\":false}");

        var ok = AtomicFileWriter.TryReadJson<VolumePrefsDto>(
            path,
            new JsonSerializerOptions { WriteIndented = false },
            out var dto,
            out var quarantinedPath,
            out var error);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.NotNull(error);
        Assert.NotNull(quarantinedPath);
        Assert.False(File.Exists(path));
        Assert.True(File.Exists(quarantinedPath));
        Assert.Contains("volume-prefs.json.corrupt-", Path.GetFileName(quarantinedPath), StringComparison.Ordinal);
    }

    [Fact]
    public void WriteAllText_PrefsSchema_RoundTrip_NoTempLeft()
    {
        var opts = new JsonSerializerOptions { WriteIndented = false };
        var path = Path.Combine(_tempDir, "volume-prefs.json");

        AtomicFileWriter.WriteAllText(path, JsonSerializer.Serialize(new VolumePrefsDto(65, true), opts));

        var ok = AtomicFileWriter.TryReadJson<VolumePrefsDto>(path, opts, out var dto, out var quarantinedPath, out var error);
        Assert.True(ok);
        Assert.NotNull(dto);
        Assert.Equal(65, dto.Volume);
        Assert.True(dto.Mute);
        Assert.Null(quarantinedPath);
        Assert.Null(error);
        var files = Directory.GetFiles(_tempDir);
        Assert.Single(files);
        Assert.Equal(path, files[0]);
    }
}
