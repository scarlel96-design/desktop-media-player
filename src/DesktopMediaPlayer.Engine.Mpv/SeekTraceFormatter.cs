using System.Globalization;
using DesktopMediaPlayer.Contracts;
using SeekOrigin = DesktopMediaPlayer.Contracts.SeekOrigin;

namespace DesktopMediaPlayer.Engine.Mpv;

public enum SeekTraceMode
{
    Default,
    Keyframes,
    Exact,
}

public enum SeekTraceCmd
{
    Issued,
    Failed,
    Dropped,
}

public readonly record struct SeekTraceRecord(
    long Seq,
    SeekOrigin Origin,
    SeekTraceMode Mode,
    SeekTraceCmd Cmd,
    int Rc,
    double? FromSeconds,
    double? TargetSeconds,
    long? TInput,
    long TCmd,
    long? TSeekEvent,
    long? TPlaybackRestart,
    long Frequency,
    int Coalesced,
    long? SupersededBy);

/// <summary>
/// Pure formatter for KI-031 monotonic seek_trace log lines (P1-3 D1, G5/G7/G8).
/// Contains no file paths or filenames; always marks present=UNAVAILABLE and first_frame_after_seek=UNAVAILABLE.
/// </summary>
public static class SeekTraceFormatter
{
    public static string FormatOrigin(SeekOrigin origin) => origin switch
    {
        SeekOrigin.UserDrag => "user_drag",
        SeekOrigin.UserClick => "user_click",
        SeekOrigin.UserKey => "user_key",
        SeekOrigin.Resume => "resume",
        SeekOrigin.EofRestart => "eof_restart",
        SeekOrigin.Switch => "switch",
        SeekOrigin.Diag => "diag",
        _ => "unknown",
    };

    public static string FormatMode(SeekTraceMode mode) => mode switch
    {
        SeekTraceMode.Keyframes => "keyframes",
        SeekTraceMode.Exact => "exact",
        _ => "default",
    };

    public static string FormatCmd(SeekTraceCmd cmd) => cmd switch
    {
        SeekTraceCmd.Issued => "issued",
        SeekTraceCmd.Failed => "failed",
        _ => "dropped",
    };

    public static string Format(SeekTraceRecord r)
    {
        var from = FormatSeconds(r.FromSeconds);
        var target = FormatSeconds(r.TargetSeconds);
        double? distVal = r.FromSeconds.HasValue && r.TargetSeconds.HasValue
                          && double.IsFinite(r.FromSeconds.Value) && double.IsFinite(r.TargetSeconds.Value)
            ? r.TargetSeconds.Value - r.FromSeconds.Value
            : null;
        var dist = FormatSeconds(distVal);

        var tInput = FormatTick(r.TInput);
        var tSeek = FormatTick(r.TSeekEvent);
        var tRestart = FormatTick(r.TPlaybackRestart);

        var dInputCmd = FormatDeltaMs(r.TInput, r.TCmd, r.Frequency);
        var dCmdSeek = FormatDeltaMs(r.TCmd, r.TSeekEvent, r.Frequency);
        var dCmdRestart = FormatDeltaMs(r.TCmd, r.TPlaybackRestart, r.Frequency);

        var coalesced = Math.Max(0, r.Coalesced);
        var superseded = r.SupersededBy is > 0 ? r.SupersededBy.Value.ToString(CultureInfo.InvariantCulture) : "none";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"seq={r.Seq} origin={FormatOrigin(r.Origin)} mode={FormatMode(r.Mode)} cmd={FormatCmd(r.Cmd)} rc={r.Rc} from={from} target={target} dist={dist} t_input={tInput} t_cmd={r.TCmd} t_seek_event={tSeek} t_playback_restart={tRestart} freq={r.Frequency} d_input_cmd_ms={dInputCmd} d_cmd_seek_ms={dCmdSeek} d_cmd_restart_ms={dCmdRestart} coalesced={coalesced} superseded_by={superseded} basis=engine_event present=UNAVAILABLE first_frame_after_seek=UNAVAILABLE");
    }

    private static string FormatSeconds(double? value) =>
        value.HasValue && double.IsFinite(value.Value)
            ? value.Value.ToString("0.###", CultureInfo.InvariantCulture)
            : "na";

    private static string FormatTick(long? tick) =>
        tick is > 0 ? tick.Value.ToString(CultureInfo.InvariantCulture) : "na";

    private static string FormatDeltaMs(long? startTick, long? endTick, long freq)
    {
        if (startTick is not > 0 || endTick is not > 0 || freq <= 0 || endTick.Value < startTick.Value)
        {
            return "na";
        }

        var ms = (endTick.Value - startTick.Value) * 1000.0 / freq;
        return ms.ToString("0.###", CultureInfo.InvariantCulture);
    }
}

/// <summary>
/// Pure single-active seek trace tracker handling seek_event, playback_restart, superseding, and cancellation.
/// </summary>
public sealed class SeekTraceTracker
{
    private SeekTraceRecord? _active;

    public bool HasActive => _active.HasValue;

    public SeekTraceRecord? BeginSeek(SeekTraceRecord next, out SeekTraceRecord? closedPrevious)
    {
        closedPrevious = _active is { } prev
            ? prev with { SupersededBy = next.Seq }
            : null;

        if (next.Cmd == SeekTraceCmd.Issued)
        {
            _active = next;
            return null;
        }

        _active = null;
        return next;
    }

    public void OnSeekEvent(long timestamp)
    {
        if (_active is { TSeekEvent: null } cur)
        {
            _active = cur with { TSeekEvent = timestamp };
        }
    }

    public SeekTraceRecord? OnPlaybackRestart(long timestamp)
    {
        if (_active is not { } cur)
        {
            return null;
        }

        _active = null;
        return cur with { TPlaybackRestart = timestamp };
    }

    public SeekTraceRecord? Cancel()
    {
        var prev = _active;
        _active = null;
        return prev;
    }
}
