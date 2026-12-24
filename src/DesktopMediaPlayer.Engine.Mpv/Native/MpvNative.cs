using System.Reflection;
using System.Runtime.InteropServices;

namespace DesktopMediaPlayer.Engine.Mpv.Native;

/// <summary>Sanitized libmpv candidate entry for safe loading and logging (A5).</summary>
public readonly record struct MpvLibraryCandidate(string Path, string SanitizedLabel);

/// <summary>
/// A5: deterministic libmpv-2.dll search policy.
/// - DMP_LIBMPV_PATH is allowed in Release for LGPL dynamic replacement, with strict validation
///   (fully-qualified absolute path, no '..' traversal, '.dll' extension, existing file).
/// - App-local candidates: baseDir/native/win-x64/libmpv-2.dll then baseDir/libmpv-2.dll.
/// - Parent directory 8-level traversal is DMP_DIAG only.
/// - Default PATH/CWD fallback ("libmpv-2.dll") is removed.
/// </summary>
public static class MpvLibraryLocator
{
    public const string EnvVarName = "DMP_LIBMPV_PATH";
    public const string LibraryFileName = "libmpv-2.dll";
    public const int DevParentSearchDepth = 8;

    public static bool TryValidateEnvPath(
        string? rawEnvPath,
        Func<string, bool> fileExists,
        out string? validatedPath,
        out string? rejectionReason)
    {
        ArgumentNullException.ThrowIfNull(fileExists);
        validatedPath = null;
        rejectionReason = null;

        if (string.IsNullOrWhiteSpace(rawEnvPath))
        {
            return false;
        }

        var trimmed = rawEnvPath.Trim();
        if (HasRelativeTraversal(trimmed))
        {
            rejectionReason = "relative_traversal";
            return false;
        }

        if (!Path.IsPathFullyQualified(trimmed))
        {
            rejectionReason = "not_fully_qualified";
            return false;
        }

        if (!string.Equals(Path.GetExtension(trimmed), ".dll", StringComparison.OrdinalIgnoreCase))
        {
            rejectionReason = "not_dll_extension";
            return false;
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(trimmed);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            rejectionReason = "invalid_path";
            return false;
        }

        if (!fileExists(fullPath))
        {
            rejectionReason = "file_not_found";
            return false;
        }

        validatedPath = fullPath;
        return true;
    }

    public static IReadOnlyList<MpvLibraryCandidate> BuildCandidatePaths(
        string? envPath,
        string baseDir,
        bool includeDevParentSearch,
        Func<string, bool> fileExists)
    {
        ArgumentNullException.ThrowIfNull(fileExists);
        var candidates = new List<MpvLibraryCandidate>();

        if (TryValidateEnvPath(envPath, fileExists, out var validatedEnv, out _) && validatedEnv is not null)
        {
            candidates.Add(new MpvLibraryCandidate(
                validatedEnv,
                $"{EnvVarName}:{Path.GetFileName(validatedEnv)}"));
        }

        if (!string.IsNullOrWhiteSpace(baseDir))
        {
            candidates.Add(new MpvLibraryCandidate(
                Path.Combine(baseDir, "native", "win-x64", LibraryFileName),
                $"app:native/win-x64/{LibraryFileName}"));
            candidates.Add(new MpvLibraryCandidate(
                Path.Combine(baseDir, LibraryFileName),
                $"app:{LibraryFileName}"));

            if (includeDevParentSearch)
            {
                var trimmedBase = Path.TrimEndingDirectorySeparator(baseDir);
                var dir = Directory.GetParent(trimmedBase);
                for (var i = 0; i < DevParentSearchDepth && dir is not null; i++, dir = dir.Parent)
                {
                    candidates.Add(new MpvLibraryCandidate(
                        Path.Combine(dir.FullName, "native", "win-x64", LibraryFileName),
                        $"diag-parent-{i + 1}:native/win-x64/{LibraryFileName}"));
                }
            }
        }

        return candidates;
    }

