using System.Diagnostics;

namespace DesktopMediaPlayer.Playback;

public enum ScrubState
{
    Idle,
    Pressed,
    Dragging,
}

public enum ScrubActionKind
{
    None,
    IssuePreview,
    IssueFinal,
}

public readonly record struct ScrubDecision(
    ScrubActionKind Kind,
    double TargetSeconds,
    long InputTimestamp,
    int CoalescedCount);

/// <summary>
/// Pure two-stage scrub state machine (P1-3 D1, G2/G3/G8).
/// WPF- and timer-independent; operates on raw Stopwatch.GetTimestamp() ticks.
/// </summary>
public sealed class ScrubCoalescer
{
    public const int DefaultThrottleMs = 100;

    public static long DefaultThrottleTicks =>
        Math.Max(1L, Stopwatch.Frequency * DefaultThrottleMs / 1000L);

    private readonly long _throttleTicks;
    private ScrubState _state = ScrubState.Idle;
    private double _pressValue;
    private double _latestValue;
    private long _latestInputTs;
    private long _lastPreviewTs;
    private bool _hasPendingPreview;
    private int _coalescedSinceLastIssue;

    public ScrubCoalescer(long throttleTicks)
    {
        _throttleTicks = Math.Max(1L, throttleTicks);
    }

    public ScrubState State => _state;

    public bool HasPendingPreview => _hasPendingPreview;

    public void OnPress(double value, long timestamp)
    {
        _state = ScrubState.Pressed;
        _pressValue = value;
        _latestValue = value;
        _latestInputTs = timestamp;
        _lastPreviewTs = 0;
        _hasPendingPreview = false;
        _coalescedSinceLastIssue = 0;
    }

    public ScrubDecision OnMove(double value, long timestamp)
    {
        if (_state == ScrubState.Idle)
        {
            return default;
        }

        if (_state == ScrubState.Pressed && value == _pressValue)
        {
            return default;
        }

        _state = ScrubState.Dragging;
        if (_hasPendingPreview)
        {
            _coalescedSinceLastIssue++;
        }

        _latestValue = value;
        _latestInputTs = timestamp;
        _hasPendingPreview = true;

        if (_lastPreviewTs == 0 || (timestamp - _lastPreviewTs) >= _throttleTicks)
        {
            return IssuePendingPreview(timestamp);
        }

        return default;
    }

    public ScrubDecision OnTick(long timestamp)
    {
        if (_state != ScrubState.Dragging || !_hasPendingPreview)
        {
            return default;
        }

        if (_lastPreviewTs != 0 && (timestamp - _lastPreviewTs) < _throttleTicks)
        {
            return default;
        }

        return IssuePendingPreview(timestamp);
    }

    public ScrubDecision OnRelease(double value, long timestamp)
    {
        if (_state == ScrubState.Idle)
        {
            return default;
        }

        var coalesced = _coalescedSinceLastIssue + (_hasPendingPreview ? 1 : 0);
        Reset();
        return new ScrubDecision(ScrubActionKind.IssueFinal, value, timestamp, coalesced);
    }

    public void Cancel() => Reset();

    private ScrubDecision IssuePendingPreview(long issueTimestamp)
    {
        _lastPreviewTs = issueTimestamp;
        _hasPendingPreview = false;
        var coalesced = _coalescedSinceLastIssue;
        _coalescedSinceLastIssue = 0;
        return new ScrubDecision(ScrubActionKind.IssuePreview, _latestValue, _latestInputTs, coalesced);
    }

    private void Reset()
    {
        _state = ScrubState.Idle;
        _hasPendingPreview = false;
        _coalescedSinceLastIssue = 0;
        _lastPreviewTs = 0;
    }
}
