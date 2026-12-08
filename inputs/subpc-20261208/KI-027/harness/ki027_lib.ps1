# KI-027 harness constants (KI027-HARN-01, plan KI-027-REMEASURE-PLAN-v0.1-r1). ASCII only (Windows PowerShell 5.1).
# Dot-source AFTER lib.ps1:  . "$PSScriptRoot\lib.ps1"; . "$PSScriptRoot\ki027_lib.ps1"
# Defines the KI-027 clip set, the condition matrix (r1 4.3 + K1-N), canonical seed contents and the B build file list (r1 appendix A).
# Nothing here writes files. Root rules (r1 Q10): every KI-027 call passes -Root explicitly; the leaf name must be KI-027.
$Script:Ki027RootLeaf = 'KI-027'
$Script:Ki027Build = 'B'
# r1 4.1 / Q3: the 4K AV1 landscape clip and the 1080p60 control clip are generated on the box AFTER r1 PASS (not generated yet).
# File names are fixed here; their SHA-256 is UNVERIFIED until clip generation (media/ entries of KI027-EXPECTED-SHA.txt).
$Script:Ki027MediaFile = @{
    'AV1L4K60'   = 'KI027_av1_3840x2160_60_8bit_grad.mkv'
    'CTL1080P60' = 'KI027_ctl_1920x1080_60_8bit.mkv'
}
# r1 4.1 window-bounds.json (BoundsDto Left, Top, Width, Height, State)
$Script:Ki027Window = @{
    'Maximized' = '{"Left":0,"Top":0,"Width":1280,"Height":720,"State":"Maximized"}'
    'Normal'    = '{"Left":100,"Top":100,"Width":960,"Height":600,"State":"Normal"}'
}
$Script:Ki027GpuPrefsHP = '{"gpuPreference":"HighPerformance"}'
# Seek scripts (harness\): no seek / no pause (comment only, r1 4.1, U-03) and the KP counter-rule script (r1 4.3).
$Script:Ki027SeekNone = 'ki027_noseek.txt'
$Script:Ki027SeekKP = 'ki027_kp.txt'
# Seed file names allowed in a seed dir (r1 7.2 seed\). volume-prefs.json is written by the runner, never seeded.
$Script:Ki027SeedNames = @('gpu-prefs.json', 'diag-mpv.txt', 'window-bounds.json')
# Policy keys (gpu-policy-*) are not diag_opts / G2 keys (r1 2.2) and are never seeded: BLOCKED in ki027_run.ps1 and ki027_aggregate.py.
$Script:Ki027PolicyKeyPrefix = 'gpu-policy-'
# Condition matrix: r1 4.3 table + K1-N (lead decision 2026-11-25: default config, Normal window, for r1 8 Close condition).
# Diag = ordered key=value list written to diag-mpv.txt ('' = no diag file). Adapter = expected gpu_device prefix (G3, '' = record only).
# Cscale = expected render_path cscale= (G4, '' = record only). Runs = runs per condition.
$Script:Ki027Conditions = [ordered]@{
    'K0'   = @{ Phase = 'P0'; Clip = 'CTL1080P60'; Gpu = ''; Diag = @(); Window = 'Maximized'; Adapter = ''; Cscale = ''; Runs = 3; Seek = 'none'; Purpose = 'environment control' }
    'KP'   = @{ Phase = 'P0'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @(); Window = 'Normal'; Adapter = ''; Cscale = ''; Runs = 1; Seek = 'kp'; Purpose = 'counter rule check (not judged)' }
    'K1'   = @{ Phase = 'P1'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @(); Window = 'Maximized'; Adapter = ''; Cscale = ''; Runs = 3; Seek = 'none'; Purpose = 'product default + default adapter' }
    'K1-N' = @{ Phase = 'P1'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @(); Window = 'Normal'; Adapter = ''; Cscale = ''; Runs = 3; Seek = 'none'; Purpose = 'product default, Normal window (r1 8 Close)' }
    'K2'   = @{ Phase = 'P1'; Clip = 'AV1L4K60'; Gpu = 'HP'; Diag = @(); Window = 'Maximized'; Adapter = ''; Cscale = ''; Runs = 3; Seek = 'none'; Purpose = 'H2 HighPerformance policy' }
    'K3'   = @{ Phase = 'P2'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @('d3d11-adapter=Intel', 'cscale=lanczos'); Window = 'Maximized'; Adapter = 'Intel'; Cscale = 'lanczos'; Runs = 3; Seek = 'none'; Purpose = 'H1 Intel + lanczos' }
    'K4'   = @{ Phase = 'P2'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @('d3d11-adapter=Intel', 'cscale=bilinear'); Window = 'Maximized'; Adapter = 'Intel'; Cscale = 'bilinear'; Runs = 3; Seek = 'none'; Purpose = 'H1 Intel + bilinear' }
    'K5'   = @{ Phase = 'P2'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @('d3d11-adapter=Intel'); Window = 'Normal'; Adapter = 'Intel'; Cscale = 'bilinear'; Runs = 3; Seek = 'none'; Purpose = 'A5-b effect (Intel, policy as is)' }
    'K6'   = @{ Phase = 'P3'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @('d3d11-adapter=NVIDIA', 'cscale=lanczos'); Window = 'Maximized'; Adapter = 'NVIDIA'; Cscale = 'lanczos'; Runs = 3; Seek = 'none'; Purpose = 'H3 cross adapter, dither default' }
    'K7'   = @{ Phase = 'P3'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @('d3d11-adapter=NVIDIA', 'cscale=lanczos', 'dither-depth=8'); Window = 'Maximized'; Adapter = 'NVIDIA'; Cscale = 'lanczos'; Runs = 3; Seek = 'none'; Purpose = 'H3 dither 8' }
    'K8'   = @{ Phase = 'P3'; Clip = 'AV1L4K60'; Gpu = ''; Diag = @('d3d11-adapter=NVIDIA', 'cscale=lanczos', 'dither-depth=no'); Window = 'Maximized'; Adapter = 'NVIDIA'; Cscale = 'lanczos'; Runs = 3; Seek = 'none'; Purpose = 'H3 dither off' }
}
$Script:Ki027PhaseOrder = @('P0', 'P1', 'P2', 'P3')
# run_matrix.ps1 "clip" token = <condition>-<clip>; result dirs are <condition>-<clip>_B_run<r>_try<t> (r1 7.1).
function Get-Ki027Token([string]$cond) { return ('{0}-{1}' -f $cond, $Script:Ki027Conditions[$cond].Clip) }
function Resolve-Ki027Token([string]$token) {
    foreach ($c in $Script:Ki027Conditions.Keys) { if ((Get-Ki027Token $c) -ceq $token) { return $c } }
    return $null
}
# Canonical seed contents of a condition: hashtable name -> exact text (LF, no BOM).
function Get-Ki027SeedSpec([string]$cond) {
    $d = $Script:Ki027Conditions[$cond]
    $h = [ordered]@{}
    if ($d.Gpu -eq 'HP') { $h['gpu-prefs.json'] = $Script:Ki027GpuPrefsHP }
    foreach ($x in @($d.Diag)) { if ($x.Split('=')[0].Trim().ToLowerInvariant().StartsWith($Script:Ki027PolicyKeyPrefix)) { throw "condition $cond carries a policy key ($x): not a G2 key" } }
    if (@($d.Diag).Count -gt 0) { $h['diag-mpv.txt'] = ((@($d.Diag) -join "`n") + "`n") }
    $h['window-bounds.json'] = $Script:Ki027Window[$d.Window]
    return $h
}
# True if the path or any parent is a reparse point (symlink, junction, mount point). Works on PS 5.1 and pwsh 7.
function Test-Ki027Reparse([string]$path) {
    $p = $path
    while ($p) {
        if (Test-Path -LiteralPath $p) {
            $i = Get-Item -LiteralPath $p -Force
            if (($i.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { return $true }
            if ($i.PSObject.Properties['LinkType'] -and $i.LinkType) { return $true }
        }
        $q = Split-Path -Parent $p
        if (-not $q -or $q -eq $p) { break }
        $p = $q
    }
    return $false
}
# Root check (r1 Q10): explicit, existing, leaf KI-027, no Desktop segment, not a reparse point. Returns '' if OK, else the reason.
function Test-Ki027Root([string]$root) {
    if (-not $root) { return 'Root not given (-Root is required for KI-027)' }
    if ($root -match '(^|[\\/])Desktop([\\/]|$)') { return "Root contains a Desktop path segment: $root" }
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { return "Root does not exist: $root" }
    if ((Split-Path -Leaf $root.TrimEnd('\', '/')) -cne $Script:Ki027RootLeaf) { return "Root leaf is not $($Script:Ki027RootLeaf): $root" }
    if (Test-Ki027Reparse $root) { return "Root (or a parent) is a reparse point: $root" }
    return ''
}
# Release (R/) zip: r1 Q8. Only verified and kept as a zip under R\ (L10); extracted only by ki027_visual.ps1 after post.
$Script:Ki027ReleaseZipName = 'dmp-BLD-20261111-PHASEA-SECHEVC01-004-0dd719d.zip'
$Script:Ki027ReleaseZipSha = 'b7899881d8f1f8b934e097065ad95785af76681300670c20756b89a049eeb6f5'
# B (DIAG) build: r1 Q2 / appendix A. 32 files, relative to B\x (forward slashes).
$Script:Ki027BFiles = [ordered]@{
    'DesktopMediaPlayer.Contracts.dll' = 'e237e81b0194c69fcd767130e0fb3c91ebebceb84edd054de0cf3039f6f574a3'
    'DesktopMediaPlayer.Contracts.pdb' = 'fdf336b8e317eb9c2a9802707bc0a74316583927cb0f9b3d3d09192e4873e056'
    'DesktopMediaPlayer.Engine.Mpv.dll' = 'a404a5d08a66b9756cc7d7165d5a071c68af463f53ccde75071d263c07afbe61'
    'DesktopMediaPlayer.Engine.Mpv.pdb' = '15406504f2839ee462b6496a23fad99739d998a33182ce54dc7d354d3d262fd5'
    'DesktopMediaPlayer.Platform.dll' = 'f0e3461c500fa7331ac4b24fba3249cd14e105c9d31a11fa7578c0719723e15f'
    'DesktopMediaPlayer.Platform.pdb' = '1c5eac0cbafba4002539158f83fd8e0de5c2c54ed21639f588d78bf1733d419c'
    'DesktopMediaPlayer.Playback.dll' = 'face0e31618d9c4b2bc0fc876d522d82d3f50e04732a2a565a7ffac8d52db04a'
    'DesktopMediaPlayer.Playback.pdb' = '53561edd5c1a09d55977312e157c08dc859c01da84e72442e8d42a1b9fba9b8c'
    'DesktopMediaPlayer.Shell.deps.json' = '09d0df3d80cbab9e9fb3fae659615036f1e966da67cfdfafe83b67f6e98b2a9a'
    'DesktopMediaPlayer.Shell.dll' = '454df75dc8820bf9fcbae3348eda4666762b55ca559eae38e6fa2b5c4666f050'
    'DesktopMediaPlayer.Shell.exe' = '613f5b754273289b4be95a156f5a2d414e0931d93d05730f06037249b407304b'
    'DesktopMediaPlayer.Shell.pdb' = '749d5e166b478fab2bb9fc70e1be2af2c3b01c84695593289e516434ab3d4230'
    'DesktopMediaPlayer.Shell.runtimeconfig.json' = '30d0dc491056efaaa5e3816f68a688b28e32ff6ca4d3bc85c148c1708d23a453'
    'native/win-x64/avcodec-61.dll' = '3d8ea3716b7edf9c8bd9ac6abe4fd34c966407dcebf57647e65068f88e954cf0'
    'native/win-x64/avfilter-10.dll' = '7308f9b0e60b2535d54023a14c18982dc55b2932e5067d382bb1f3bc73ea9515'
    'native/win-x64/avformat-61.dll' = 'e8846adcef16573d95fcba33906a2a0520548090cf2eaa36f72923d9c4049b22'
    'native/win-x64/avutil-59.dll' = 'c46986adf99d637880c1eda38babee8b7319c26091081b45b06494f3fca7efe1'
    'native/win-x64/libSPIRV-Tools-shared.dll' = '64515c6e324d6842fa2fcc82148ea7c5285cdffd8e6c7bded11ae7be66009e67'
    'native/win-x64/libass-9.dll' = 'd2532b3f77e134d83c3b1da280f46b9b7dc8e91490664072234d1e04415a7c0b'
    'native/win-x64/libfreetype-6.dll' = '7d6fa1f11ec7fa1f10e9aa3045c7ca0f105384aacfa7fea013e7be92372e0ddc'
    'native/win-x64/libfribidi-0.dll' = '28858efac562b2edb8061525365f30b7bbe7c7b68244038dfc2fce768c3c384e'
    'native/win-x64/libgcc_s_seh-1.dll' = '172cfdc9d83703ec0a0ca2cee08f6cf2a166b801717ee51a56b3a63b36bc2f83'
    'native/win-x64/libharfbuzz-0.dll' = '24c8734d7f0bacaf544e9ef9aec1b41ee0172be9574addf9b2f32f1313904327'
    'native/win-x64/libmpv-2.dll' = 'ef8cbb703f38a4198c5c313c34a0c5a34c834e62886826f30d15b8dfb10748f6'
    'native/win-x64/libplacebo-349.dll' = 'bb836a66fbf23d0fdfc499c06860eeb7c775e3ed7f3fdc164f484dc1555ca13a'
    'native/win-x64/libshaderc_shared.dll' = '1d4445e3564d033e69ff0777b356a5eca090df5f3dbe35a3de611e49ef524ad3'
    'native/win-x64/libspirv-cross-c-shared.dll' = 'fc46049acaacc75a2d2aef54372d770982cc2a1bef0860a02ebd4546849da957'
    'native/win-x64/libstdc++-6.dll' = '5fe5d4d8f6636eb6f2dc55be99dc5dc8a6c40db1abdf592e84480d1e6985abd0'
    'native/win-x64/libwinpthread-1.dll' = 'fc3cd567190f3f24e8201c2e1602f7d1f1e583a572efb7dbd8746d7928538e94'
    'native/win-x64/swresample-5.dll' = 'be4366ca1ebaabc214680e2c5a2e894678eb01abd48e85dd0c120bc52e550005'
    'native/win-x64/swscale-8.dll' = 'b6411ecca7e5a9ad5519a15d209e20c0db3b650f39e7fc9bdc853fb37dce3698'
    'native/win-x64/zlib1.dll' = 'b76a6ab53784d28090b6d36cb22c61befecd8e60ab86532cc97eceebb74c009d'
}