    private static bool HasRelativeTraversal(string path)
    {
        var segments = path.Split(new[] { '\\', '/' }, StringSplitOptions.None);
        foreach (var segment in segments)
        {
            if (segment == "..")
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>libmpv client API P/Invoke (x64 cdecl).</summary>
internal static partial class MpvNative
{
    public const string DllName = "libmpv-2";

#if DMP_DIAG
    private const bool IncludeDevParentSearch = true;
#else
    private const bool IncludeDevParentSearch = false;
#endif

    static MpvNative()
    {
        NativeLibrary.SetDllImportResolver(typeof(MpvNative).Assembly, Resolve);
    }

    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        _ = assembly;
        _ = searchPath;
        if (!libraryName.Equals(DllName, StringComparison.OrdinalIgnoreCase)
            && !libraryName.Equals(MpvLibraryLocator.LibraryFileName, StringComparison.OrdinalIgnoreCase))
        {
            return nint.Zero;
        }

        foreach (var candidate in EnumerateCandidates())
        {
            if (File.Exists(candidate.Path) && NativeLibrary.TryLoad(candidate.Path, out var handle))
            {
                return handle;
            }
        }

        return nint.Zero;
    }

    private static IReadOnlyList<MpvLibraryCandidate> EnumerateCandidates()
    {
        var env = Environment.GetEnvironmentVariable(MpvLibraryLocator.EnvVarName);
        return MpvLibraryLocator.BuildCandidatePaths(
            env,
            AppContext.BaseDirectory,
            IncludeDevParentSearch,
            File.Exists);
    }

    public static bool TryProbeLibrary(out string? loadedPath, out string? error)
    {
        loadedPath = null;
        error = null;
        try
        {
            var env = Environment.GetEnvironmentVariable(MpvLibraryLocator.EnvVarName);
            _ = MpvLibraryLocator.TryValidateEnvPath(env, File.Exists, out _, out var envRejection);

            foreach (var candidate in MpvLibraryLocator.BuildCandidatePaths(
                         env,
                         AppContext.BaseDirectory,
                         IncludeDevParentSearch,
                         File.Exists))
            {
                if (!File.Exists(candidate.Path))
                {
                    continue;
                }

                if (NativeLibrary.TryLoad(candidate.Path, out var handle))
                {
                    // Never expose sensitive full user paths in logs/details.
                    loadedPath = candidate.SanitizedLabel;
                    _ = handle;
                    return true;
                }
            }

            error = envRejection is not null
                ? $"libmpv-2.dll not found ({MpvLibraryLocator.EnvVarName} rejected: {envRejection}). Place LGPL binaries under native/win-x64 or set a valid absolute .dll path in {MpvLibraryLocator.EnvVarName}."
                : $"libmpv-2.dll not found. Place LGPL binaries under native/win-x64 or set a valid absolute .dll path in {MpvLibraryLocator.EnvVarName}.";
            return false;
        }
        catch (Exception ex)
        {
            error = ex.GetType().Name;
            return false;
        }
    }

    [LibraryImport(DllName, EntryPoint = "mpv_create")]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial nint mpv_create();

    [LibraryImport(DllName, EntryPoint = "mpv_initialize")]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial int mpv_initialize(nint mpv);

    [LibraryImport(DllName, EntryPoint = "mpv_terminate_destroy")]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial void mpv_terminate_destroy(nint mpv);

    [LibraryImport(DllName, EntryPoint = "mpv_command_string", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial int mpv_command_string(nint mpv, string command);

    [LibraryImport(DllName, EntryPoint = "mpv_set_option_string", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial int mpv_set_option_string(nint mpv, string name, string data);

    [LibraryImport(DllName, EntryPoint = "mpv_set_property_string", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial int mpv_set_property_string(nint mpv, string name, string data);

    [LibraryImport(DllName, EntryPoint = "mpv_get_property_string", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial nint mpv_get_property_string(nint mpv, string name);

    [LibraryImport(DllName, EntryPoint = "mpv_free")]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial void mpv_free(nint data);

    [LibraryImport(DllName, EntryPoint = "mpv_wait_event")]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial nint mpv_wait_event(nint mpv, double timeout);

    [LibraryImport(DllName, EntryPoint = "mpv_request_log_messages", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial int mpv_request_log_messages(nint mpv, string minLevel);

    [LibraryImport(DllName, EntryPoint = "mpv_error_string")]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial nint mpv_error_string(int error);

    [LibraryImport(DllName, EntryPoint = "mpv_observe_property", StringMarshalling = StringMarshalling.Utf8)]
    [UnmanagedCallConv(CallConvs = new[] { typeof(System.Runtime.CompilerServices.CallConvCdecl) })]
    public static partial int mpv_observe_property(nint mpv, ulong replyUserdata, string name, int format);

    public static string? PtrToUtf8(nint ptr)
    {
        if (ptr == nint.Zero)
        {
            return null;
        }

        return Marshal.PtrToStringUTF8(ptr);
    }

    public static string GetErrorString(int error)
    {
        var p = mpv_error_string(error);
        return PtrToUtf8(p) ?? $"mpv_error({error})";
    }

    public static string? GetPropertyAndFree(nint mpv, string name)
    {
        var p = mpv_get_property_string(mpv, name);
        if (p == nint.Zero)
        {
            return null;
        }

        try
        {
            return Marshal.PtrToStringUTF8(p);
        }
        finally
        {
            mpv_free(p);
        }
    }
}
