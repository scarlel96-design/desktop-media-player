using System.Text;
using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class AudioPrefsStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _prefsPath;

    public AudioPrefsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"dmp-audio-prefs-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _prefsPath = Path.Combine(_tempDir, AudioPrefsStore.FileName);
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
            // best-effort temp cleanup
        }
    }

    [Fact]
    public void Load_WhenMissing_ReturnsDefaultWithoutWriting()
    {
        var prefs = AudioPrefsStore.Load(_prefsPath);
        Assert.Equal(AudioPreset.Off, prefs.SoundPreset);
        Assert.False(File.Exists(_prefsPath));
    }

    [Fact]
    public void LoadOrCreate_WhenMissing_CreatesDefaultFile()
    {
        var prefs = AudioPrefsStore.LoadOrCreate(_prefsPath);
        Assert.Equal(AudioPreset.Off, prefs.SoundPreset);
        Assert.True(File.Exists(_prefsPath));
        Assert.Equal("""{"schemaVersion":1,"soundPreset":"Off"}""", File.ReadAllText(_prefsPath, Encoding.UTF8));
    }

    [Fact]
    public void LoadOrCreate_ValidSeed_PreservesOriginalBytesUntouched()
    {
        const string seed = "{ \"schemaVersion\": 1, \"soundPreset\": \"Night\", \"preferredAudioDevice\": \"auto\" }\n";
        var seedBytes = Encoding.UTF8.GetBytes(seed);
        File.WriteAllBytes(_prefsPath, seedBytes);

        var prefs = AudioPrefsStore.LoadOrCreate(_prefsPath);
        Assert.Equal(AudioPreset.Night, prefs.SoundPreset);
        Assert.Equal(seedBytes, File.ReadAllBytes(_prefsPath));
    }

    [Fact]
    public void LoadOrCreate_CorruptJson_QuarantinesAndRecreatesDefault()
    {
        File.WriteAllText(_prefsPath, "{corrupt json", Encoding.UTF8);

        var prefs = AudioPrefsStore.LoadOrCreate(_prefsPath);
        Assert.Equal(AudioPreset.Off, prefs.SoundPreset);
        Assert.True(File.Exists(_prefsPath));
        Assert.Equal("""{"schemaVersion":1,"soundPreset":"Off"}""", File.ReadAllText(_prefsPath, Encoding.UTF8));

        var corruptFiles = Directory.GetFiles(_tempDir, "audio-prefs.json.corrupt-*");
        Assert.Single(corruptFiles);
    }

    [Fact]
    public void LoadOrCreate_UnrecognizedPreset_FallsBackToOffWithoutQuarantineOrRewrite()
    {
        const string seed = """{"schemaVersion":1,"soundPreset":"Cinema"}""";
        var seedBytes = Encoding.UTF8.GetBytes(seed);
        File.WriteAllBytes(_prefsPath, seedBytes);

        var prefs = AudioPrefsStore.LoadOrCreate(_prefsPath);
        Assert.Equal(AudioPreset.Off, prefs.SoundPreset);
        Assert.Equal(seedBytes, File.ReadAllBytes(_prefsPath));
        Assert.Empty(Directory.GetFiles(_tempDir, "*.corrupt-*"));
    }

    [Theory]
    [InlineData("off", AudioPreset.Off)]
    [InlineData("NIGHT", AudioPreset.Night)]
    [InlineData("Voice", AudioPreset.Voice)]
    [InlineData("loudness", AudioPreset.Loudness)]
    public void TryParsePreset_IsCaseInsensitive(string input, AudioPreset expected)
    {
        Assert.True(AudioPrefsStore.TryParsePreset(input, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [Fact]
    public void Persist_RoundTripsAndLeavesNoTmpFiles()
    {
        AudioPrefsStore.Persist(new AudioPrefs(AudioPreset.Loudness), _prefsPath);
        var loaded = AudioPrefsStore.Load(_prefsPath);
        Assert.Equal(AudioPreset.Loudness, loaded.SoundPreset);
        Assert.Empty(Directory.GetFiles(_tempDir, "*.tmp"));
    }

    [Fact]
    public void LoadOrCreate_FutureSchemaVersion_ReadsPresetWithoutRewriting()
    {
        const string seed = """{"schemaVersion":99,"soundPreset":"Voice"}""";
        var seedBytes = Encoding.UTF8.GetBytes(seed);
        File.WriteAllBytes(_prefsPath, seedBytes);

        var prefs = AudioPrefsStore.LoadOrCreate(_prefsPath);
        Assert.Equal(AudioPreset.Voice, prefs.SoundPreset);
        Assert.Equal(seedBytes, File.ReadAllBytes(_prefsPath));
    }
}
