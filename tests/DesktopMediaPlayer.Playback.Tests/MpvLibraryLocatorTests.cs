using DesktopMediaPlayer.Engine.Mpv.Native;
using Xunit;

namespace DesktopMediaPlayer.Playback.Tests;

public sealed class MpvLibraryLocatorTests
{
    // P0-F3: OS-neutral absolute roots so the tests behave identically on Windows and Linux.
    private static string TempRoot => Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));

    private static string Rooted(params string[] segments) => Path.Combine(new[] { TempRoot }.Concat(segments).ToArray());

    [Fact]
    public void BuildCandidatePaths_ValidAbsoluteDllEnvPath_IncludedFirstWithSanitizedLabel()
    {
        var envPath = Rooted("custom-lgpl", "secret-user-dir", "libmpv-2.dll");
        var baseDir = Rooted("apps", "dmp") + Path.DirectorySeparatorChar;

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
            Rooted("custom", "missing", "libmpv-2.dll"),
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
        var baseDir = Rooted("r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9", "app");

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
        var baseDir = Rooted("r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9", "app");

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
        // Real parent traversal: each DIAG candidate must sit above baseDir.
        for (var i = 2; i < candidates.Count; i++)
        {
            Assert.False(candidates[i].Path.StartsWith(baseDir + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void BuildCandidatePaths_InvalidEnvPath_IgnoredAndUsesAppLocalOnly()
    {
        var baseDir = Rooted("apps", "dmp");
        var traversal = Rooted("apps") + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar
            + Path.Combine("evil", "libmpv-2.dll");

        var candidates = MpvLibraryLocator.BuildCandidatePaths(
            envPath: traversal,
            baseDir: baseDir,
            includeDevParentSearch: false,
            fileExists: static _ => true);

        Assert.Equal(2, candidates.Count);
        Assert.Equal("app:native/win-x64/libmpv-2.dll", candidates[0].SanitizedLabel);
        Assert.Equal("app:libmpv-2.dll", candidates[1].SanitizedLabel);
    }

    // P0-F2: UNC / NT device / ADS / control-character / drive-relative strings are rejected on every platform.
    [Theory]
    [InlineData(@"\\server\share\libmpv-2.dll", "unc_or_device_path")]
    [InlineData("//server/share/libmpv-2.dll", "unc_or_device_path")]
    [InlineData(@"\\?\C:\libmpv-2.dll", "unc_or_device_path")]
    [InlineData(@"\\.\C:\libmpv-2.dll", "unc_or_device_path")]
    [InlineData(@"\\?\UNC\server\share\libmpv-2.dll", "unc_or_device_path")]
    [InlineData("//?/C:/libmpv-2.dll", "unc_or_device_path")]
    [InlineData(@"C:\libs\libmpv-2.dll:stream", "colon_not_allowed")]
    [InlineData(@"C:\libs\file:ads\libmpv-2.dll", "colon_not_allowed")]
    [InlineData("C:/libs/libmpv-2.dll:stream.dll", "colon_not_allowed")]
    [InlineData(@"C:\libs\libmpv-2.dll" + "\0", "control_character")]
    [InlineData("C:\\libs\\a\nb\\libmpv-2.dll", "control_character")]
    [InlineData("C:\\libs\\\tlibmpv-2.dll", "control_character")]
    [InlineData(@"C:relative.dll", "colon_not_allowed")]
    [InlineData(@"C:libs\libmpv-2.dll", "colon_not_allowed")]
    public void TryValidateEnvPath_RejectsUncDeviceAdsAndControlCharacters(string rawEnvPath, string expectedReason)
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

    [Theory]
    [InlineData(@"\\server\share\libmpv-2.dll")]
    [InlineData("//server/share/libmpv-2.dll")]
    [InlineData(@"\\?\C:\libmpv-2.dll")]
    [InlineData(@"\\.\C:\libmpv-2.dll")]
    [InlineData(@"C:\libs\libmpv-2.dll:stream")]
    [InlineData(@"C:\libs\file:ads\libmpv-2.dll")]
    public void BuildCandidatePaths_RejectedEnvPath_NeverBecomesCandidate(string rawEnvPath)
    {
        var baseDir = Rooted("apps", "dmp");

        var candidates = MpvLibraryLocator.BuildCandidatePaths(
            envPath: rawEnvPath,
            baseDir: baseDir,
            includeDevParentSearch: false,
            fileExists: static _ => true);

        Assert.Equal(2, candidates.Count);
        Assert.DoesNotContain(candidates, c => string.Equals(c.Path, rawEnvPath, StringComparison.OrdinalIgnoreCase));
        Assert.All(candidates, static c => Assert.StartsWith("app:", c.SanitizedLabel, StringComparison.Ordinal));
    }
}
