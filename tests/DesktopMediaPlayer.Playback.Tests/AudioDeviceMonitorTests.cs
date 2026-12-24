using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class AudioDeviceMonitorTests
{
    private static readonly AudioDeviceInfo Auto = new("auto", "Autoselect device", true);
    private static readonly AudioDeviceInfo Speaker = new("wasapi/{1}", "스피커", false);
    private static readonly AudioDeviceInfo UsbDac = new("wasapi/{2}", "USB DAC", false);

    [Fact]
    public void FirstSnapshotWithPhysicalDevice_ProducesNoEvent()
    {
        var monitor = new AudioDeviceMonitor();
        var change = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        Assert.Null(change);
        Assert.False(monitor.IsUnavailable);
        Assert.Equal(2, monitor.CurrentDevices.Count);
    }

    [Fact]
    public void InitialZeroPhysicalDevices_EmitsUnavailable()
    {
        var monitor = new AudioDeviceMonitor();
        var change = monitor.OnDeviceListObserved(new[] { Auto });

        Assert.NotNull(change);
        Assert.Equal(AudioOutputChangeKind.Unavailable, change.Kind);
        Assert.True(monitor.IsUnavailable);
    }

    [Fact]
    public void DeviceRemoved_EmitsDeviceLostFallback()
    {
        var monitor = new AudioDeviceMonitor();
        _ = monitor.OnDeviceListObserved(new[] { Auto, Speaker, UsbDac });

        var change = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        Assert.NotNull(change);
        Assert.Equal(AudioOutputChangeKind.DeviceLostFallback, change.Kind);
        Assert.True(change.IsDefaultRoute);
    }

    [Fact]
    public void DeviceAdded_EmitsChanged()
    {
        var monitor = new AudioDeviceMonitor();
        _ = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        var change = monitor.OnDeviceListObserved(new[] { Auto, Speaker, UsbDac });

        Assert.NotNull(change);
        Assert.Equal(AudioOutputChangeKind.Changed, change.Kind);
        Assert.True(change.IsDefaultRoute);
    }

    [Fact]
    public void IdenticalListNotification_EmitsChangedForDefaultRouteSwitch()
    {
        var monitor = new AudioDeviceMonitor();
        _ = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        var change = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        Assert.NotNull(change);
        Assert.Equal(AudioOutputChangeKind.Changed, change.Kind);
        Assert.True(change.IsDefaultRoute);
    }

    [Fact]
    public void AllRemovedThenRestored_EmitsUnavailableThenRecovered()
    {
        var monitor = new AudioDeviceMonitor();
        _ = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        var lostAll = monitor.OnDeviceListObserved(new[] { Auto });
        Assert.NotNull(lostAll);
        Assert.Equal(AudioOutputChangeKind.Unavailable, lostAll.Kind);
        Assert.True(monitor.IsUnavailable);

        // Repeated zero-device notification stays silent.
        Assert.Null(monitor.OnDeviceListObserved(new[] { Auto }));

        var recovered = monitor.OnDeviceListObserved(new[] { Auto, Speaker });
        Assert.NotNull(recovered);
        Assert.Equal(AudioOutputChangeKind.Recovered, recovered.Kind);
        Assert.False(monitor.IsUnavailable);
    }

    [Fact]
    public void ParseFailure_DoesNotAlterPreviousSnapshot()
    {
        var monitor = new AudioDeviceMonitor();
        _ = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        Assert.False(AudioDeviceListParser.TryParse("{bad", out _));
        Assert.Equal(2, monitor.CurrentDevices.Count);
        Assert.False(monitor.IsUnavailable);
    }

    [Fact]
    public void OutputInitFailure_EmitsUnavailableOnce()
    {
        var monitor = new AudioDeviceMonitor();
        _ = monitor.OnDeviceListObserved(new[] { Auto, Speaker });

        var first = monitor.OnOutputInitFailure();
        Assert.NotNull(first);
        Assert.Equal(AudioOutputChangeKind.Unavailable, first.Kind);
        Assert.Null(monitor.OnOutputInitFailure());
    }
}
