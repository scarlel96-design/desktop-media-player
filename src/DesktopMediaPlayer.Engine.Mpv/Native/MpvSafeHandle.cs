using Microsoft.Win32.SafeHandles;

namespace DesktopMediaPlayer.Engine.Mpv.Native;

/// <summary>
/// D2: SafeHandle owning a libmpv client handle (mpv_handle*).
/// ReleaseHandle is idempotent and swallows exceptions so shutdown/finalizer never throws or deadlocks.
/// </summary>
public sealed class MpvSafeHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    private readonly Action<nint>? _releaseOverride;

    private MpvSafeHandle() : base(ownsHandle: true)
    {
    }

    internal MpvSafeHandle(nint existingHandle, Action<nint>? releaseOverride = null)
        : base(ownsHandle: true)
    {
        _releaseOverride = releaseOverride;
        SetHandle(existingHandle);
    }

    /// <summary>Creates a new libmpv handle via mpv_create().</summary>
    internal static MpvSafeHandle Create()
    {
        var raw = MpvNative.mpv_create();
        return new MpvSafeHandle(raw);
    }

    /// <summary>Creates a handle with a custom release delegate for unit tests without native libmpv.</summary>
    public static MpvSafeHandle CreateForTesting(nint handle, Action<nint> releaseAction)
    {
        ArgumentNullException.ThrowIfNull(releaseAction);
        return new MpvSafeHandle(handle, releaseAction);
    }

    protected override bool ReleaseHandle()
    {
        try
        {
            if (_releaseOverride is not null)
            {
                _releaseOverride(handle);
            }
            else
            {
                MpvNative.mpv_terminate_destroy(handle);
            }

            return true;
        }
        catch
        {
            // Never throw from ReleaseHandle; holds no managed lock.
            return false;
        }
    }
}
