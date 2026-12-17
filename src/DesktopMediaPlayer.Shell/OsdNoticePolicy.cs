namespace DesktopMediaPlayer.Shell;

internal enum OsdPriority { Normal, System }

/// <summary>Arbitrates display requests on the UI thread, independently of WPF.</summary>
internal sealed class OsdNoticePolicy
{
    internal const long ProtectedMs = 2000;
    internal const long SystemVisibleMs = 4000;
    internal const long NormalVisibleMs = 1500;
    private const long FadeMs = 300;

    private long _shownAt;
    private OsdPriority? _current;
    private string? _queued;

    internal bool Request(string text, long now, OsdPriority priority = OsdPriority.Normal)
    {
        if (priority == OsdPriority.Normal && _current == OsdPriority.System && now - _shownAt < ProtectedMs)
        {
            _queued = text;
            return false;
        }

        _queued = null;
        _current = priority;
        _shownAt = now;
        return true;
    }

    internal string? TakeDeferred(long now)
    {
        if (_current != OsdPriority.System || now - _shownAt < ProtectedMs)
            return null;

        var next = _queued;
        _queued = null;
        return next;
    }

    internal double OpacityAt(long now)
    {
        if (_current is null) return 0;
        var duration = _current == OsdPriority.System ? SystemVisibleMs : NormalVisibleMs;
        return Math.Clamp((duration - (now - _shownAt)) / (double)FadeMs, 0, 1);
    }

    internal bool CancelSystem()
    {
        if (_current != OsdPriority.System) return false;
        _current = null;
        _queued = null;
        return true;
    }
}
