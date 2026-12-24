using DesktopMediaPlayer.Contracts;
using SeekOrigin = DesktopMediaPlayer.Contracts.SeekOrigin;
using DesktopMediaPlayer.Playback;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class PlaybackFacadeSeekTelemetryTests
{
    [Fact]
    public void NextSeekSeq_IsStrictlyMonotonic()
    {
        using var facade = new PlaybackFacade(new FakePlaybackEngine());

        var s1 = facade.NextSeekSeq();
        var s2 = facade.NextSeekSeq();
        var s3 = facade.NextSeekSeq();

        Assert.Equal(1, s1);
        Assert.Equal(2, s2);
        Assert.Equal(3, s3);
    }

    [Fact]
    public void InnerImplementingISeekTelemetry_ReceivesTagsAndAssignedSeq()
    {
        var inner = new RecordingTelemetryEngine();
        using var facade = new PlaybackFacade(inner);

        var explicitTag = new SeekTag(facade.NextSeekSeq(), SeekOrigin.UserClick, 12345, Coalesced: 2);
        facade.Seek(42.5, explicitTag);
        facade.SeekPreview(50.0, new SeekTag(0, SeekOrigin.UserDrag, 12400, Coalesced: 1));
        facade.SeekRelative(-10.0, SeekPrecision.Keyframe, new SeekTag(0, SeekOrigin.UserKey, 12500));

        Assert.Equal(3, inner.Calls.Count);

        Assert.Equal(("seek", 42.5, (SeekPrecision?)null, 1L, SeekOrigin.UserClick, 12345L, 2), inner.Calls[0]);
        Assert.Equal(("preview", 50.0, (SeekPrecision?)null, 2L, SeekOrigin.UserDrag, 12400L, 1), inner.Calls[1]);
        Assert.Equal(("relative", -10.0, (SeekPrecision?)SeekPrecision.Keyframe, 3L, SeekOrigin.UserKey, 12500L, 0), inner.Calls[2]);
    }

    [Fact]
    public void InnerWithoutISeekTelemetry_FallsBackToLegacySeekMethods()
    {
        var inner = new FakePlaybackEngine();
        using var facade = new PlaybackFacade(inner);

        facade.Seek(12.0, new SeekTag(1, SeekOrigin.UserClick, 100));
        facade.SeekPreview(24.0, new SeekTag(2, SeekOrigin.UserDrag, 200));
        facade.SeekRelative(5.0, SeekPrecision.Keyframe, new SeekTag(3, SeekOrigin.UserKey, 300));

        Assert.Contains("Seek:12", inner.Calls);
        Assert.Contains("Seek:24", inner.Calls);
        Assert.Contains("SeekRelative:5:Keyframe", inner.Calls);
    }

    [Fact]
    public void DisposedFacade_ThrowsOnTelemetrySeekMethods()
    {
        var facade = new PlaybackFacade(new FakePlaybackEngine());
        facade.Dispose();

        var tag = new SeekTag(1, SeekOrigin.UserClick, 100);
        Assert.Throws<ObjectDisposedException>(() => facade.Seek(10, tag));
        Assert.Throws<ObjectDisposedException>(() => facade.SeekPreview(10, tag));
        Assert.Throws<ObjectDisposedException>(() => facade.SeekRelative(5, SeekPrecision.Keyframe, tag));
    }

    private sealed class RecordingTelemetryEngine : IPlaybackEngine, ISeekTelemetry
    {
        public List<(string Kind, double Value, SeekPrecision? Precision, long Seq, SeekOrigin Origin, long InputTs, int Coalesced)> Calls { get; } = new();

        public long NextSeekSeq() => 0;
        public void Seek(double seconds, SeekTag tag) => Calls.Add(("seek", seconds, null, tag.Seq, tag.Origin, tag.InputTimestamp, tag.Coalesced));
        public void SeekPreview(double seconds, SeekTag tag) => Calls.Add(("preview", seconds, null, tag.Seq, tag.Origin, tag.InputTimestamp, tag.Coalesced));
        public void SeekRelative(double deltaSeconds, SeekPrecision precision, SeekTag tag) => Calls.Add(("relative", deltaSeconds, precision, tag.Seq, tag.Origin, tag.InputTimestamp, tag.Coalesced));

        public void Open(string path) { }
        public void Close() { }
        public void Play() { }
        public void Pause() { }
        public void Stop() { }
        public void Seek(double seconds) { }
        public void SeekRelative(double deltaSeconds, SeekPrecision precision) { }
        public void SetVolume(int volume) { }
        public PlaybackState GetState() => PlaybackState.Idle;
        public void FrameStep(int steps) { }
        public void SetMute(bool mute) { }
        public bool GetMute() => false;
        public double GetPosition() => 0;
        public double GetDuration() => 0;
        public IReadOnlyList<MediaTrackInfo> ListTracks() => Array.Empty<MediaTrackInfo>();
        public void SelectTrack(MediaTrackKind kind, int id) { }
        public void LoadExternalSubtitle(string path) { }
        public void SetSubtitleOffset(double seconds) { }
        public void Screenshot(string path) { }
        public MediaInfoBasics GetMediaInfo() => new(null, null, null, null, null, null, null, 0);
        public double GetBufferedEndSeconds() => 0;
        public void Dispose() { }
    }
}
