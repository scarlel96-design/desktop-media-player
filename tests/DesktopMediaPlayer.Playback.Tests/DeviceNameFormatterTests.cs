using System.Globalization;
using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class DeviceNameFormatterTests
{
    [Fact]
    public void MiddleEllipsis_24OrFewer_Unchanged()
    {
        var exact24 = new string('A', 24);
        Assert.Equal(exact24, DeviceNameFormatter.MiddleEllipsis(exact24));
        Assert.Equal("스피커 (Realtek)", DeviceNameFormatter.MiddleEllipsis("스피커 (Realtek)"));
    }

    [Fact]
    public void MiddleEllipsis_25OrMore_Returns12PlusEllipsisPlus11()
    {
        var s = "0123456789ABCDEFGHIJKLMNO"; // 25 chars
        var result = DeviceNameFormatter.MiddleEllipsis(s);
        Assert.Equal("0123456789AB\u2026EFGHIJKLMNO", result);
        Assert.Equal(24, new StringInfo(result).LengthInTextElements);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MiddleEllipsis_NullOrWhitespace_ReturnsDefaultDeviceLabel(string? input)
    {
        Assert.Equal("기본 장치", DeviceNameFormatter.MiddleEllipsis(input));
    }

    [Fact]
    public void MiddleEllipsis_DoesNotSplitSurrogatePairs()
    {
        var headphone = char.ConvertFromUtf32(0x1F3A7);
        var input = string.Concat(Enumerable.Repeat(headphone, 26));
        var result = DeviceNameFormatter.MiddleEllipsis(input);
        Assert.Equal(24, new StringInfo(result).LengthInTextElements);
        Assert.Equal(string.Concat(Enumerable.Repeat(headphone, 12)) + "\u2026" + string.Concat(Enumerable.Repeat(headphone, 11)), result);
    }

    [Theory]
    [InlineData("스피커", "스피커로")]
    [InlineData("기본 장치", "기본 장치로")]
    [InlineData("케이블", "케이블로")]
    [InlineData("헤드셋", "헤드셋으로")]
    [InlineData("USB DAC", "USB DAC로")]
    public void WithRoParticle_HandlesKoreanAndNonKoreanEndings(string name, string expected)
    {
        Assert.Equal(expected, DeviceNameFormatter.WithRoParticle(name));
    }
}
