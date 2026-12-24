using System.Runtime.InteropServices;
using DesktopMediaPlayer.Engine.Mpv.Native;

namespace DesktopMediaPlayer.Engine.Mpv;

public enum EndFileAction
{
    Apply,
    IgnoreStale,
}

/// <summary>
/// B2: Isolates START_FILE / END_FILE / FILE_LOADED / PLAYBACK_RESTART across file transitions using
/// mpv playlist_entry_id, and gates synchronous position/duration reads while a transition is in flight.
/// </summary>
public sealed class FileTransitionGuard
{
    private long? _activeEntryId;
    private volatile bool _awaitingStart;
    private volatile bool _loaded;

    public long? ActiveEntryId => _activeEntryId;
    public bool AwaitingStart => _awaitingStart;
    public bool Loaded => _loaded;

    /// <summary>True only when the current entry finished FILE_LOADED and no new open is awaiting START_FILE.</summary>
    public bool AcceptsPositionReads => _loaded && !_awaitingStart;

    public void OnOpenRequested()
    {
        _awaitingStart = true;
        _loaded = false;
    }

    public void OnStopRequested()
    {
        _awaitingStart = false;
        _loaded = false;
    }

    public void OnStartFile(long entryId)
    {
        _activeEntryId = entryId;
        _awaitingStart = false;
        _loaded = false;
    }

    public bool OnFileLoaded()
    {
        if (_awaitingStart)
        {
            return false;
        }

        _loaded = true;
        return true;
    }

    public EndFileAction ClassifyEndFile(long? entryId, int reason)
    {
        if (_awaitingStart)
        {
            return EndFileAction.IgnoreStale;
        }

        if (entryId.HasValue && _activeEntryId.HasValue && entryId.Value != _activeEntryId.Value)
        {
            return EndFileAction.IgnoreStale;
        }

        if (!entryId.HasValue && !_activeEntryId.HasValue)
        {
            return EndFileAction.IgnoreStale;
        }

        if (reason is not (2 or 3))
        {
            _loaded = false;
        }

        return EndFileAction.Apply;
    }

    public bool OnPlaybackRestart() => _loaded;

    /// <summary>Returns managed Marshal layout metrics for MpvEventStartFile and MpvEventEndFile.</summary>
    public static (int StartFileSize, int EndFileSize, int EndFilePlaylistEntryIdOffset) GetNativeEventStructLayout() =>
        (Marshal.SizeOf<MpvEventStartFile>(),
         Marshal.SizeOf<MpvEventEndFile>(),
         (int)Marshal.OffsetOf<MpvEventEndFile>(nameof(MpvEventEndFile.playlist_entry_id)));
}
