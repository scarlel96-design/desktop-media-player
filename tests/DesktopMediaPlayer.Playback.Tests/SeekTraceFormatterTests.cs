using DesktopMediaPlayer.Contracts;
using SeekOrigin = DesktopMediaPlayer.Contracts.SeekOrigin;
using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class SeekTraceFormatterTests
{
    [Fact]
    public void Format_CompleteRecord_MatchesExactFieldOrderAndUnavailableMarkers()
    {
        var record = new SeekTraceRecord(
            Seq: 7,
            Origin: SeekOrigin.UserClick,
            Mode: SeekTraceMode.Default,
            Cmd: SeekTraceCmd.Issued,
            Rc: 0,
            FromSeconds: 10.5,
            TargetSeconds: 42.25,
            TInput: 1000,
            TCmd: 1500,
            TSeekEvent: 2000,
            TPlaybackRestart: 3500,
            Frequency: 10000,
            Coalesced: 3,
            SupersededBy: null);

        var line = SeekTraceFormatter.Format(record);

        Assert.Equal(
            "seq=7 origin=user_click mode=default cmd=issued rc=0 from=10.5 target=42.25 dist=31.75 t_input=1000 t_cmd=1500 t_seek_event=2000 t_playback_restart=3500 freq=10000 d_input_cmd_ms=50 d_cmd_seek_ms=50 d_cmd_restart_ms=200 coalesced=3 superseded_by=none basis=engine_event present=UNAVAILABLE first_frame_after_seek=UNAVAILABLE",
            line);
        Assert.DoesNotContain("/", line);
        Assert.DoesNotContain("\\", line);
    }

    [Fact]
    public void Format_MissingOptionalValues_UsesNaAndSupersededId()
    {
        var record = new SeekTraceRecord(
            Seq: 2,
            Origin: SeekOrigin.UserDrag,
            Mode: SeekTraceMode.Keyframes,
            Cmd: SeekTraceCmd.Issued,
            Rc: 0,
            FromSeconds: null,
            TargetSeconds: 120.0,
            TInput: null,
            TCmd: 5000,
            TSeekEvent: null,
            TPlaybackRestart: null,
            Frequency: 10_000_000,
            Coalesced: 1,
            SupersededBy: 3);

        var line = SeekTraceFormatter.Format(record);

        Assert.Contains("from=na target=120 dist=na", line);
        Assert.Contains("t_input=na t_cmd=5000 t_seek_event=na t_playback_restart=na", line);
        Assert.Contains("d_input_cmd_ms=na d_cmd_seek_ms=na d_cmd_restart_ms=na", line);
        Assert.Contains("coalesced=1 superseded_by=3", line);
        Assert.EndsWith("basis=engine_event present=UNAVAILABLE first_frame_after_seek=UNAVAILABLE", line);
    }

    [Theory]
    [InlineData(SeekOrigin.UserDrag, "user_drag")]
    [InlineData(SeekOrigin.UserClick, "user_click")]
    [InlineData(SeekOrigin.UserKey, "user_key")]
    [InlineData(SeekOrigin.Resume, "resume")]
    [InlineData(SeekOrigin.EofRestart, "eof_restart")]
    [InlineData(SeekOrigin.Switch, "switch")]
    [InlineData(SeekOrigin.Diag, "diag")]
    [InlineData(SeekOrigin.Unknown, "unknown")]
    public void FormatOrigin_MapsAllOrigins(SeekOrigin origin, string expected)
    {
        Assert.Equal(expected, SeekTraceFormatter.FormatOrigin(origin));
    }

    [Theory]
    [InlineData(SeekTraceMode.Default, "default")]
    [InlineData(SeekTraceMode.Keyframes, "keyframes")]
    [InlineData(SeekTraceMode.Exact, "exact")]
    public void FormatMode_MapsAllModes(SeekTraceMode mode, string expected)
    {
        Assert.Equal(expected, SeekTraceFormatter.FormatMode(mode));
    }

    [Fact]
    public void Tracker_SupersedesOpenSeekWhenNextSeekArrivesBeforeRestart()
    {
        var tracker = new SeekTraceTracker();
        var r1 = new SeekTraceRecord(1, SeekOrigin.UserDrag, SeekTraceMode.Keyframes, SeekTraceCmd.Issued, 0, 10, 20, 100, 110, null, null, 1000, 0, null);
        var r2 = new SeekTraceRecord(2, SeekOrigin.UserClick, SeekTraceMode.Default, SeekTraceCmd.Issued, 0, 20, 50, 200, 210, null, null, 1000, 2, null);

        Assert.Null(tracker.BeginSeek(r1, out var closed1));
        Assert.Null(closed1);
        tracker.OnSeekEvent(130);

        Assert.Null(tracker.BeginSeek(r2, out var closed2));
        Assert.NotNull(closed2);
        Assert.Equal(1, closed2.Value.Seq);
        Assert.Equal(130, closed2.Value.TSeekEvent);
        Assert.Null(closed2.Value.TPlaybackRestart);
        Assert.Equal(2, closed2.Value.SupersededBy);

        tracker.OnSeekEvent(240);
        var done = tracker.OnPlaybackRestart(300);
        Assert.NotNull(done);
        Assert.Equal(2, done.Value.Seq);
        Assert.Equal(240, done.Value.TSeekEvent);
        Assert.Equal(300, done.Value.TPlaybackRestart);
        Assert.Null(done.Value.SupersededBy);
        Assert.False(tracker.HasActive);
    }

    [Fact]
    public void Tracker_FailedOrDroppedSeek_EmitsImmediatelyAndClearsActive()
    {
        var tracker = new SeekTraceTracker();
        var failed = new SeekTraceRecord(4, SeekOrigin.UserKey, SeekTraceMode.Keyframes, SeekTraceCmd.Failed, -12, 5, 10, 100, 110, null, null, 1000, 0, null);

        var immediate = tracker.BeginSeek(failed, out var closedPrev);
        Assert.Null(closedPrev);
        Assert.NotNull(immediate);
        Assert.Equal(SeekTraceCmd.Failed, immediate.Value.Cmd);
        Assert.False(tracker.HasActive);
    }

    [Fact]
    public void Tracker_Cancel_ReturnsOpenRecordWithoutFabricatingRestart()
    {
        var tracker = new SeekTraceTracker();
        var r1 = new SeekTraceRecord(9, SeekOrigin.Resume, SeekTraceMode.Default, SeekTraceCmd.Issued, 0, 0, 30, null, 500, null, null, 1000, 0, null);
        tracker.BeginSeek(r1, out _);

        var cancelled = tracker.Cancel();
        Assert.NotNull(cancelled);
        Assert.Equal(9, cancelled.Value.Seq);
        Assert.Null(cancelled.Value.TPlaybackRestart);
        Assert.Null(cancelled.Value.SupersededBy);
        Assert.False(tracker.HasActive);
    }
}
