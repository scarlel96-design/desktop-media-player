using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class UiPrefsStoreTests : IDisposable
{
    private readonly string _tempDir;

    public UiPrefsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "dmp-uiprefs-tests-" + Guid.NewGuid().ToString("N"));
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
    public void Load_MissingFile_ReturnsDefaultsWithoutLoggingOrQuarantine()
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);
        var logs = new List<(string Level, string Event, string Detail)>();

        var prefs = UiPrefsStore.Load(path, (l, e, d) => logs.Add((l, e, d)));

        Assert.Equal(UiPrefs.Default, prefs);
        Assert.Equal(BackdropPreference.Auto, prefs.Backdrop);
        Assert.Equal(MotionPreference.System, prefs.Motion);
        Assert.Empty(logs);
        Assert.Empty(Directory.GetFiles(_tempDir));
    }

    [Theory]
    [InlineData(BackdropPreference.Auto, MotionPreference.System)]
    [InlineData(BackdropPreference.Mica, MotionPreference.Full)]
    [InlineData(BackdropPreference.MicaAlt, MotionPreference.Reduced)]
    [InlineData(BackdropPreference.None, MotionPreference.System)]
    public void Persist_And_Load_RoundTripsAtomically(BackdropPreference backdrop, MotionPreference motion)
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);
        var expected = new UiPrefs(backdrop, motion);

        UiPrefsStore.Persist(expected, path);

        Assert.True(File.Exists(path));
        Assert.Single(Directory.GetFiles(_tempDir)); // No leftover .tmp files.
        Assert.True(UiPrefsStore.TryLoad(out var loaded, path));
        Assert.Equal(expected, loaded);
    }

    [Fact]
    public void Load_OffAliasInJson_MapsToBackdropNone()
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);
        File.WriteAllText(path, "{\"backdrop\":\"Off\",\"motion\":\"Reduced\"}");

        Assert.True(UiPrefsStore.TryLoad(out var loaded, path));
        Assert.Equal(BackdropPreference.None, loaded.Backdrop);
        Assert.Equal(MotionPreference.Reduced, loaded.Motion);
    }

    [Fact]
    public void Load_CorruptJson_QuarantinesFileAndLogsWarning()
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);
        File.WriteAllText(path, "{corrupt-ui-prefs");
        var logs = new List<(string Level, string Event, string Detail)>();

        var ok = UiPrefsStore.TryLoad(out var loaded, path, (l, e, d) => logs.Add((l, e, d)));

        Assert.False(ok);
        Assert.Equal(UiPrefs.Default, loaded);
        Assert.False(File.Exists(path));
        var quarantined = Directory.GetFiles(_tempDir, "ui-prefs.json.corrupt-*");
        Assert.Single(quarantined);
        Assert.Equal("{corrupt-ui-prefs", File.ReadAllText(quarantined[0]));
        Assert.Contains(logs, entry => entry.Level == "warn" && entry.Event == "prefs_load_failed");

        // Next Persist recovers cleanly while preserving quarantined file.
        UiPrefsStore.Persist(new UiPrefs(BackdropPreference.None, MotionPreference.Reduced), path);
        Assert.True(UiPrefsStore.TryLoad(out var recovered, path));
        Assert.Equal(BackdropPreference.None, recovered.Backdrop);
        Assert.Equal(MotionPreference.Reduced, recovered.Motion);
        Assert.True(File.Exists(quarantined[0]));
    }

    [Fact]
    public void LoadOrCreate_MissingFile_CreatesDefaultFileReadableAsAuto()
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);

        var prefs = UiPrefsStore.LoadOrCreate(path);

        Assert.Equal(UiPrefs.Default, prefs);
        Assert.True(File.Exists(path));
        Assert.Single(Directory.GetFiles(_tempDir));
        Assert.True(UiPrefsStore.TryLoad(out var reread, path));
        Assert.Equal(BackdropPreference.Auto, reread.Backdrop);
        Assert.Equal(MotionPreference.System, reread.Motion);
    }

    [Fact]
    public void LoadOrCreate_CorruptFile_QuarantinesAndResavesDefaultFile()
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);
        File.WriteAllText(path, "{corrupt-ui-prefs");

        var prefs = UiPrefsStore.LoadOrCreate(path);

        Assert.Equal(UiPrefs.Default, prefs);
        var quarantined = Directory.GetFiles(_tempDir, "ui-prefs.json.corrupt-*");
        Assert.Single(quarantined);
        Assert.Equal("{corrupt-ui-prefs", File.ReadAllText(quarantined[0]));
        Assert.True(File.Exists(path));
        Assert.True(UiPrefsStore.TryLoad(out var reread, path));
        Assert.Equal(UiPrefs.Default, reread);
        Assert.Empty(Directory.GetFiles(_tempDir, ".*.tmp"));
    }

    [Theory]
    [InlineData("{\"backdrop\":\"None\",\"motion\":\"System\"}")]
    [InlineData("{\"backdrop\":\"Off\",\"motion\":\"Reduced\"}")]
    [InlineData("{\n  \"backdrop\" : \"MicaAlt\",\n  \"motion\" : \"Full\"\n}\n")]
    [InlineData("{ \"backdrop\": \"AcrylicBlur\", \"motion\": \"Reduced\" }")]
    public void LoadOrCreate_ValidExistingFile_KeepsOriginalBytes(string seed)
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);
        var bytes = System.Text.Encoding.UTF8.GetBytes(seed);
        File.WriteAllBytes(path, bytes);

        UiPrefsStore.LoadOrCreate(path);

        Assert.Equal(bytes, File.ReadAllBytes(path));
        Assert.Single(Directory.GetFiles(_tempDir));
        Assert.Empty(Directory.GetFiles(_tempDir, "*.corrupt-*"));
    }

    [Fact]
    public void LoadOrCreate_UnwritableTarget_DoesNotThrow()
    {
        // Parent path is an existing file, so the directory cannot be created and the write fails.
        var blocker = Path.Combine(_tempDir, "blocker");
        File.WriteAllText(blocker, "x");
        var path = Path.Combine(blocker, UiPrefsStore.FileName);

        var prefs = UiPrefsStore.LoadOrCreate(path);

        Assert.Equal(UiPrefs.Default, prefs);
        Assert.Equal("x", File.ReadAllText(blocker));
    }

    [Fact]
    public void Load_ValidJsonWithUnknownValues_FallsBackPerFieldWithoutQuarantine()
    {
        var path = Path.Combine(_tempDir, UiPrefsStore.FileName);
        File.WriteAllText(path, "{\"backdrop\":\"AcrylicBlur\",\"motion\":\"Reduced\"}");

        Assert.True(UiPrefsStore.TryLoad(out var loaded, path));
        Assert.Equal(BackdropPreference.Auto, loaded.Backdrop);
        Assert.Equal(MotionPreference.Reduced, loaded.Motion);
        Assert.True(File.Exists(path));
        Assert.Empty(Directory.GetFiles(_tempDir, "*.corrupt-*"));
    }

    [Fact]
    public void DefaultFilePath_RespectsDataDirIsolation()
    {
        var original = AppDataPaths.Current;
        var isolatedRoot = Path.Combine(_tempDir, "isolated-data-dir");
        Directory.CreateDirectory(isolatedRoot);
        try
        {
            AppDataPaths.Current = new AppDataPaths(isolatedRoot);
            var expectedPath = Path.Combine(isolatedRoot, UiPrefsStore.FileName);
            Assert.Equal(expectedPath, UiPrefsStore.DefaultFilePath);

            UiPrefsStore.Persist(new UiPrefs(BackdropPreference.None, MotionPreference.Full));
            Assert.True(File.Exists(expectedPath));
            Assert.Equal(new UiPrefs(BackdropPreference.None, MotionPreference.Full), UiPrefsStore.Load());
        }
        finally
        {
            AppDataPaths.Current = original;
        }
    }
}
