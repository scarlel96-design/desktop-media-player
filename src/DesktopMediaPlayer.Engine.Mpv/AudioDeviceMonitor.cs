using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Engine.Mpv;

/// <summary>
/// Phase C-3: pure state machine tracking mpv audio-device-list changes
/// (Uninitialized -&gt; Baseline -&gt; Stable / Unavailable). Clock-independent.
/// </summary>
public sealed class AudioDeviceMonitor
{
    private enum MonitorState
    {
        Uninitialized = 0,
        Baseline,
        Stable,
        Unavailable,
    }

    private MonitorState _state = MonitorState.Uninitialized;
    private HashSet<string> _physicalNames = new(StringComparer.Ordinal);
    private IReadOnlyList<AudioDeviceInfo> _currentDevices = Array.Empty<AudioDeviceInfo>();

    public bool IsUnavailable => _state == MonitorState.Unavailable;

    public IReadOnlyList<AudioDeviceInfo> CurrentDevices => _currentDevices;

    public AudioOutputChange? OnDeviceListObserved(IReadOnlyList<AudioDeviceInfo> devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        var snapshot = devices.ToArray();
        var nextPhysical = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in snapshot)
        {
            if (!d.IsAuto)
            {
                nextPhysical.Add(d.Name);
            }
        }

        if (_state == MonitorState.Uninitialized)
        {
            _currentDevices = snapshot;
            _physicalNames = nextPhysical;
            if (nextPhysical.Count == 0)
            {
                _state = MonitorState.Unavailable;
                return new AudioOutputChange(AudioOutputChangeKind.Unavailable, null, IsDefaultRoute: true, snapshot);
            }

            _state = MonitorState.Baseline;
            return null;
        }

        if (nextPhysical.Count == 0)
        {
            var wasUnavailable = _state == MonitorState.Unavailable;
            _currentDevices = snapshot;
            _physicalNames = nextPhysical;
            _state = MonitorState.Unavailable;
            return wasUnavailable
                ? null
                : new AudioOutputChange(AudioOutputChangeKind.Unavailable, null, IsDefaultRoute: true, snapshot);
        }

        if (_state == MonitorState.Unavailable)
        {
            _currentDevices = snapshot;
            _physicalNames = nextPhysical;
            _state = MonitorState.Stable;
            return new AudioOutputChange(AudioOutputChangeKind.Recovered, null, IsDefaultRoute: true, snapshot);
        }

        var anyRemoved = false;
        foreach (var prev in _physicalNames)
        {
            if (!nextPhysical.Contains(prev))
            {
                anyRemoved = true;
                break;
            }
        }

        _currentDevices = snapshot;
        _physicalNames = nextPhysical;
        _state = MonitorState.Stable;

        var kind = anyRemoved ? AudioOutputChangeKind.DeviceLostFallback : AudioOutputChangeKind.Changed;
        return new AudioOutputChange(kind, null, IsDefaultRoute: true, snapshot);
    }

    public AudioOutputChange? OnOutputInitFailure()
    {
        if (_state == MonitorState.Unavailable)
        {
            return null;
        }

        _state = MonitorState.Unavailable;
        return new AudioOutputChange(AudioOutputChangeKind.Unavailable, null, IsDefaultRoute: true, _currentDevices);
    }
}
