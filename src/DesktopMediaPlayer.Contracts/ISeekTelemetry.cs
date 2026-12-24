namespace DesktopMediaPlayer.Contracts;

/// <summary>Origin of a seek request for KI-031 monotonic seek_trace correlation.</summary>
public enum SeekOrigin
{
    Unknown,
    UserDrag,
    UserClick,
    UserKey,
    Resume,
    EofRestart,
    Switch,
    Diag,
}

/// <summary>
/// Monotonic correlation metadata attached to a seek request.
/// InputTimestamp is a raw Stopwatch.GetTimestamp() tick (0 when unavailable).
/// Coalesced is the count of superseded/dropped drag previews merged into this seek.
/// </summary>
public readonly record struct SeekTag(
    long Seq,
    SeekOrigin Origin,
    long InputTimestamp,
    int Coalesced = 0);

/// <summary>
/// Additive-only seek telemetry and two-stage scrub extension (P1-3 D1, G1/G2).
/// Existing IPlaybackEngine signatures remain unchanged.
/// </summary>
public interface ISeekTelemetry
{
    long NextSeekSeq();
    void Seek(double seconds, SeekTag tag);
    void SeekPreview(double seconds, SeekTag tag);
    void SeekRelative(double deltaSeconds, SeekPrecision precision, SeekTag tag);
}
