namespace DesktopMediaPlayer.Engine.Mpv;

/// <summary>Engine-thread policy for one confirmed fallback per load.</summary>
internal sealed class DecoderFallbackNotice
{
    internal const long ConfirmationMs = 500;
    private long? _generation;
    private int? _track;
    private bool _sawHardware;
    private bool _notified;
    private (long Tick, double Position)? _candidate;

    internal bool HasPendingConfirmation => _candidate.HasValue;

    internal void Interrupt() => _candidate = null;

    internal bool Observe(long generation, int? videoTrack, bool stable,
        string? decoder, long tick, double position)
    {
        if (_generation is long current && generation < current) return false;
        if (_generation != generation)
        {
            _generation = generation;
            _track = null;
            _sawHardware = _notified = false;
            Interrupt();
        }

        if (_notified) return false;
        if (_track != videoTrack)
        {
            _track = videoTrack;
            _sawHardware = false;
            Interrupt();
        }

        if (videoTrack is not > 0 || !stable)
        {
            Interrupt();
            return false;
        }

        var value = decoder?.Trim();
        if (string.Equals(value, "d3d11va", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "d3d11va-copy", StringComparison.OrdinalIgnoreCase))
        {
            _sawHardware = true;
            Interrupt();
            return false;
        }

        if (!_sawHardware || !string.Equals(value, "no", StringComparison.OrdinalIgnoreCase)
            || !double.IsFinite(position) || position < 0)
        {
            Interrupt();
            return false;
        }

        if (_candidate is not { } first)
        {
            _candidate = (tick, position);
            return false;
        }

        var elapsed = tick - first.Tick;
        var progress = position - first.Position;
        if (elapsed <= 0) return false;
        // Discontinuous and widely separated samples cannot confirm stable playback.
        if (elapsed > 1500 || progress < 0 || progress > elapsed * 0.004 + 0.25)
        {
            _candidate = (tick, position);
            return false;
        }

        if (elapsed < ConfirmationMs || progress < 0.1) return false;
        Interrupt();
        return _notified = true;
    }

    internal static bool CanDeliver(long sampled, long current, bool disposed, bool playing)
        => !disposed && sampled == current && playing;
}
