using DesktopMediaPlayer.Contracts;

namespace DesktopMediaPlayer.Platform;

public enum AudioNoticeActionKind
{
    None = 0,
    ShowOsd,
    ShowErrorText,
    ClearErrorTextAndShowOsd,
}

public readonly record struct AudioNoticeDecision(AudioNoticeActionKind Kind, string? Message)
{
    public static AudioNoticeDecision None => new(AudioNoticeActionKind.None, null);
}

/// <summary>
/// Phase C-3: pure policy for coalescing audio output change notices (800ms debounce,
/// startup suppression before first FILE_LOADED, duplicate suppression, and ErrorText priority).
/// </summary>
public sealed class AudioOutputNoticePolicy
{
    public const int CoalesceWindowMs = 800;
    public const string UnavailableErrorMessage = "오디오 출력 장치를 사용할 수 없습니다";
    public const string PresetFallbackMessage = "사운드를 적용할 수 없어 기본 출력으로 재생합니다";

    private readonly Func<DateTimeOffset> _clock;
    private readonly TimeSpan _coalesceWindow;

    private bool _firstMediaLoaded;
    private bool _hasPending;
    private AudioOutputChange? _pendingChange;
    private DateTimeOffset _pendingDeadline;
    private bool _sawUnavailableInWindow;
    private bool _wasUnavailable;
    private string? _lastShownText;

    public AudioOutputNoticePolicy(Func<DateTimeOffset>? clock = null, int coalesceWindowMs = CoalesceWindowMs)
    {
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        _coalesceWindow = TimeSpan.FromMilliseconds(Math.Max(0, coalesceWindowMs));
    }

    public bool HasPending => _hasPending;

    public bool IsFirstMediaLoaded => _firstMediaLoaded;

    /// <summary>Marks that the first media file has been loaded; subsequent output changes can produce notices.</summary>
    public void MarkFirstMediaLoaded()
    {
        _firstMediaLoaded = true;
    }

    /// <summary>
    /// Enqueues an engine-level output change. Returns true if the caller should (re)start the 800ms debounce timer.
    /// Changes before the first media load are suppressed.
    /// </summary>
    public bool Enqueue(AudioOutputChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!_firstMediaLoaded)
        {
            if (change.Kind == AudioOutputChangeKind.Unavailable)
            {
                _wasUnavailable = true;
            }
            else if (change.Kind == AudioOutputChangeKind.Recovered)
            {
                _wasUnavailable = false;
            }

            return false;
        }

        _pendingChange = change;
        _pendingDeadline = _clock() + _coalesceWindow;
        _hasPending = true;
        if (change.Kind == AudioOutputChangeKind.Unavailable)
        {
            _sawUnavailableInWindow = true;
        }

        return true;
    }

    /// <summary>
    /// Attempts to flush the pending notice if the 800ms debounce window has elapsed.
    /// Returns false if nothing is pending or the window has not yet elapsed.
    /// </summary>
    public bool TryFlush(bool errorTextVisible, out AudioNoticeDecision decision)
    {
        if (!_hasPending || _pendingChange is null)
        {
            decision = AudioNoticeDecision.None;
            return false;
        }

        if (_clock() < _pendingDeadline)
        {
            decision = AudioNoticeDecision.None;
            return false;
        }

        decision = FlushPendingCore(errorTextVisible);
        return true;
    }

    /// <summary>Flushes any pending notice immediately (used when the UI DispatcherTimer ticks).</summary>
    public AudioNoticeDecision FlushImmediate(bool errorTextVisible)
    {
        if (!_hasPending || _pendingChange is null)
        {
            return AudioNoticeDecision.None;
        }

        return FlushPendingCore(errorTextVisible);
    }

    public void ResetPending()
    {
        _hasPending = false;
        _pendingChange = null;
        _sawUnavailableInWindow = false;
    }

    private AudioNoticeDecision FlushPendingCore(bool errorTextVisible)
    {
        var change = _pendingChange;
        var sawUnavailable = _sawUnavailableInWindow;
        _hasPending = false;
        _pendingChange = null;
        _sawUnavailableInWindow = false;

        if (change is null)
        {
            return AudioNoticeDecision.None;
        }

        if (change.Kind == AudioOutputChangeKind.Unavailable)
        {
            _wasUnavailable = true;
            _lastShownText = null;
            return new AudioNoticeDecision(AudioNoticeActionKind.ShowErrorText, UnavailableErrorMessage);
        }

        var wasUnavailableBefore = _wasUnavailable;
        var isRecovery = wasUnavailableBefore || sawUnavailable || change.Kind == AudioOutputChangeKind.Recovered;
        var effectiveKind = change.Kind == AudioOutputChangeKind.DeviceLostFallback
            ? AudioOutputChangeKind.DeviceLostFallback
            : isRecovery
                ? AudioOutputChangeKind.Recovered
                : AudioOutputChangeKind.Changed;

        var message = FormatOutputMessage(effectiveKind, change.DeviceDescription, change.IsDefaultRoute);

        if (!isRecovery && string.Equals(message, _lastShownText, StringComparison.Ordinal))
        {
            return AudioNoticeDecision.None;
        }

        if (errorTextVisible && !wasUnavailableBefore)
        {
            return AudioNoticeDecision.None;
        }

        _wasUnavailable = false;
        _lastShownText = message;
        return wasUnavailableBefore
            ? new AudioNoticeDecision(AudioNoticeActionKind.ClearErrorTextAndShowOsd, message)
            : new AudioNoticeDecision(AudioNoticeActionKind.ShowOsd, message);
    }

    public static string FormatOutputMessage(AudioOutputChangeKind kind, string? deviceDescription, bool isDefaultRoute)
    {
        var hasFriendlyName = !isDefaultRoute && !string.IsNullOrWhiteSpace(deviceDescription);
        var formattedName = hasFriendlyName
            ? DeviceNameFormatter.MiddleEllipsis(deviceDescription)
            : DeviceNameFormatter.DefaultDeviceLabel;

        return kind switch
        {
            AudioOutputChangeKind.Unavailable => UnavailableErrorMessage,
            AudioOutputChangeKind.DeviceLostFallback => hasFriendlyName
                ? $"출력 장치가 분리되어 {DeviceNameFormatter.WithRoParticle(formattedName)} 전환했습니다"
                : "출력 장치가 분리되어 기본 장치로 전환했습니다",
            AudioOutputChangeKind.Recovered => $"출력 장치: {formattedName}",
            _ => $"출력 장치: {formattedName}",
        };
    }

    public static string FormatPresetLabel(AudioPreset preset) => preset switch
    {
        AudioPreset.Night => "야간",
        AudioPreset.Voice => "대화 강조",
        AudioPreset.Loudness => "음량 균일화",
        _ => "끄기",
    };

    public static string FormatPresetOsd(AudioPreset preset) => $"사운드: {FormatPresetLabel(preset)}";
}
