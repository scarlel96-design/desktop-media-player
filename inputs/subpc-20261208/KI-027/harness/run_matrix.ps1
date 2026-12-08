# Runs A,B,A,B,A,B per clip (alternating, 3 runs each) via hevc_ab_run.ps1.
# Usage: powershell.exe -NoProfile -File run_matrix.ps1 [-Clips M1,M2] [-Runs 3] [-CooldownSecs 8] [-MaxRetry 2]
# KI-034 rules (failures are never hidden):
#  - Every attempt has its own dir results\<clip>_<build>_run<r>_try<t>; the matrix never moves, renames or deletes one.
#  - try1 is the ONLY judged attempt. Retries (after exit 3, 4 or an unknown code, up to MaxRetry) are evidence only (judged=no).
#  - Every attempt is appended to results\attempts.csv; one verdict per run goes to results\run_verdicts.csv:
#      PASS_SAMPLE (try1 exit 0 with matching summary) | ABORTED_EXCLUDED (try1 exit 3, even if a retry succeeded)
#      | PLAYER_FAIL (try1 exit 4) | BLOCKED (try1 exit 2) | UNKNOWN (any other code, missing summary, interrupted attempt).
#  - Any exit 2 (try1 or retry) stops the matrix; runs not started are listed in results\not_run.<invocation>.csv and as NOT_RUN log lines.
#  - Per-invocation files (matrix_real_snapshot_before/after.<invocation>.txt, not_run.<invocation>.csv) are never overwritten.
#  - Resumable: a run is skipped only if its verdict row exists. Existing attempt dirs of an unfinished run are kept and
#    counted (an attempt without an attempts.csv row is recorded as UNKNOWN, RECOVERED); new attempts get the next try number.
#  - Matrix-level verdict over ALL rows of run_verdicts.csv (all invocations) + every run ever planned (matrix_plan.csv):
#      BLOCKED if any verdict BLOCKED or any attempt (incl. a retry) exit 2; else FAIL if any ABORTED_EXCLUDED/PLAYER_FAIL/UNKNOWN; else INCOMPLETE if any planned
#      run has no verdict (or no verdict at all); else PASS. Written as MATRIX_VERDICT=<v> (log + results\matrix_verdict.txt).
#    Matrix exit code: 0 PASS only | 2 BLOCKED | 6 FAIL | 7 INCOMPLETE | 3 Codex active at startup (unchanged).
# Test hooks (defaults = production): -RunnerScript, -PsExe, -Root, -LibPath, -CodexIdleSampleSecs. -Builds (default A,B; KI-027 passes B).
param([string[]]$Clips = @('M1', 'M1-10', 'M2', 'M2-10', 'M2-HB', 'C1'), [int]$Runs = 3, [int]$CooldownSecs = 8, [int]$MaxCodexWaitMin = 30, [int]$MaxRetry = 2,
    [string]$RunnerScript = '', [string]$PsExe = 'powershell.exe', [string]$Root = '', [string]$LibPath = '', [int]$CodexIdleSampleSecs = 10, [string[]]$Builds = @('A', 'B'))
