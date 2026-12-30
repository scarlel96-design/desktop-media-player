using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class AudioDeviceListParserTests
{
    [Fact]
    public void TryParse_ValidListWithAutoAndTwoDevices_ParsesAll()
    {
        const string json = """
            [
              {"name":"auto","description":"Autoselect device"},
              {"name":"wasapi/{1111}","description":"스피커 (Realtek(R) Audio)","extra":123},
              {"name":"wasapi/{2222}","description":"Headphones (USB DAC)"}
            ]
            """;

        Assert.True(AudioDeviceListParser.TryParse(json, out var devices));
        Assert.Equal(3, devices.Count);
        Assert.True(devices[0].IsAuto);
        Assert.Equal("auto", devices[0].Name);
        Assert.False(devices[1].IsAuto);
        Assert.Equal("스피커 (Realtek(R) Audio)", devices[1].Description);
        Assert.False(devices[2].IsAuto);
        Assert.Equal("Headphones (USB DAC)", devices[2].Description);
    }

    [Fact]
    public void TryParse_AutoOnly_HasZeroPhysicalDevices()
    {
        const string json = """[{"name":"auto","description":"Autoselect device"}]""";
        Assert.True(AudioDeviceListParser.TryParse(json, out var devices));
        Assert.Single(devices);
        Assert.All(devices, d => Assert.True(d.IsAuto));
    }

    [Fact]
    public void TryParse_EmptyArray_SucceedsWithEmptyList()
    {
        Assert.True(AudioDeviceListParser.TryParse("[]", out var devices));
        Assert.Empty(devices);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{not-json")]
    [InlineData("{\"name\":\"auto\"}")]
    [InlineData("[1, 2, 3]")]
    [InlineData("[\"auto\"]")]
    public void TryParse_InvalidOrNonObjectJson_ReturnsFalse(string? json)
    {
        Assert.False(AudioDeviceListParser.TryParse(json, out var devices));
        Assert.Empty(devices);
    }

    [Fact]
    public void TryParse_MissingDescription_FallsBackToName()
    {
        const string json = """[{"name":"wasapi/{3333}"}]""";
        Assert.True(AudioDeviceListParser.TryParse(json, out var devices));
        Assert.Single(devices);
        Assert.Equal("wasapi/{3333}", devices[0].Description);
    }
}
