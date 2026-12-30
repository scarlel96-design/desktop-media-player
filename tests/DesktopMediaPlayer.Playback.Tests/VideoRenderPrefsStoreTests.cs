using Xunit;
using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Platform;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class VideoRenderPrefsStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _prefsPath;

    public VideoRenderPrefsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "dmp-render-prefs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _prefsPath = Path.Combine(_tempDir, VideoRenderPrefsStore.FileName);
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
            // ignore cleanup errors in temp dir
        }
    }

    [Fact]
    public void LoadOrCreate_WhenAbsent_CreatesDefaultRenderPrefsFile()
    {
        Assert.False(File.Exists(_prefsPath));

        var prefs = VideoRenderPrefsStore.LoadOrCreate(_prefsPath);

        Assert.Equal(ToneMappingMode.Auto, prefs.ToneMapping);
        Assert.True(File.Exists(_prefsPath));
        var json = File.ReadAllText(_prefsPath);
        Assert.Equal("{\"schemaVersion\":1,\"toneMapping\":\"Auto\"}", json);
    }

    [Fact]
    public void LoadOrCreate_WhenCorrupt_QuarantinesAndRecreatesDefault()
    {
        File.WriteAllText(_prefsPath, "{not valid json!!!");
        var logs = new List<(string Level, string Code, string Detail)>();

        var prefs = VideoRenderPrefsStore.LoadOrCreate(_prefsPath, (l, c, d) => logs.Add((l, c, d)));

        Assert.Equal(ToneMappingMode.Auto, prefs.ToneMapping);
        Assert.True(File.Exists(_prefsPath));
        Assert.Equal("{\"schemaVersion\":1,\"toneMapping\":\"Auto\"}", File.ReadAllText(_prefsPath));

        var corruptFiles = Directory.GetFiles(_tempDir, "render-prefs.json.corrupt-*");
        Assert.Single(corruptFiles);
        Assert.Contains(logs, e => e.Level == "warn" && e.Code == "prefs_load_failed" && e.Detail.Contains("VideoRenderPrefsStore"));
        Assert.All(logs, e => Assert.DoesNotContain(_tempDir, e.Detail));
    }

    [Theory]
    [InlineData("Auto", ToneMappingMode.Auto)]
    [InlineData("Bt2390", ToneMappingMode.Bt2390)]
    [InlineData("Spline", ToneMappingMode.Spline)]
    [InlineData("Reinhard", ToneMappingMode.Reinhard)]
    [InlineData("Clip", ToneMappingMode.Clip)]
    [InlineData("bt2390", ToneMappingMode.Bt2390)]
    public void LoadOrCreate_ValidSeedWithCustomFormatting_PreservesExactBytes(string value, ToneMappingMode expected)
    {
        var seed = "{\n  \"schemaVersion\": 1,\n  \"toneMapping\": \"" + value + "\"\n}\n";
        File.WriteAllText(_prefsPath, seed);
        var bytesBefore = File.ReadAllBytes(_prefsPath);

        var prefs = VideoRenderPrefsStore.LoadOrCreate(_prefsPath);

        Assert.Equal(expected, prefs.ToneMapping);
        Assert.Equal(bytesBefore, File.ReadAllBytes(_prefsPath));
        Assert.Empty(Directory.GetFiles(_tempDir, "*.corrupt-*"));
    }

    [Fact]
    public void LoadOrCreate_UnknownValueAndFutureSchemaVersion_DefaultsToAutoWithoutRewriting()
    {
        var seed = "{\"schemaVersion\":99,\"toneMapping\":\"FutureCurve\",\"extra\":true}";
        File.WriteAllText(_prefsPath, seed);
        var bytesBefore = File.ReadAllBytes(_prefsPath);

        var prefs = VideoRenderPrefsStore.LoadOrCreate(_prefsPath);

        Assert.Equal(ToneMappingMode.Auto, prefs.ToneMapping);
        Assert.Equal(bytesBefore, File.ReadAllBytes(_prefsPath));
        Assert.Empty(Directory.GetFiles(_tempDir, "*.corrupt-*"));
    }

    [Theory]
    [InlineData(ToneMappingMode.Auto)]
    [InlineData(ToneMappingMode.Bt2390)]
    [InlineData(ToneMappingMode.Spline)]
    [InlineData(ToneMappingMode.Reinhard)]
    [InlineData(ToneMappingMode.Clip)]
    public void Persist_RoundTripsAtomicallyWithNoLeftoverTempFiles(ToneMappingMode mode)
    {
        VideoRenderPrefsStore.Persist(new VideoRenderPrefs(mode), _prefsPath);

        var loaded = VideoRenderPrefsStore.Load(_prefsPath);
        Assert.Equal(mode, loaded.ToneMapping);
        Assert.Empty(Directory.GetFiles(_tempDir, "*.tmp*"));
    }
}
