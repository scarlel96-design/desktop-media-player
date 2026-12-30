using DesktopMediaPlayer.Contracts;
using DesktopMediaPlayer.Platform;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class AudioOutputNoticePolicyTests
{
    private static readonly IReadOnlyList<AudioDeviceInfo> SampleDevices = new[]
    {
        new AudioDeviceInfo("auto", "Autoselect device", true),
        new AudioDeviceInfo("wasapi/{1}", "스피커", false),
    };

    [Fact]
    public void SuppressesAllNoticesBeforeFirstMediaLoaded()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var policy = new AudioOutputNoticePolicy(() => now);

        var armed = policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Changed, null, true, SampleDevices));
        Assert.False(armed);
        Assert.False(policy.HasPending);
        Assert.False(policy.TryFlush(errorTextVisible: false, out _));
    }

    [Fact]
    public void Debounces800msAndRestartsTimerOnSubsequentChanges()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var policy = new AudioOutputNoticePolicy(() => now);
        policy.MarkFirstMediaLoaded();

        Assert.True(policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Changed, null, true, SampleDevices)));
        now = now.AddMilliseconds(500);
        Assert.False(policy.TryFlush(errorTextVisible: false, out _));

        // Second change at +500ms restarts the 800ms window to +1300ms.
        Assert.True(policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.DeviceLostFallback, null, true, SampleDevices)));
        now = now.AddMilliseconds(700); // +1200ms total
        Assert.False(policy.TryFlush(errorTextVisible: false, out _));

        now = now.AddMilliseconds(100); // +1300ms total
        Assert.True(policy.TryFlush(errorTextVisible: false, out var decision));
        Assert.Equal(AudioNoticeActionKind.ShowOsd, decision.Kind);
        Assert.Equal("출력 장치가 분리되어 기본 장치로 전환했습니다", decision.Message);
    }

    [Fact]
    public void SuppressesDuplicateMessage()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var policy = new AudioOutputNoticePolicy(() => now);
        policy.MarkFirstMediaLoaded();

        policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Changed, null, true, SampleDevices));
        now = now.AddMilliseconds(800);
        Assert.True(policy.TryFlush(false, out var first));
        Assert.Equal(AudioNoticeActionKind.ShowOsd, first.Kind);
        Assert.Equal("출력 장치: 기본 장치", first.Message);

        policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Changed, null, true, SampleDevices));
        now = now.AddMilliseconds(800);
        Assert.True(policy.TryFlush(false, out var second));
        Assert.Equal(AudioNoticeActionKind.None, second.Kind);
    }

    [Fact]
    public void UnavailableRoutesToErrorText_NotOsd_AndRecoveryClearsErrorText()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var policy = new AudioOutputNoticePolicy(() => now);
        policy.MarkFirstMediaLoaded();

        policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Unavailable, null, true, Array.Empty<AudioDeviceInfo>()));
        now = now.AddMilliseconds(800);
        Assert.True(policy.TryFlush(false, out var unavail));
        Assert.Equal(AudioNoticeActionKind.ShowErrorText, unavail.Kind);
        Assert.Equal(AudioOutputNoticePolicy.UnavailableErrorMessage, unavail.Message);

        policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Recovered, null, true, SampleDevices));
        now = now.AddMilliseconds(800);
        Assert.True(policy.TryFlush(errorTextVisible: true, out var recovered));
        Assert.Equal(AudioNoticeActionKind.ClearErrorTextAndShowOsd, recovered.Kind);
        Assert.Equal("출력 장치: 기본 장치", recovered.Message);
    }

    [Fact]
    public void UnavailableThenRecoveredInsideSameWindow_EmitsRecoveredOsd()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var policy = new AudioOutputNoticePolicy(() => now);
        policy.MarkFirstMediaLoaded();

        policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Unavailable, null, true, Array.Empty<AudioDeviceInfo>()));
        now = now.AddMilliseconds(200);
        policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Recovered, null, true, SampleDevices));
        now = now.AddMilliseconds(800);

        Assert.True(policy.TryFlush(false, out var decision));
        Assert.Equal(AudioNoticeActionKind.ShowOsd, decision.Kind);
        Assert.Equal("출력 장치: 기본 장치", decision.Message);
    }

    [Fact]
    public void SuppressesSystemNoticeWhenUnrelatedErrorTextIsVisible()
    {
        var now = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        var policy = new AudioOutputNoticePolicy(() => now);
        policy.MarkFirstMediaLoaded();

        policy.Enqueue(new AudioOutputChange(AudioOutputChangeKind.Changed, null, true, SampleDevices));
        now = now.AddMilliseconds(800);
        Assert.True(policy.TryFlush(errorTextVisible: true, out var decision));
        Assert.Equal(AudioNoticeActionKind.None, decision.Kind);
    }
}
