using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class AudioFailureLogClassifierTests
{
    [Theory]
    [InlineData("af", "Disabling filter lavfi.00 because it has failed.")]
    [InlineData("lavfi", "parsing the filter graph failed")]
    [InlineData("af/lavfi", "Creating filter 'lavfi' failed.")]
    public void Classify_RuntimeFilterFailure(string prefix, string text)
    {
        Assert.Equal(AudioFailureLogKind.RuntimeFilterFailure, AudioFailureLogClassifier.Classify(prefix, text));
    }

    [Fact]
    public void Classify_LoadFilterFailure()
    {
        Assert.Equal(
            AudioFailureLogKind.LoadFilterFailure,
            AudioFailureLogClassifier.Classify("cplayer", "Audio filter initialized failed!"));
    }

    [Theory]
    [InlineData("ao/wasapi", "Could not open/initialize audio device -> no sound.")]
    [InlineData("ao", "Failed to initialize audio driver 'wasapi'")]
    public void Classify_OutputFailure(string prefix, string text)
    {
        Assert.Equal(AudioFailureLogKind.OutputFailure, AudioFailureLogClassifier.Classify(prefix, text));
    }

    [Theory]
    [InlineData("cplayer", "Disabling filter because it has failed.")]
    [InlineData("vo/gpu", "normal render log")]
    [InlineData("af", "")]
    [InlineData(null, null)]
    public void Classify_UnrelatedMessages_ReturnNone(string? prefix, string? text)
    {
        Assert.Equal(AudioFailureLogKind.None, AudioFailureLogClassifier.Classify(prefix, text));
    }
}
