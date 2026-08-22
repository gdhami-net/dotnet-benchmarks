# schedule-nightly.ps1 — registers a Windows scheduled task that runs the suite at 03:00,
# three repeats, quiet-gated (it simply skips a night when the machine is busy).
# Run ONCE, by hand, from an elevated PowerShell:  .\scripts\schedule-nightly.ps1
# Remove with:  Unregister-ScheduledTask -TaskName 'dotnet-benchmarks nightly'
$root = Split-Path -Parent $PSScriptRoot
$action = New-ScheduledTaskAction -Execute 'powershell.exe' `
    -Argument "-NoProfile -ExecutionPolicy Bypass -File `"$root\run.ps1`" -Repeat 3 -OnlyIfNeeded" `
    -WorkingDirectory $root
$trigger = New-ScheduledTaskTrigger -Daily -At 3am
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries:$false -StopIfGoingOnBatteries -RunOnlyIfIdle:$false -WakeToRun -ExecutionTimeLimit (New-TimeSpan -Hours 8)
Register-ScheduledTask -TaskName 'dotnet-benchmarks nightly' -Action $action -Trigger $trigger -Settings $settings -Description 'Quiet-gated benchmark ledger run (gdhami-net/dotnet-benchmarks)'
Write-Host "Registered. The gate decides each night whether the machine is quiet enough to measure."
