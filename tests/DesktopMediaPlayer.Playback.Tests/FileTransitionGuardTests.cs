using DesktopMediaPlayer.Engine.Mpv;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class FileTransitionGuardTests
{
    [Fact]
    public void FirstOpen_StartFile_ThenFileLoaded_Accepts()
    {
        var guard = new FileTransitionGuard();
        guard.OnOpenRequested();
        Assert.True(guard.AwaitingStart);
        Assert.False(guard.Loaded);
        Assert.False(guard.AcceptsPositionReads);

        guard.OnStartFile(1);
        Assert.Equal(1L, guard.ActiveEntryId);
        Assert.False(guard.AwaitingStart);
        Assert.False(guard.Loaded);
        Assert.False(guard.AcceptsPositionReads);

        Assert.True(guard.OnFileLoaded());
        Assert.True(guard.Loaded);
        Assert.True(guard.AcceptsPositionReads);
    }

    [Fact]
    public void Replace_OldEndFileStop_BeforeNewStart_Ignored()
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();

        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: 2));
        Assert.True(guard.AwaitingStart);
    }

    [Fact]
    public void Replace_OldEndFileEof_BeforeNewStart_Ignored()
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();

        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: 0));
    }

    [Fact]
    public void Replace_OldEndFileError_BeforeNewStart_Ignored_NoFallback()
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();

        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: 4));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Replace_OldEndFileUnknownReason_Ignored(int reason)
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();

        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: reason));
    }

    [Fact]
    public void Replace_EndFileWithoutData_WhileAwaitingStart_Ignored()
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();

        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: null, reason: -1));
    }

    [Fact]
    public void EndFile_WithoutData_WhenNoActiveEntry_Ignored()
    {
        var guard = new FileTransitionGuard();

        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: null, reason: -1));
    }

    [Fact]
    public void EndFile_WithoutData_WhenActiveAndNotAwaiting_Applied()
    {
        var guard = StartAndLoad(entryId: 1);

        Assert.Equal(EndFileAction.Apply, guard.ClassifyEndFile(entryId: null, reason: -1));
        Assert.False(guard.Loaded);
    }

    [Fact]
    public void EndFile_DifferentEntryId_AfterNewStart_Ignored()
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();
        guard.OnStartFile(2);

        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: 4));
        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: 0));
        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: 2));
        Assert.Equal(2L, guard.ActiveEntryId);
    }

    [Fact]
    public void EndFile_CurrentEntry_Error_Applied()
    {
        var guard = StartAndLoad(entryId: 3);

        Assert.Equal(EndFileAction.Apply, guard.ClassifyEndFile(entryId: 3, reason: 4));
        Assert.False(guard.Loaded);
        Assert.False(guard.AcceptsPositionReads);
    }

    [Fact]
    public void EndFile_CurrentEntry_Eof_Applied()
    {
        var guard = StartAndLoad(entryId: 3);

        Assert.Equal(EndFileAction.Apply, guard.ClassifyEndFile(entryId: 3, reason: 0));
        Assert.False(guard.Loaded);
    }

    [Fact]
    public void EndFile_CurrentEntry_Stop_Applied()
    {
        var guard = StartAndLoad(entryId: 3);

        Assert.Equal(EndFileAction.Apply, guard.ClassifyEndFile(entryId: 3, reason: 2));
    }

    [Fact]
    public void EndFile_Redirect_CurrentEntry_Applied_StateUnchangedByMapping()
    {
        var guard = StartAndLoad(entryId: 4);

        Assert.Equal(EndFileAction.Apply, guard.ClassifyEndFile(entryId: 4, reason: 5));
        Assert.False(guard.Loaded);
    }

    [Fact]
    public void StaleFileLoaded_BeforeNewStart_Ignored()
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();

        Assert.False(guard.OnFileLoaded());
        Assert.False(guard.Loaded);
        Assert.False(guard.AcceptsPositionReads);
    }

    [Fact]
    public void FileLoaded_AfterNewStart_Accepted()
    {
        var guard = StartAndLoad(entryId: 1);
        guard.OnOpenRequested();
        guard.OnStartFile(2);

        Assert.True(guard.OnFileLoaded());
        Assert.True(guard.Loaded);
        Assert.True(guard.AcceptsPositionReads);
    }

    [Fact]
    public void PlaybackRestart_BeforeFileLoaded_DoesNotCountAsFirstFrame()
    {
        var guard = new FileTransitionGuard();
        guard.OnOpenRequested();
        Assert.False(guard.OnPlaybackRestart());

        guard.OnStartFile(1);
        Assert.False(guard.OnPlaybackRestart());

        Assert.True(guard.OnFileLoaded());
        Assert.True(guard.OnPlaybackRestart());
    }

    [Fact]
    public void PositionGate_ClosedAfterOpen_OpenAfterFileLoaded_ClosedAfterStop()
    {
        var guard = new FileTransitionGuard();
        Assert.False(guard.AcceptsPositionReads);

        guard.OnOpenRequested();
        Assert.False(guard.AcceptsPositionReads);

        guard.OnStartFile(10);
        Assert.False(guard.AcceptsPositionReads);

        Assert.True(guard.OnFileLoaded());
        Assert.True(guard.AcceptsPositionReads);

        guard.OnStopRequested();
        Assert.False(guard.AcceptsPositionReads);
    }

    [Fact]
    public void GpuFallbackReload_BehavesLikeNewOpen()
    {
        var guard = StartAndLoad(entryId: 1);
        Assert.Equal(EndFileAction.Apply, guard.ClassifyEndFile(entryId: 1, reason: 4));

        // TryGpuFallback calls OnOpenRequested before reloading.
        guard.OnOpenRequested();
        Assert.True(guard.AwaitingStart);
        Assert.False(guard.AcceptsPositionReads);
        Assert.Equal(EndFileAction.IgnoreStale, guard.ClassifyEndFile(entryId: 1, reason: 2));
        Assert.False(guard.OnFileLoaded());

        guard.OnStartFile(2);
        Assert.True(guard.OnFileLoaded());
        Assert.True(guard.AcceptsPositionReads);
    }

    [Fact]
    public void Stop_ThenOldEndFileStop_Applied_NoStateChange()
    {
        var guard = StartAndLoad(entryId: 7);
        guard.OnStopRequested();

        Assert.False(guard.AwaitingStart);
        Assert.False(guard.Loaded);
        Assert.Equal(EndFileAction.Apply, guard.ClassifyEndFile(entryId: 7, reason: 2));
    }

    [Fact]
    public void NativeEventStructLayout_MatchesMpvClientHeaderV040()
    {
        var (startFileSize, endFileSize, entryIdOffset) = FileTransitionGuard.GetNativeEventStructLayout();

        Assert.Equal(8, startFileSize);
        Assert.Equal(32, endFileSize);
        Assert.Equal(8, entryIdOffset);
    }

    private static FileTransitionGuard StartAndLoad(long entryId)
    {
        var guard = new FileTransitionGuard();
        guard.OnOpenRequested();
        guard.OnStartFile(entryId);
        Assert.True(guard.OnFileLoaded());
        return guard;
    }
}