$RootArg = $Root
if ($LibPath) { $LibPath = (Resolve-Path $LibPath).Path } else { $LibPath = Join-Path $PSScriptRoot 'lib.ps1' }
if ($RunnerScript) { $RunnerScript = (Resolve-Path $RunnerScript).Path } else { $RunnerScript = Join-Path $PSScriptRoot 'hevc_ab_run.ps1' }
. $LibPath
# lib.ps1 sets $Script:Root (same variable as the -Root param in script scope); an explicit -Root wins.
if ($RootArg) { $Root = $RootArg } else { $Root = $Script:Root }
# -File passes "-Clips M1,M2" as ONE string; split it so both forms work.
$Clips = @($Clips | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ }); $Builds = @($Builds | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ }); if ($Builds.Count -eq 0 -or @($Builds | Where-Object { @('A', 'B') -cnotcontains $_ }).Count -gt 0 -or @($Builds | Select-Object -Unique).Count -ne $Builds.Count) { Write-Output "MATRIX_VERDICT=BLOCKED invalid -Builds '$($Builds -join ',')' (allowed: A and/or B, no duplicates); nothing run"; exit 2 }
$Res = Join-Path $Root 'results'
New-Item -ItemType Directory $Res -Force | Out-Null
$ml = Join-Path $Res 'matrix_log.txt'
$attCsv = Join-Path $Res 'attempts.csv'
$verCsv = Join-Path $Res 'run_verdicts.csv'
# R2: per-invocation files carry an invocation id and are never overwritten by a later (resumed) invocation.
$InvId = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$k = 0; while (Test-Path (Join-Path $Res "matrix_real_snapshot_before.$InvId.txt")) { $k++; $InvId = (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + "-$k" }
$nrCsv = Join-Path $Res "not_run.$InvId.csv"
$snapBefore = Join-Path $Res "matrix_real_snapshot_before.$InvId.txt"
$snapAfter = Join-Path $Res "matrix_real_snapshot_after.$InvId.txt"
$planCsv = Join-Path $Res 'matrix_plan.csv'
$mvTxt = Join-Path $Res 'matrix_verdict.txt'
$outDir = Join-Path $Res 'attempt_logs'
New-Item -ItemType Directory $outDir -Force | Out-Null
$Utf8 = New-Object Text.UTF8Encoding $false
$AttHeader = @('clip', 'build', 'run', 'try', 'judged', 'exit_code', 'exit_class', 'dir', 'start', 'end')
$VerHeader = @('clip', 'build', 'run', 'judged_try', 'first_exit', 'first_class', 'attempts', 'all_exits', 'verdict')
function MLog([string]$t) { $l = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $t"; Add-Content -Path $ml -Value $l -Encoding UTF8; Write-Output $l }
function CsvQ($v) { '"' + ([string]$v).Replace('"', '""') + '"' }
function Add-CsvRow([string]$path, [string[]]$header, [object[]]$vals) {
    if (-not (Test-Path $path)) { [IO.File]::WriteAllText($path, (($header | ForEach-Object { CsvQ $_ }) -join ',') + "`r`n", $Utf8) }
    [IO.File]::AppendAllText($path, (($vals | ForEach-Object { CsvQ $_ }) -join ',') + "`r`n", $Utf8)
}
function Read-SummaryKV([string]$dir) {
    $h = @{}
    $f = Join-Path $dir 'summary.txt'
    if (-not (Test-Path $f)) { return $null }
    foreach ($ln in @(Get-Content $f -Encoding UTF8)) { if ($ln -match '^(ATTEMPT|EXIT_CLASS|EXIT_CODE)=(.*)$') { $h[$Matches[1]] = $Matches[2].Trim() } }
    return $h
}
# Class from the OBSERVED process exit code. 0/3/4 also need a summary with the same EXIT_CODE, otherwise UNKNOWN.
function Get-ExitClass($code, $kv) {
    if ($null -eq $code -or "$code" -eq '') { return 'UNKNOWN' }
    $c = "$code"
    if ($c -eq '2') { return 'BLOCKED' }
    if (@('0', '3', '4') -notcontains $c) { return 'UNKNOWN' }
    if ($null -eq $kv -or $kv['EXIT_CODE'] -ne $c) { return 'UNKNOWN' }
    if ($c -eq '0') { return 'OK' }
    if ($c -eq '4') { return 'PLAYER_FAIL' }
    if (@('CODEX_ABORT_PRE', 'CODEX_ABORT_RUN') -contains $kv['EXIT_CLASS']) { return $kv['EXIT_CLASS'] }
    return 'CODEX_ABORT'
}
function Get-Verdict([string]$cls) {
    if ($cls -eq 'OK') { return 'PASS_SAMPLE' }
    if ($cls -like 'CODEX_ABORT*') { return 'ABORTED_EXCLUDED' }
    if ($cls -eq 'PLAYER_FAIL') { return 'PLAYER_FAIL' }
    if ($cls -eq 'BLOCKED') { return 'BLOCKED' }
    return 'UNKNOWN'
}
function Wait-CodexIdle {
    $t0 = Get-Date
    while ($true) {
        $a = @(Get-CodexSample); Start-Sleep -Seconds $CodexIdleSampleSecs; $b = @(Get-CodexSample)
        if (-not (Test-CodexActive $a $b)) { return $true }
        MLog 'CODEX_ACTIVE: waiting (never touching codex)'
        if (((Get-Date) - $t0).TotalMinutes -ge $MaxCodexWaitMin) { return $false }
    }
}
MLog "MATRIX_START invocation=$InvId clips=$($Clips -join ',') runs=$Runs maxretry=$MaxRetry host=$env:COMPUTERNAME runner=$RunnerScript lib=$LibPath root=$Root"
MLog 'MUTE_MODE=player-only; harness never touches system mute / master volume'
MLog 'KI034_MODE=attempt dirs kept in place; try1 judged; retries judged=no; attempts.csv + run_verdicts.csv'
$snap0 = @(Get-RealSnap); $dirs0 = @(Get-RealDirs).Count
[IO.File]::WriteAllLines($snapBefore, [string[]]$snap0, $Utf8)
if (-not (Wait-CodexIdle)) { MLog 'BLOCKED: codex stayed active'; exit 3 }
$verdicts = @{}
if (Test-Path $verCsv) { foreach ($v in @(Import-Csv $verCsv)) { $verdicts["$($v.clip)|$($v.build)|$($v.run)"] = $v.verdict } }
$attRows = @(); if (Test-Path $attCsv) { $attRows = @(Import-Csv $attCsv) }
$plan = @()
foreach ($clip in $Clips) { for ($r = 1; $r -le $Runs; $r++) { foreach ($b in $Builds) { $plan += , @($clip, $b, $r) } } }
# Every planned run is recorded before any attempt starts, so an interrupted matrix is visible as INCOMPLETE later.
$invStart = Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
foreach ($it in $plan) { Add-CsvRow $planCsv @('clip', 'build', 'run', 'invocation_start') @($it[0], $it[1], $it[2], $invStart) }
$blocked = $false; $notRun = @()
foreach ($it in $plan) {
    $clip = $it[0]; $b = $it[1]; $r = $it[2]
    $key = "$clip|$b|$r"
    if ($blocked) { $notRun += , @($clip, $b, $r); continue }
    if ($verdicts.ContainsKey($key)) { MLog "SKIP $clip $b run$r (verdict=$($verdicts[$key]) already recorded)"; continue }
    $prefix = "{0}_{1}_run{2}_try" -f $clip, $b, $r
    $att = New-Object System.Collections.Generic.List[object]
    # Recover attempts left by an interrupted matrix (dirs are kept, never reused).
    $existing = @(Get-ChildItem $Res -Directory -ErrorAction SilentlyContinue | ForEach-Object { if ($_.Name -match ('^' + [regex]::Escape($prefix) + '(\d+)$')) { [int]$Matches[1] } } | Sort-Object)
    foreach ($t in $existing) {
        $row = $attRows | Where-Object { $_.clip -eq $clip -and $_.build -eq $b -and $_.run -eq "$r" -and $_.try -eq "$t" } | Select-Object -First 1
        if ($row) { $att.Add([pscustomobject]@{ Try = $t; Code = $row.exit_code; Class = $row.exit_class }); MLog "RECOVERED $clip $b run$r try$t from attempts.csv exit=$($row.exit_code) class=$($row.exit_class)"; continue }
        $kv = Read-SummaryKV (Join-Path $Res ($prefix + $t))
        $se = if ($kv -and $kv['EXIT_CODE']) { $kv['EXIT_CODE'] } else { 'none' }
        $judged = if ($t -eq 1) { 'yes' } else { 'no' }
        Add-CsvRow $attCsv $AttHeader @($clip, $b, $r, $t, $judged, '', 'UNKNOWN', ($prefix + $t), 'RECOVERED', '')
        $att.Add([pscustomobject]@{ Try = $t; Code = ''; Class = 'UNKNOWN' })
        MLog "RECOVERED $clip $b run$r try$t without attempts.csv row (process exit code not observed; summary EXIT_CODE=$se) -> UNKNOWN"
    }
    $nextTry = 1; if ($existing.Count -gt 0) { $nextTry = ($existing | Measure-Object -Maximum).Maximum + 1 }
    while ($true) {
        if ($att.Count -gt 0) {
            $last = $att[$att.Count - 1]
            if ($last.Class -eq 'BLOCKED') { $blocked = $true; break }
            if ($last.Class -eq 'OK') { break }
            if ($nextTry -gt ($MaxRetry + 1)) { break }
            if ($last.Class -like 'CODEX_ABORT*') {
                if (-not (Wait-CodexIdle)) { MLog "CODEX_STAYED_ACTIVE: no further retry for $clip $b run$r"; break }
            } else { Start-Sleep -Seconds $CooldownSecs }
        }
        $t = $nextTry; $nextTry++
        $dn = $prefix + $t; $ad = Join-Path $Res $dn
        $judged = if ($t -eq 1) { 'yes' } else { 'no' }
        $start = Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
        MLog "RUN $clip $b run$r try$t judged=$judged"
        $out = @(); $code = ''; $err = $null
        $global:LASTEXITCODE = $null
        $eap = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try {
            $out = @(& $PsExe -NoProfile -File $RunnerScript -Build $b -Clip $clip -Run $r -Try $t -Root $Root 2>&1)
            if ($null -ne $global:LASTEXITCODE) { $code = "$global:LASTEXITCODE" }
        } catch { $err = "$($_.Exception.Message)" }
        $ErrorActionPreference = $eap
        $end = Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
        $ol = @($out | ForEach-Object { "$_" }); if ($err) { $ol += "MATRIX_LAUNCH_ERROR=$err" }
        [IO.File]::WriteAllLines((Join-Path $outDir ($dn + '.out.txt')), [string[]]$ol, $Utf8)
        $kv = Read-SummaryKV $ad
        $cls = Get-ExitClass $code $kv
        $se = if ($kv -and $kv['EXIT_CODE']) { $kv['EXIT_CODE'] } else { 'none' }
        if (@('0', '3', '4') -contains $code -and $se -ne $code) { MLog "SUMMARY_MISMATCH $dn process_exit=$code summary_exit=$se -> UNKNOWN" }
        Add-CsvRow $attCsv $AttHeader @($clip, $b, $r, $t, $judged, $code, $cls, $dn, $start, $end)
        $att.Add([pscustomobject]@{ Try = $t; Code = $code; Class = $cls })
        MLog "RUN_DONE $clip $b run$r try$t exit=$(if ($code -eq '') { 'NONE' } else { $code }) class=$cls judged=$judged dir=$dn"
    }
    $first = $att | Where-Object { $_.Try -eq 1 } | Select-Object -First 1
    if ($first) { $fc = $first.Code; $fcl = $first.Class } else { $fc = ''; $fcl = 'UNKNOWN' }
    $verdict = Get-Verdict $fcl
    $all = (@($att | ForEach-Object { if ("$($_.Code)" -eq '') { 'NONE' } else { "$($_.Code)" } }) -join ';')
    Add-CsvRow $verCsv $VerHeader @($clip, $b, $r, 1, $fc, $fcl, $att.Count, $all, $verdict)
    $verdicts[$key] = $verdict
    MLog "RESULT $clip,$b,$r verdict=$verdict first_exit=$(if ($fc -eq '') { 'NONE' } else { $fc }) first_class=$fcl attempts=$($att.Count) all_exits=$all"
    if ($blocked) { MLog "BLOCKED at $clip $b run$r try$($att[$att.Count - 1].Try) - stopping matrix"; continue }
    Start-Sleep -Seconds $CooldownSecs
}
$nrLines = @('invocation,clip,build,run,reason')
foreach ($n in $notRun) { MLog "NOT_RUN $($n[0]) $($n[1]) run$($n[2]) (matrix blocked)"; $nrLines += "$InvId,$($n[0]),$($n[1]),$($n[2]),matrix_blocked" }
[IO.File]::WriteAllLines($nrCsv, [string[]]$nrLines, $Utf8)
$snap1 = @(Get-RealSnap)
[IO.File]::WriteAllLines($snapAfter, [string[]]$snap1, $Utf8)
MLog ("MATRIX_REAL_SAME=" + (($null -eq (Compare-Object $snap0 $snap1)) -and ($dirs0 -eq @(Get-RealDirs).Count)))
MLog "DM_PROCESS_LEFT=$([bool](Get-Process -Name DesktopMediaPlayer.Shell -ErrorAction SilentlyContinue))"
$V = @(); if (Test-Path $verCsv) { $V = @(Import-Csv $verCsv) }
$A = @(); if (Test-Path $attCsv) { $A = @(Import-Csv $attCsv) }
$cnt = @{}; foreach ($k in @('PASS_SAMPLE', 'ABORTED_EXCLUDED', 'PLAYER_FAIL', 'BLOCKED', 'UNKNOWN')) { $cnt[$k] = @($V | Where-Object { $_.verdict -eq $k }).Count }
$nz = @($A | Where-Object { $_.exit_code -ne '0' }).Count
$nonOk = @($A | Where-Object { $_.exit_class -ne 'OK' }).Count
$attBlocked = @($A | Where-Object { $_.exit_class -eq 'BLOCKED' }).Count
# Matrix-level verdict: all verdict rows (every invocation) + all planned runs (every invocation). Never from samples alone.
$planned = @{}; if (Test-Path $planCsv) { foreach ($p in @(Import-Csv $planCsv)) { $planned["$($p.clip)|$($p.build)|$($p.run)"] = $true } }
$vkeys = @{}; foreach ($vr in $V) { $vkeys["$($vr.clip)|$($vr.build)|$($vr.run)"] = $true }
$missing = @($planned.Keys | Where-Object { -not $vkeys.ContainsKey($_) } | Sort-Object)
$nFail = $cnt['ABORTED_EXCLUDED'] + $cnt['PLAYER_FAIL'] + $cnt['UNKNOWN'] + @($V | Where-Object { @('PASS_SAMPLE', 'ABORTED_EXCLUDED', 'PLAYER_FAIL', 'BLOCKED', 'UNKNOWN') -notcontains $_.verdict }).Count
if ($cnt['BLOCKED'] -gt 0 -or $attBlocked -gt 0) { $mv = 'BLOCKED'; $mrc = 2 }
elseif ($nFail -gt 0) { $mv = 'FAIL'; $mrc = 6 }
elseif ($missing.Count -gt 0 -or $V.Count -eq 0) { $mv = 'INCOMPLETE'; $mrc = 7 }
else { $mv = 'PASS'; $mrc = 0 }
$mvLines = @("MATRIX_VERDICT=$mv", "EXIT_CODE=$mrc", "RUNS_WITH_VERDICT=$($V.Count)", "PLANNED_RUNS=$($planned.Count)", "PLANNED_WITHOUT_VERDICT=$($missing.Count)",
    "PASS_SAMPLE=$($cnt['PASS_SAMPLE'])", "ABORTED_EXCLUDED=$($cnt['ABORTED_EXCLUDED'])", "PLAYER_FAIL=$($cnt['PLAYER_FAIL'])", "BLOCKED=$($cnt['BLOCKED'])", "UNKNOWN=$($cnt['UNKNOWN'])", "BLOCKED_ATTEMPTS=$attBlocked", "INVOCATION=$InvId",
    "WRITTEN=$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')")
foreach ($m in $missing) { $mvLines += "MISSING_VERDICT=$m" }
[IO.File]::WriteAllLines($mvTxt, [string[]]$mvLines, $Utf8)
foreach ($m in $missing) { $mp = $m -split '\|'; MLog "PLANNED_WITHOUT_VERDICT $($mp[0]) $($mp[1]) run$($mp[2])" }
MLog "MATRIX_VERDICT=$mv exit=$mrc (BLOCKED>FAIL>INCOMPLETE>PASS over all run_verdicts.csv rows + matrix_plan.csv)"
MLog ("MATRIX_END PASS_SAMPLE={0} ABORTED_EXCLUDED={1} PLAYER_FAIL={2} BLOCKED={3} UNKNOWN={4} RUNS_WITH_VERDICT={5} TOTAL_ATTEMPTS={6} NONZERO_EXITS={7} NOT_RUN={8} NON_OK_ATTEMPTS={9} BLOCKED_ATTEMPTS={10}" -f $cnt['PASS_SAMPLE'], $cnt['ABORTED_EXCLUDED'], $cnt['PLAYER_FAIL'], $cnt['BLOCKED'], $cnt['UNKNOWN'], $V.Count, $A.Count, $nz, $notRun.Count, $nonOk, $attBlocked)
exit $mrc
