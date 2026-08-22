# quiet-gate.ps1 — refuses to let a benchmark run start on a busy machine.
# Every published number passed this gate. Exit 0 = quiet, exit 1 = not quiet (reasons printed).
param(
    [int]$CpuSampleSeconds = 60,
    [double]$MaxCpuPercent = 5.0,
    [double]$MinFreeMemoryGB = 4.0
)
$reasons = @()

# 1. AC power (laptops throttle on battery)
$battery = Get-CimInstance -ClassName Win32_Battery -ErrorAction SilentlyContinue
if ($battery -and $battery.BatteryStatus -ne 2) { $reasons += "on battery power (BatteryStatus=$($battery.BatteryStatus))" }

# 2. Power plan: high/ultimate/best performance
$scheme = (powercfg /getactivescheme) -join ' '
if ($scheme -notmatch 'High performance|Ultimate Performance|Best performance|Performances élevées') {
    $reasons += "power plan is not a performance plan: $scheme"
}

# 3. No running containers (Docker is the usual background CPU thief)
$docker = Get-Command docker -ErrorAction SilentlyContinue
if ($docker) {
    $running = (& docker ps -q 2>$null)
    if ($running) { $reasons += "$(@($running).Count) Docker container(s) running" }
}

# 4. CPU idle: average over the sample window must be below the threshold
$samples = Get-Counter '\Processor(_Total)\% Processor Time' -SampleInterval 5 -MaxSamples ([math]::Max(1, [int]($CpuSampleSeconds / 5))) -ErrorAction SilentlyContinue
if ($samples) {
    $avg = ($samples.CounterSamples | Measure-Object -Property CookedValue -Average).Average
    if ($avg -gt $MaxCpuPercent) { $reasons += ("CPU busy: {0:N1}% average over {1}s (limit {2}%)" -f $avg, $CpuSampleSeconds, $MaxCpuPercent) }
} else { $reasons += "could not sample CPU load" }

# 5. Free memory
$os = Get-CimInstance Win32_OperatingSystem
$freeGB = $os.FreePhysicalMemory / 1MB
if ($freeGB -lt $MinFreeMemoryGB) { $reasons += ("only {0:N1} GB free memory (need {1} GB)" -f $freeGB, $MinFreeMemoryGB) }

# 6. Obvious heavy processes (browsers, IDEs, LLM clients) — warn-level, listed for the log
$heavy = Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^(chrome|msedge|firefox|devenv|Code|rider64|Docker Desktop|claude)$' } |
    Group-Object Name | ForEach-Object { "$($_.Name) x$($_.Count)" }
if ($heavy) { Write-Host "note: heavy processes present: $($heavy -join ', ')" }

if ($reasons.Count -gt 0) {
    Write-Host "QUIET GATE: NOT QUIET"
    $reasons | ForEach-Object { Write-Host "  - $_" }
    exit 1
}
Write-Host ("QUIET GATE: OK (cpu {0:N1}%, free {1:N1} GB, AC, performance plan, no containers)" -f $avg, $freeGB)
exit 0
