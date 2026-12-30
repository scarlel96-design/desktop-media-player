using System.Reflection;
using System.Runtime.InteropServices;

// P0-F1: defense in depth — restrict this assembly's default P/Invoke search to safe directories
// (application directory + System32). libmpv-2 itself is resolved only by MpvNative.Resolve.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]

namespace DesktopMediaPlayer.Engine.Mpv.Native;

/// <summary>Sanitized libmpv candidate entry for safe loading and logging (A5).</summary>
public readonly record struct MpvLibraryCandidate(string Path, string SanitizedLabel);

/// <summary>
/// A5: deterministic libmpv-2.dll search policy.
/// - DMP_LIBMPV_PATH is allowed in Release for LGPL dynamic replacement, with strict validation
///   (local drive-root absolute path on Windows, Unix rooted path on Linux, no UNC/NT device
///   paths, no NTFS ADS ':', no control characters, no '..' traversal, '.dll' extension, existing file).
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

        // P0-F2: platform-neutral string checks run before any OS-dependent path API.
        var isWindows = OperatingSystem.IsWindows();
        var shapeRejection = CheckDangerousPathShape(trimmed);
        if (shapeRejection is not null)
        {
            rejectionReason = shapeRejection;
            return false;
        }

        // A Windows drive-root string validated on a non-Windows host (Linux test runs) is accepted by
        // the platform-neutral shape check; OS path APIs would treat it as relative there.
        var foreignDriveRoot = !isWindows && IsLocalDriveRoot(trimmed);

        if (HasRelativeTraversal(trimmed))
        {
            rejectionReason = "relative_traversal";
            return false;
        }

        // Root requirement runs after the '..' check so "..\x.dll" keeps reason relative_traversal.
        var rootRejection = CheckRootShape(trimmed, isWindows);
        if (rootRejection is not null)
        {
            rejectionReason = rootRejection;
            return false;
        }

        if (!foreignDriveRoot && !Path.IsPathFullyQualified(trimmed))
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
            fullPath = foreignDriveRoot ? trimmed : Path.GetFullPath(trimmed);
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

    /// <summary>
    /// P0-F2: rejects UNC (<c>\\server\share</c>, <c>//server/...</c>), NT device / extended-length
    /// (<c>\\?\</c>, <c>\\.\</c>, <c>//?/</c>, <c>//./</c>), NTFS ADS (any ':' that is not the drive
    /// separator), control characters, and drive-relative forms (<c>C:relative.dll</c>).
    /// Windows: only local drive roots <c>[A-Za-z]:\</c> / <c>[A-Za-z]:/</c>.
    /// Unix: only rooted paths starting with a single '/'. Returns the rejection reason or null.
    /// </summary>
    internal static string? CheckDangerousPathShape(string path)
    {
        foreach (var c in path)
        {
            if (char.IsControl(c))
            {
                return "control_character";
            }
        }

        if (path.Length >= 2 && IsSeparator(path[0]) && IsSeparator(path[1]))
        {
            return "unc_or_device_path";
        }

        var isDriveRoot = IsLocalDriveRoot(path);
        for (var i = 0; i < path.Length; i++)
        {
            if (path[i] == ':' && !(isDriveRoot && i == 1))
            {
                return "colon_not_allowed";
            }
        }

        return null;
    }

    private static string? CheckRootShape(string path, bool isWindows)
    {
        if (isWindows)
        {
            // Reason kept as not_fully_qualified for compatibility with existing rejection-reason contract.
            return IsLocalDriveRoot(path) ? null : "not_fully_qualified";
        }

        // Linux host: a Windows drive-root string is accepted by shape (see foreignDriveRoot) so the
        // Windows-form negative tests reach the same later checks (extension, existence) as on Windows.
        return path[0] == '/' || IsLocalDriveRoot(path) ? null : "not_fully_qualified";
    }

    private static bool IsLocalDriveRoot(string path) =>
        path.Length >= 3 && IsAsciiLetter(path[0]) && path[1] == ':' && IsSeparator(path[2]);

    private static bool IsSeparator(char c) => c == '\\' || c == '/';

    private static bool IsAsciiLetter(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');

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

        var candidates = EnumerateCandidates();
        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate.Path) && NativeLibrary.TryLoad(candidate.Path, out var handle))
            {
                return handle;
            }
        }

        // P0-F1: never return nint.Zero for libmpv — that would let the CLR fall back to the
        // default OS search (app dir, CWD, System32, PATH). Throwing stops the load instead.
        throw new DllNotFoundException(BuildNotFoundMessage(candidates));
    }

    private static string BuildNotFoundMessage(IReadOnlyList<MpvLibraryCandidate> candidates)
    {
        // Sanitized labels only (no full user paths).
        var labels = candidates.Count == 0
            ? "(none)"
            : string.Join(", ", candidates.Select(static c => c.SanitizedLabel));
        return $"{MpvLibraryLocator.LibraryFileName} could not be loaded from any allowed location (candidates: {labels}). Default PATH/CWD search is disabled.";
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
