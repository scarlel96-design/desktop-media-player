<#
.SYNOPSIS
  R9: verify the fixture runner's schema guard independently of the generator.
.DESCRIPTION
  Inject five Test-Json outcomes. Check the actual Test-Schema function.
  Remove its error-count guard in memory. Require the same checks to reject it.
  No production files or source fixtures are modified. Exit 1 on any mismatch.
#>
[CmdletBinding()]
param()
Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSVersion -lt [version]'7.4') { throw 'R9 requires pwsh >= 7.4' }

$runner = Join-Path $PSScriptRoot 'Invoke-NewBuildManifestTests.ps1'
$manifest = Join-Path $PSScriptRoot 'fixtures/negative/base-valid.manifest.json'
$schemaPath = Join-Path $PSScriptRoot '../../manifest/build-manifest.schema.json'
$fixture = Join-Path $PSScriptRoot 'fixtures/runner-schema/cases.json'
$cases = @(Get-Content -LiteralPath $fixture -Raw | ConvertFrom-Json)
$expectedIds = @('false-no-error', 'false-with-error', 'throw', 'true-no-error', 'true-with-error')
if ($cases.Count -ne 5 -or (($cases.id | Sort-Object) -join '|') -cne ($expectedIds -join '|')) {
    throw 'R9 fixture inventory mismatch'
}

# Read the real runner function without running the rest of the fixture runner.
$tokens = $null; $parseErrors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($runner, [ref]$tokens, [ref]$parseErrors)
if (@($parseErrors).Count -ne 0) { throw 'R9 could not parse the fixture runner' }
$defs = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -ceq 'Test-Schema' }, $true))
if ($defs.Count -ne 1) { throw 'R9 requires exactly one Test-Schema function' }
$original = $defs[0].Extent.Text

function Invoke-Probe([string]$definition, $scenario) {
    $schema = $schemaPath
    $expectedJson = Get-Content -LiteralPath $manifest -Raw
    $calls = [System.Collections.Generic.List[string]]::new()

    # Common parameters retain PowerShell's ErrorVariable behavior.
    function Test-Json {
        [CmdletBinding()]
        param([string]$Json, [string]$SchemaFile)
        $calls.Add($scenario.id)
        if ($Json -cne $expectedJson -or $SchemaFile -cne $schema) { throw 'R9 fixture input mismatch' }
        switch -CaseSensitive ($scenario.mode) {
            'true-no-error' { return $true }
            'false-no-error' { return $false }
            'true-with-error' { Write-Error 'R9_INJECTED_SCHEMA_ERROR'; return $true }
            'false-with-error' { Write-Error 'R9_INJECTED_SCHEMA_ERROR'; return $false }
            'throw' { throw 'R9_INJECTED_SCHEMA_THROW' }
            default { throw 'R9 unknown fixture mode' }
        }
    }
    . ([scriptblock]::Create($definition))
    $result = Test-Schema $manifest
    $problems = [System.Collections.Generic.List[string]]::new()
    if ($calls.Count -ne 1) { $problems.Add('mock was not called exactly once') }
    if ($result -isnot [System.Collections.IDictionary] -or -not $result.Contains('Ok') -or -not $result.Contains('Errors')) {
        $problems.Add('invalid result shape')
    } else {
        if ($result.Ok -isnot [bool] -or $result.Ok -ne $scenario.expectedOk) { $problems.Add("unexpected Ok=$($result.Ok)") }
        if ($null -eq $scenario.errorMarker) {
            if (@($result.Errors).Count -ne 0) { $problems.Add('unexpected error records') }
        } elseif (-not (($result.Errors -join '|').Contains([string]$scenario.errorMarker))) {
            $problems.Add('missing injected error marker')
        }
    }
    return [pscustomobject]@{ Id = $scenario.id; Problems = @($problems.ToArray()) }
}

function Invoke-Probes([string]$definition) {
    foreach ($case in $cases) { Invoke-Probe $definition $case }
}

$normal = @(Invoke-Probes $original)
$bad = @($normal | Where-Object { $_.Problems.Count -ne 0 })
foreach ($row in $normal) {
    Write-Output "R9 $($row.Id): $(if ($row.Problems.Count -eq 0) {'OK'} else {$row.Problems -join '; '})"
}
if ($normal.Count -ne 5 -or $bad.Count -ne 0) { throw 'R9 original guard mismatch' }

# Negative control: remove only the error-count check, in memory.
$needle = '[bool]$ok -and $errs.Count -eq 0'
if ([regex]::Matches($original, [regex]::Escape($needle)).Count -ne 1) {
    throw 'R9 mutation target changed; review the guard before updating this test'
}
$mutant = $original.Replace($needle, '[bool]$ok')
$mutated = @(Invoke-Probes $mutant)
$mutantMismatches = @($mutated | Where-Object { $_.Problems.Count -ne 0 })
if ($mutated.Count -ne 5 -or $mutantMismatches.Count -ne 1 -or $mutantMismatches[0].Id -cne 'true-with-error' -or
    ($mutantMismatches[0].Problems -join '|') -cne 'unexpected Ok=True') {
    throw 'R9 negative control failed: expected only true-with-error to detect the removed guard'
}
Write-Output 'R9 negative control: detected error-count guard removal (unexpected Ok=True)'
Write-Output 'R9: 5 original probes + 1 negative control OK'
exit 0
