using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class WindowBackdropPolicyTests
{
    [Theory]
    [InlineData(BackdropPreference.Auto, EffectiveBackdrop.Mica, 2)]
    [InlineData(BackdropPreference.Mica, EffectiveBackdrop.Mica, 2)]
    [InlineData(BackdropPreference.MicaAlt, EffectiveBackdrop.MicaAlt, 4)]
    [InlineData(BackdropPreference.None, EffectiveBackdrop.None, 1)]
    public void Resolve_Win11_22H2_AndAbove_MapsPreference(
        BackdropPreference preference,
        EffectiveBackdrop expected,
        int expectedDwmValue)
    {
        var effective = WindowBackdropPolicy.Resolve(
            preference,
            osMajor: 10,
            osBuild: WindowBackdropPolicy.Win1122H2Build,
            isHighContrast: false,
            isFullscreen: false);

        Assert.Equal(expected, effective);
        Assert.Equal(expectedDwmValue, WindowBackdropPolicy.ToDwmBackdropValue(effective));
    }

    [Theory]
    [InlineData(10, 22620)] // Win11 21H2 / pre-22H2
    [InlineData(10, 22000)] // Win11 21H2
    [InlineData(10, 19045)] // Win10 22H2
    [InlineData(6, 9600)]   // Windows 8.1
    public void Resolve_UnsupportedOsBuild_FallsBackToNone(int osMajor, int osBuild)
    {
        var effective = WindowBackdropPolicy.Resolve(
            BackdropPreference.Auto,
            osMajor,
            osBuild,
            isHighContrast: false,
            isFullscreen: false);

        Assert.Equal(EffectiveBackdrop.None, effective);
        Assert.Equal(1, WindowBackdropPolicy.ToDwmBackdropValue(effective));
        Assert.False(WindowBackdropPolicy.SupportsSystemBackdrop(osMajor, osBuild));
    }

    [Theory]
    [InlineData(BackdropPreference.Auto)]
    [InlineData(BackdropPreference.Mica)]
    [InlineData(BackdropPreference.MicaAlt)]
    public void Resolve_HighContrast_AlwaysFallsBackToNone(BackdropPreference preference)
    {
        var effective = WindowBackdropPolicy.Resolve(
            preference,
            osMajor: 10,
            osBuild: 26100,
            isHighContrast: true,
            isFullscreen: false);

        Assert.Equal(EffectiveBackdrop.None, effective);
    }

    [Theory]
    [InlineData(BackdropPreference.Auto)]
    [InlineData(BackdropPreference.Mica)]
    [InlineData(BackdropPreference.MicaAlt)]
    public void Resolve_Fullscreen_AlwaysFallsBackToNone(BackdropPreference preference)
    {
        var effective = WindowBackdropPolicy.Resolve(
            preference,
            osMajor: 10,
            osBuild: 26100,
            isHighContrast: false,
            isFullscreen: true);

        Assert.Equal(EffectiveBackdrop.None, effective);
    }

    [Theory]
    [InlineData(10, 19041, true)]
    [InlineData(10, 19045, true)]
    [InlineData(10, 22621, true)]
    [InlineData(10, 18363, false)]
    [InlineData(6, 19041, false)]
    public void SupportsImmersiveDarkMode_ChecksOsMajorAndBuild(int osMajor, int osBuild, bool expected)
    {
        Assert.Equal(expected, WindowBackdropPolicy.SupportsImmersiveDarkMode(osMajor, osBuild));
    }

    [Theory]
    [InlineData("Auto", BackdropPreference.Auto)]
    [InlineData("auto", BackdropPreference.Auto)]
    [InlineData("Mica", BackdropPreference.Mica)]
    [InlineData("MicaAlt", BackdropPreference.MicaAlt)]
    [InlineData("None", BackdropPreference.None)]
    [InlineData("Off", BackdropPreference.None)]
    [InlineData("off", BackdropPreference.None)]
    [InlineData("  Mica  ", BackdropPreference.Mica)]
    public void TryParsePreference_ValidStrings_Succeeds(string raw, BackdropPreference expected)
    {
        Assert.True(WindowBackdropPolicy.TryParsePreference(raw, out var parsed));
        Assert.Equal(expected, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Acrylic")]
    [InlineData("99")]
    [InlineData("0")]
    public void TryParsePreference_InvalidStrings_ReturnsFalse(string? raw)
    {
        Assert.False(WindowBackdropPolicy.TryParsePreference(raw, out _));
    }
}
