@echo off
:: Thin wrapper — the protocol lives in run.ps1 (quiet gate, repeats, filing, local commit).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run.ps1" %*
