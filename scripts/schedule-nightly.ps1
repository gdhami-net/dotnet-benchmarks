# schedule-nightly.ps1 - registers a Windows scheduled task that runs the suite at 03:00,
# three repeats, quiet-gated (it simply skips a night when the machine is busy).
# Run ONCE, by hand, from an elevated PowerShell:  .\scripts\schedule-nightly.ps1
# Remove with:  Unregister-ScheduledTask -TaskName 'dotnet-benchmarks nightly'
# Windows PowerShell 5.1 compatible: ASCII only, no parameters newer than 5.1's ScheduledTasks module.
$ErrorActionPreference = 'Stop'
$name = 'dotnet-benchmarks nightly'
$root = Split-Path -Parent $PSScriptRoot

$action = New-ScheduledTaskAction -Execute 'powershell.exe' `
    -Argument "-NoProfile -ExecutionPolicy Bypass -File `"$root\run.ps1`" -Repeat 3 -OnlyIfNeeded" `
    -WorkingDirectory $root
$trigger = New-ScheduledTaskTrigger -Daily -At 3am
# Defaults already stop the task if the machine goes to battery; we only forbid starting on battery,
# allow it to wake the machine, and cap a night at 8 hours.
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries:$false -RunOnlyIfIdle:$false -WakeToRun -ExecutionTimeLimit (New-TimeSpan -Hours 8)

if (Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue) {
    Unregister-ScheduledTask -TaskName $name -Confirm:$false
    Write-Host "Replaced the existing '$name' task."
}
Register-ScheduledTask -TaskName $name -Action $action -Trigger $trigger -Settings $settings `
    -Description 'Quiet-gated benchmark ledger run (gdhami-net/dotnet-benchmarks)' | Out-Null

$task = Get-ScheduledTask -TaskName $name -ErrorAction Stop
$info = $task | Get-ScheduledTaskInfo
Write-Host "Registered '$name' (state: $($task.State)). Next run: $($info.NextRunTime)."
Write-Host "The gate decides each night whether the machine is quiet enough to measure; -OnlyIfNeeded stops once 3 quiet runs exist for the current SDK."
