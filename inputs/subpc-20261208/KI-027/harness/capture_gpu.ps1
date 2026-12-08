# SEC-HEVC-01 GPU/VRAM sampler. ASCII only (Windows PowerShell 5.1).
# Starts AFTER the player PID exists. Resolves pid-scoped instance paths every 1s.
# Does not pass GPU Engine(*) / GPU Process Memory(*) wildcards to typeperf at start.
# Missing instances are written as UNRECEIVED (never 0, never invented).
# Usage: powershell.exe -NoProfile -File capture_gpu.ps1 -PlayerPid <pid> -OutCsv gpu_pid.csv -StopFile gpu_stop.flag -LogFile gpu_pid.log
param(
    [Parameter(Mandatory = $true)][int]$PlayerPid,
    [Parameter(Mandatory = $true)][string]$OutCsv,
    [Parameter(Mandatory = $true)][string]$StopFile,
    [string]$LogFile = '',
    [int]$MaxSecs = 1200
)
$ErrorActionPreference = 'Continue'
. "$PSScriptRoot\lib.ps1"
$ErrorActionPreference = 'Continue'
function GLog([string]$t) {
    $line = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff') $t"
    if ($LogFile) { [IO.File]::AppendAllText($LogFile, $line + "`n", (New-Object Text.UTF8Encoding $false)) }
    Write-Output $line
}
function CsvCell([string]$s) {
    if ($null -eq $s) { return 'UNRECEIVED' }
    if ($s -match '[",\r\n]') { return '"' + ($s -replace '"', '""') + '"' }
    return $s
}
function Find-SetName([string]$en) {
    $loc = Get-LocalizedName $en
    foreach ($cand in @($loc, $en)) {
        if (-not $cand) { continue }
        try { $null = Get-Counter -ListSet $cand -ErrorAction Stop; return $cand } catch { }
    }
    return $null
}
function Select-CounterPaths([string]$setName, [string]$counterName, [string]$instRe) {
    $out = @()
    if (-not $setName -or -not $counterName) { return $out }
    try { $ls = Get-Counter -ListSet $setName -ErrorAction Stop } catch { return $out }
    $objEsc = [regex]::Escape($setName)
    $ctrEsc = [regex]::Escape($counterName)
    $pat = '\\' + $objEsc + '\(([^)]*)\)\\' + $ctrEsc + '$'
    foreach ($p in @($ls.PathsWithInstances)) {
        $m = [regex]::Match($p, $pat)
        if (-not $m.Success) { continue }
        if ($m.Groups[1].Value -match $instRe) { $out += $p }
    }
    return $out
}
function Sum-Samples($samples, [string[]]$paths) {
    if (-not $paths -or $paths.Count -eq 0) { return $null }
    if (-not $samples) { return $null }
    $want = @{}
    foreach ($p in $paths) { $want[$p.ToLowerInvariant()] = $true }
    $sum = 0.0; $n = 0
    foreach ($s in @($samples)) {
        $key = $s.Path
        if (-not $key) { continue }
        $lk = $key.ToLowerInvariant()
        $hit = $false
        if ($want.ContainsKey($lk)) { $hit = $true }
        else {
            foreach ($p in $paths) {
                # CounterSamples.Path is often \\host\Object(instance)\Counter
                if ($lk.EndsWith($p.ToLowerInvariant())) { $hit = $true; break }
                $instEnd = $p
                $ix = $p.IndexOf('\', 1)
                if ($ix -ge 0 -and $lk.EndsWith($p.Substring($ix).ToLowerInvariant())) { $hit = $true; break }
            }
        }
        if (-not $hit) { continue }
        try { $sum += [double]$s.CookedValue; $n++ } catch { }
    }
    if ($n -eq 0) { return $null }
    return $sum
}
function Format-Adapter($samples, [string[]]$paths) {
    if (-not $paths -or $paths.Count -eq 0) { return 'UNRECEIVED' }
    if (-not $samples) { return 'UNRECEIVED' }
    $parts = @()
    foreach ($p in $paths) {
        $inst = $null
        $m = [regex]::Match($p, '\(([^)]*)\)\\')
        if ($m.Success) { $inst = $m.Groups[1].Value } else { $inst = $p }
        $val = $null
        foreach ($s in @($samples)) {
            $lk = $s.Path.ToLowerInvariant()
            $need = $p.ToLowerInvariant()
            $ok = $false
            if ($lk -eq $need -or $lk.EndsWith($need)) { $ok = $true }
            else {
                $ix = $p.IndexOf('\', 1)
                if ($ix -ge 0 -and $lk.EndsWith($p.Substring($ix).ToLowerInvariant())) { $ok = $true }
            }
            if ($ok) { try { $val = [double]$s.CookedValue } catch { $val = $null }; break }
        }
        if ($null -eq $val) { $parts += ($inst + '=UNRECEIVED') } else { $parts += ($inst + '=' + $val.ToString([Globalization.CultureInfo]::InvariantCulture)) }
    }
    return ($parts -join ';')
}

$pidRe = [regex]::Escape(('pid_' + $PlayerPid + '_'))
$engSet = Find-SetName 'GPU Engine'
$memSet = Find-SetName 'GPU Process Memory'
$adpSet = Find-SetName 'GPU Adapter Memory'
$utilName = Get-LocalizedName 'Utilization Percentage'
$dedName = Get-LocalizedName 'Dedicated Usage'
$shaName = Get-LocalizedName 'Shared Usage'
GLog "START player_pid=$PlayerPid engSet=$engSet memSet=$memSet adpSet=$adpSet util=$utilName ded=$dedName shared=$shaName"
if (-not $engSet) { GLog 'LISTSET GPU Engine = UNRECEIVED' }
if (-not $memSet) { GLog 'LISTSET GPU Process Memory = UNRECEIVED' }
if (-not $adpSet) { GLog 'LISTSET GPU Adapter Memory = UNRECEIVED' }

$header = 'Timestamp,Util3D,UtilVideoDecode,DedicatedBytes,SharedBytes,AdapterDedicated,Paths3D,PathsVideoDecode,PathsDedicated,PathsShared,PathsAdapter,Note'
[IO.File]::WriteAllText($OutCsv, $header + "`n", (New-Object Text.UTF8Encoding $false))
$pathSnap = [IO.Path]::ChangeExtension($OutCsv, '.last_paths.txt')
$t0 = Get-Date
$row = 0
$lastEnum = [datetime]::MinValue
$p3d = @(); $pVd = @(); $pDed = @(); $pSha = @(); $pAdp = @()
while ($true) {
    if (Test-Path $StopFile) { GLog "STOP_FILE row=$row"; break }
    if (((Get-Date) - $t0).TotalSeconds -ge $MaxSecs) { GLog "STOP_MAXSECS row=$row"; break }
    # Re-resolve instances at least every 5s, and immediately if 3D/VideoDecode/Dedicated still missing.
    $needEnum = ((Get-Date) - $lastEnum).TotalSeconds -ge 30
    if ($needEnum) {
        $p3d = @(Select-CounterPaths $engSet $utilName ($pidRe + '.*engtype_3D$'))
        $pVd = @(Select-CounterPaths $engSet $utilName ($pidRe + '.*engtype_VideoDecode$'))
        $pDed = @(Select-CounterPaths $memSet $dedName $pidRe)
        $pSha = @(Select-CounterPaths $memSet $shaName $pidRe)
        $pAdp = @(Select-CounterPaths $adpSet $dedName '.')
        $lastEnum = Get-Date
        GLog ("enum 3D=" + $p3d.Count + " VD=" + $pVd.Count + " Ded=" + $pDed.Count + " Sha=" + $pSha.Count + " Adp=" + $pAdp.Count)
    }
    $all = @()
    foreach ($g in @($p3d, $pVd, $pDed, $pSha, $pAdp)) { if ($g) { $all += $g } }
    $samples = $null
    $note = ''
    if ($all.Count -gt 0) {
        try {
            $set = Get-Counter -Counter $all -SampleInterval 1 -MaxSamples 2 -ErrorAction Stop
            $samples = @( @($set) | Select-Object -Last 1 | ForEach-Object { $_.CounterSamples } )
        } catch {
            $note = 'Get-Counter error: ' + $_.Exception.Message
            GLog $note
            Start-Sleep -Seconds 1
        }
    } else {
        $note = 'no resolved instance paths this tick'
        Start-Sleep -Seconds 1
    }
    $ts = Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff'
    $u3 = Sum-Samples $samples $p3d
    $uV = Sum-Samples $samples $pVd
    $dB = Sum-Samples $samples $pDed
    $sB = Sum-Samples $samples $pSha
    $c3 = if ($null -eq $u3) { 'UNRECEIVED' } else { $u3.ToString([Globalization.CultureInfo]::InvariantCulture) }
    $cV = if ($null -eq $uV) { 'UNRECEIVED' } else { $uV.ToString([Globalization.CultureInfo]::InvariantCulture) }
    $cD = if ($null -eq $dB) { 'UNRECEIVED' } else { $dB.ToString([Globalization.CultureInfo]::InvariantCulture) }
    $cS = if ($null -eq $sB) { 'UNRECEIVED' } else { $sB.ToString([Globalization.CultureInfo]::InvariantCulture) }
    $cA = Format-Adapter $samples $pAdp
    $line = (CsvCell $ts) + ',' + (CsvCell $c3) + ',' + (CsvCell $cV) + ',' + (CsvCell $cD) + ',' + (CsvCell $cS) + ',' + (CsvCell $cA) + ',' + (CsvCell ($p3d.Count.ToString() + ':' + ($p3d -join '|'))) + ',' + (CsvCell ($pVd.Count.ToString() + ':' + ($pVd -join '|'))) + ',' + (CsvCell ($pDed.Count.ToString() + ':' + ($pDed -join '|'))) + ',' + (CsvCell ($pSha.Count.ToString() + ':' + ($pSha -join '|'))) + ',' + (CsvCell ($pAdp.Count.ToString() + ':' + ($pAdp -join '|'))) + ',' + (CsvCell $note)
    [IO.File]::AppendAllText($OutCsv, $line + "`n", (New-Object Text.UTF8Encoding $false))
    $snap = @("tick=$ts pid=$PlayerPid", "3D=$($p3d.Count)", ($p3d -join "`n"), "VideoDecode=$($pVd.Count)", ($pVd -join "`n"), "Dedicated=$($pDed.Count)", ($pDed -join "`n"), "Shared=$($pSha.Count)", ($pSha -join "`n"), "Adapter=$($pAdp.Count)", ($pAdp -join "`n"), "note=$note")
    [IO.File]::WriteAllLines($pathSnap, $snap, (New-Object Text.UTF8Encoding $false))
    $row++
    if (($row % 10) -eq 0) { GLog "tick=$row 3D=$($p3d.Count) VD=$($pVd.Count) Ded=$($pDed.Count) Sha=$($pSha.Count) Adp=$($pAdp.Count) u3=$c3 uV=$cV" }
}
GLog "END rows=$row"
