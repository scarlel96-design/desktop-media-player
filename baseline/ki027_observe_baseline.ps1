<#
.SYNOPSIS
  KI-027 observed ffmpeg_baseline collector (r7). Observes the source zip and 7 native DLLs under -Root
  and writes an observed JSON. It never reads the expected-value file and never writes a manifest.
.DESCRIPTION
  Works on Windows PowerShell 5.1 and PowerShell 7.
  -Root    : folder that contains KI-027\ (e.g. <dmp-test>). Or environment variable KI027_ROOT.
  -OutFile : output observed JSON path. Must not exist (no overwrite).
  Exit codes: 0 observed JSON written / 2 usage or output already exists / 3 required file missing or ambiguous.
  Output: observed_at, host_sha256 (SHA-256 of host name; the host name itself is not written),
          source="observed", files[] = {role, name, rel_path (relative to -Root), sha256, versioninfo{...}}.
  File names are fixed in this script (same list as baseline/ffmpeg-baseline-expected.json dll_sha256 keys).
#>
[CmdletBinding()]
param(
  [string]$Root = $env:KI027_ROOT,
  [string]$OutFile
)
$ErrorActionPreference = 'Stop'

function Fail([string]$msg, [int]$code) {
  Write-Output ("OBSERVE_RESULT=FAIL REASON={0}" -f $msg)
  exit $code
}

if ([string]::IsNullOrWhiteSpace($Root)) { Fail 'ROOT_NOT_GIVEN(-Root or KI027_ROOT)' 2 }
if ([string]::IsNullOrWhiteSpace($OutFile)) { Fail 'OUTFILE_NOT_GIVEN(-OutFile)' 2 }
if (-not (Test-Path -LiteralPath $Root -PathType Container)) { Fail 'ROOT_NOT_FOUND' 2 }
if (Test-Path -LiteralPath $OutFile) { Fail 'OUTFILE_EXISTS(no overwrite)' 2 }

$RootFull = (Resolve-Path -LiteralPath $Root).ProviderPath.TrimEnd('\', '/')

# Fixed name list (do not read from the expected file)
$ZipRel = 'KI-027\B\dmp-BLD-20261111-PHASEA-SECHEVC01-004-DIAG-0dd719d.zip'
$DllDirRel = 'KI-027\B\x\native\win-x64'
$DllNames = @('avcodec-61.dll', 'avfilter-10.dll', 'avformat-61.dll', 'avutil-59.dll', 'swresample-5.dll', 'swscale-8.dll', 'libmpv-2.dll')

$targets = @()
$targets += [pscustomobject]@{ role = 'zip'; name = [System.IO.Path]::GetFileName($ZipRel); rel = $ZipRel }
foreach ($d in $DllNames) {
  $targets += [pscustomobject]@{ role = 'dll'; name = $d; rel = ($DllDirRel + '\' + $d) }
}

$missing = @()
foreach ($t in $targets) {
  $p = Join-Path $RootFull $t.rel
  if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { $missing += $t.rel }
}
if ($missing.Count -gt 0) {
  foreach ($m in $missing) { Write-Output ("OBSERVE_MISSING={0}" -f $m) }
  Fail ("FILES_MISSING({0})" -f $missing.Count) 3
}

function Get-Sha256Hex([string]$path) {
  $h = Get-FileHash -LiteralPath $path -Algorithm SHA256
  return $h.Hash.ToLowerInvariant()
}

$files = @()
foreach ($t in $targets) {
  $p = Join-Path $RootFull $t.rel
  $vi = $null
  if ($t.role -eq 'dll') {
    $v = (Get-Item -LiteralPath $p).VersionInfo
    $vi = [ordered]@{
      FileVersion      = [string]$v.FileVersion
      ProductVersion   = [string]$v.ProductVersion
      FileDescription  = [string]$v.FileDescription
      OriginalFilename = [string]$v.OriginalFilename
    }
  }
  $files += [ordered]@{
    role        = $t.role
    name        = $t.name
    rel_path    = $t.rel
    sha256      = (Get-Sha256Hex $p)
    versioninfo = $vi
  }
}

$hostName = [string][System.Environment]::MachineName
$sha = [System.Security.Cryptography.SHA256]::Create()
try {
  $hb = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($hostName))
} finally { $sha.Dispose() }
$hostHash = (($hb | ForEach-Object { $_.ToString('x2') }) -join '')

$doc = [ordered]@{
  schema      = 'ki027-observed-baseline/1'
  observed_at = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz')
  host_sha256 = $hostHash
  source      = 'observed'
  files       = $files
}
$json = $doc | ConvertTo-Json -Depth 6
$outDir = Split-Path -Parent $OutFile
if ($outDir -and -not (Test-Path -LiteralPath $outDir -PathType Container)) { New-Item -ItemType Directory -Path $outDir | Out-Null }
[System.IO.File]::WriteAllText($OutFile, $json, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("OBSERVE_RESULT=OK FILES={0}" -f $files.Count)
exit 0
