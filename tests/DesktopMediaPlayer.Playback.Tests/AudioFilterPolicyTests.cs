using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class AudioFilterPolicyTests
{
    [Fact]
    public void BuildAf_ExactStrings_MatchSaa14()
    {
        Assert.Equal("", AudioFilterPolicy.BuildAf(AudioPreset.Off));
        Assert.Equal(
            "lavfi=[dynaudnorm=f=20:g=5:p=0.90:m=10,alimiter=limit=0.95:attack=5:release=50:latency=1]",
            AudioFilterPolicy.BuildAf(AudioPreset.Night));
        Assert.Equal(
            "lavfi=[highpass=f=85:p=2,equalizer=f=2500:t=q:w=1.2:g=4,acompressor=threshold=-20dB:ratio=3:attack=10:release=120:makeup=2,alimiter=limit=0.95:attack=5:release=50:latency=1]",
            AudioFilterPolicy.BuildAf(AudioPreset.Voice));
        Assert.Equal(
            "lavfi=[dynaudnorm=f=20:g=5:p=0.95:m=8,alimiter=limit=0.95:attack=5:release=50:latency=1]",
            AudioFilterPolicy.BuildAf(AudioPreset.Loudness));
    }

    [Theory]
    [InlineData(AudioPreset.Off)]
    [InlineData(AudioPreset.Night)]
    [InlineData(AudioPreset.Voice)]
    [InlineData(AudioPreset.Loudness)]
    public void BuildAf_AllFiltersInLgplWhitelist(AudioPreset preset)
    {
        var af = AudioFilterPolicy.BuildAf(preset);
        Assert.True(AudioFilterPolicy.IsWhitelistedAf(af));
        Assert.True(AudioFilterPolicy.TryExtractFilterNames(af, out var names));
        foreach (var name in names)
        {
            Assert.Contains(name, AudioFilterPolicy.WhitelistedFilters);
        }
    }

    [Theory]
    [InlineData("lavfi=[loudnorm=I=-16]")]
    [InlineData("lavfi=[dialoguenhance=original=1]")]
    [InlineData("lavfi=[rubberband=tempo=1.0]")]
    [InlineData("lavfi=[dynaudnorm=f=20,loudnorm=I=-16]")]
    public void IsWhitelistedAf_RejectsNonWhitelistedFilters(string af)
    {
        Assert.False(AudioFilterPolicy.IsWhitelistedAf(af));
    }

    [Fact]
    public void BuildAf_UndefinedEnum_ReturnsEmpty()
    {
        Assert.Equal("", AudioFilterPolicy.BuildAf((AudioPreset)999));
    }

    [Theory]
    [InlineData("lavfi=[dynaudnorm=f=20")]
    [InlineData("lavfi=dynaudnorm=f=20]")]
    [InlineData("lavfi=[[dynaudnorm=f=20]]")]
    [InlineData("lavfi=[]")]
    [InlineData("dynaudnorm=f=20")]
    public void IsWhitelistedAf_RejectsMalformedOrUnbalancedBrackets(string af)
    {
        Assert.False(AudioFilterPolicy.IsWhitelistedAf(af));
    }

    [Fact]
    public void MatchesReadback_ChecksPresenceOfAllRequestedFilterNames()
    {
        var night = AudioFilterPolicy.BuildAf(AudioPreset.Night);
        Assert.True(AudioFilterPolicy.MatchesReadback("", ""));
        Assert.True(AudioFilterPolicy.MatchesReadback("[]", ""));
        Assert.True(AudioFilterPolicy.MatchesReadback("lavfi=[dynaudnorm=f=20,alimiter=limit=0.95]", night));
        Assert.False(AudioFilterPolicy.MatchesReadback("lavfi=[dynaudnorm=f=20]", night));
        Assert.False(AudioFilterPolicy.MatchesReadback("", night));
    }
}
