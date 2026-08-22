# run.ps1 - the one-command protocol. Never pushes.
#   .\run.ps1                 one run, gated
#   .\run.ps1 -Repeat 3       three back-to-back runs (the site publishes the median)
#   .\run.ps1 -SkipGate       development only; such runs are tagged "dev" and never published
#   .\run.ps1 -Filter '*Json*'  one category, for iterating on a workload
param(
    [int]$Repeat = 1,
    [switch]$SkipGate,
    [string]$Filter = '*',
    [string]$Tag = 'suite-v3',
    [switch]$OnlyIfNeeded
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$sdk = (dotnet --version).Trim()
Write-Host "SDK $sdk | $Repeat run(s) | filter $Filter"

if ($OnlyIfNeeded) {
    $pattern = 'sdk' + [regex]::Escape($sdk) + '-' + [regex]::Escape($Tag) + '-run\d+$'
    $have = @(Get-ChildItem results -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match $pattern }).Count
    if ($have -ge $Repeat) { Write-Host "Nothing to do: $have quiet run(s) already recorded for SDK $sdk ($Tag)."; exit 0 }
    Write-Host "$have of $Repeat runs recorded for SDK $sdk - running the rest."
    $Repeat = $Repeat - $have
}

if (-not $SkipGate) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File scripts\quiet-gate.ps1
    if ($LASTEXITCODE -ne 0) { Write-Host "Aborting: machine is not quiet. Close the noise or use -SkipGate for a dev run."; exit 1 }
} else { $Tag = "$Tag-dev" }

dotnet build src -c Release | Out-Null
for ($i = 1; $i -le $Repeat; $i++) {
    Write-Host "=== run $i of $Repeat ==="
    if (Test-Path BenchmarkDotNet.Artifacts) { Remove-Item BenchmarkDotNet.Artifacts -Recurse -Force }
    dotnet run -c Release --project src --framework net10.0 --no-build -- --filter $Filter --runtimes net9.0 net10.0
    if ($LASTEXITCODE -ne 0) { Write-Host "run $i failed"; exit 1 }
    python scripts\collect.py $sdk "$Tag-run$i"
    if ($LASTEXITCODE -ne 0) { exit 1 }
}

git add results
git commit -m "results: SDK $sdk, $Tag, $Repeat run(s), quiet-gated=$(-not $SkipGate)"
Write-Host "Done. Review the numbers on the site, then push when satisfied."
