using DesktopMediaPlayer.Engine.Mpv.Native;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class MpvLibraryLocatorTests
{
    [Fact]
    public void BuildCandidatePaths_ValidAbsoluteDllEnvPath_IncludedFirstWithSanitizedLabel()
    {
        var envPath = @"C:\custom-lgpl\secret-user-dir\libmpv-2.dll";
        var baseDir = @"C:\apps\dmp\";

        var candidates = MpvLibraryLocator.BuildCandidatePaths(
            envPath,
            baseDir,
            includeDevParentSearch: false,
            fileExists: p => string.Equals(p, envPath, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(3, candidates.Count);
        Assert.Equal(envPath, candidates[0].Path);
        Assert.Equal("DMP_LIBMPV_PATH:libmpv-2.dll", candidates[0].SanitizedLabel);
        Assert.DoesNotContain("secret-user-dir", candidates[0].SanitizedLabel, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("libmpv-2.dll", "not_fully_qualified")]
    [InlineData(@".\libmpv-2.dll", "not_fully_qualified")]
    [InlineData(@"..\libmpv-2.dll", "relative_traversal")]
    [InlineData(@"C:\safe\..\evil\libmpv-2.dll", "relative_traversal")]
    [InlineData("C:/safe/../evil/libmpv-2.dll", "relative_traversal")]
    [InlineData(@"C:\safe\libmpv-2.exe", "not_dll_extension")]
    [InlineData(@"C:\safe\native", "not_dll_extension")]
    public void TryValidateEnvPath_RejectsInvalidPaths(string? rawEnvPath, string? expectedReason)
    {
        var ok = MpvLibraryLocator.TryValidateEnvPath(
            rawEnvPath,
            fileExists: static _ => true,
            out var validated,
            out var reason);

        Assert.False(ok);
        Assert.Null(validated);
        Assert.Equal(expectedReason, reason);
    }

    [Fact]
    public void TryValidateEnvPath_RejectsNonExistentDllFile()
    {
        var ok = MpvLibraryLocator.TryValidateEnvPath(
            @"C:\custom\missing\libmpv-2.dll",
            fileExists: static _ => false,
            out var validated,
            out var reason);

        Assert.False(ok);
        Assert.Null(validated);
        Assert.Equal("file_not_found", reason);
    }

    [Fact]
    public void BuildCandidatePaths_ReleaseMode_AppLocalOnly_NoParentSearch_NoBareFallback()
    {
        var baseDir = @"C:\r1\r2\r3\r4\r5\r6\r7\r8\r9\app";

        var candidates = MpvLibraryLocator.BuildCandidatePaths(
            envPath: null,
            baseDir: baseDir,
            includeDevParentSearch: false,
            fileExists: static _ => false);

        Assert.Equal(2, candidates.Count);
        Assert.Equal(Path.Combine(baseDir, "native", "win-x64", "libmpv-2.dll"), candidates[0].Path);
        Assert.Equal(Path.Combine(baseDir, "libmpv-2.dll"), candidates[1].Path);
        Assert.DoesNotContain(candidates, static c => string.Equals(c.Path, "libmpv-2.dll", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(candidates, static c => c.SanitizedLabel.StartsWith("diag-parent-", StringComparison.Ordinal));
    }

    [Fact]
    public void BuildCandidatePaths_DiagMode_Includes8ParentLevels_NoBareFallback()
    {
        var baseDir = @"C:\r1\r2\r3\r4\r5\r6\r7\r8\r9\app";

        var candidates = MpvLibraryLocator.BuildCandidatePaths(
            envPath: null,
            baseDir: baseDir,
            includeDevParentSearch: true,
            fileExists: static _ => false);

        Assert.Equal(10, candidates.Count);
        Assert.Equal("app:native/win-x64/libmpv-2.dll", candidates[0].SanitizedLabel);
        Assert.Equal("app:libmpv-2.dll", candidates[1].SanitizedLabel);
        Assert.Equal("diag-parent-1:native/win-x64/libmpv-2.dll", candidates[2].SanitizedLabel);
        Assert.Equal("diag-parent-8:native/win-x64/libmpv-2.dll", candidates[9].SanitizedLabel);
        Assert.DoesNotContain(candidates, static c => string.Equals(c.Path, "libmpv-2.dll", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BuildCandidatePaths_InvalidEnvPath_IgnoredAndUsesAppLocalOnly()
    {
        var baseDir = @"C:\apps\dmp";

        var candidates = MpvLibraryLocator.BuildCandidatePaths(
            envPath: @"C:\apps\..\evil\libmpv-2.dll",
            baseDir: baseDir,
            includeDevParentSearch: false,
            fileExists: static _ => true);

        Assert.Equal(2, candidates.Count);
        Assert.Equal("app:native/win-x64/libmpv-2.dll", candidates[0].SanitizedLabel);
        Assert.Equal("app:libmpv-2.dll", candidates[1].SanitizedLabel);
    }
}
