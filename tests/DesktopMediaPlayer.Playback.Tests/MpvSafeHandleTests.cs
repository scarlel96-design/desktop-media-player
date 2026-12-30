using DesktopMediaPlayer.Engine.Mpv.Native;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class MpvSafeHandleTests
{
    [Fact]
    public void Dispose_CallsReleaseExactlyOnce_EvenWhenCalledTwice()
    {
        var calls = 0;
        nint releasedHandle = nint.Zero;
        var handle = MpvSafeHandle.CreateForTesting(new nint(0x1234), h =>
        {
            calls++;
            releasedHandle = h;
        });

        Assert.False(handle.IsInvalid);
        Assert.False(handle.IsClosed);

        handle.Dispose();
        handle.Dispose();

        Assert.True(handle.IsClosed);
        Assert.Equal(1, calls);
        Assert.Equal(new nint(0x1234), releasedHandle);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidHandle_DoesNotInvokeReleaseOnDispose(long raw)
    {
        var calls = 0;
        var handle = MpvSafeHandle.CreateForTesting(new nint(raw), _ => calls++);

        Assert.True(handle.IsInvalid);
        handle.Dispose();

        Assert.Equal(0, calls);
    }

    [Fact]
    public void DangerousAddRef_DefersReleaseUntilDangerousRelease()
    {
        var calls = 0;
        var handle = MpvSafeHandle.CreateForTesting(new nint(0x5678), _ => calls++);

        var addedRef = false;
        handle.DangerousAddRef(ref addedRef);
        Assert.True(addedRef);

        handle.Dispose();
        Assert.Equal(0, calls);

        handle.DangerousRelease();
        Assert.Equal(1, calls);
        Assert.True(handle.IsClosed);
    }

    [Fact]
    public void DangerousAddRef_AfterDispose_ThrowsObjectDisposedException()
    {
        var handle = MpvSafeHandle.CreateForTesting(new nint(0x9ABC), _ => { });
        handle.Dispose();

        var addedRef = false;
        Assert.Throws<ObjectDisposedException>(() => handle.DangerousAddRef(ref addedRef));
        Assert.False(addedRef);
    }

    [Fact]
    public void SetHandleAsInvalid_ThenDispose_NeverInvokesRelease()
    {
        // P1-3-F1: after a Join timeout the handle is abandoned while the native thread may still run.
        var calls = 0;
        var handle = MpvSafeHandle.CreateForTesting(new nint(0x1357), _ => calls++);

        handle.SetHandleAsInvalid();
        handle.Dispose();

        Assert.Equal(0, calls);
        Assert.True(handle.IsClosed);
    }

    [Fact]
    public void ReleaseHandle_SwallowsExceptions_AndDoesNotThrowFromDispose()
    {
        var calls = 0;
        var handle = MpvSafeHandle.CreateForTesting(new nint(0x4242), _ =>
        {
            calls++;
            throw new InvalidOperationException("simulated native teardown failure");
        });

        var ex = Record.Exception(() => handle.Dispose());

        Assert.Null(ex);
        Assert.Equal(1, calls);
        Assert.True(handle.IsClosed);
    }
}
