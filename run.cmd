@echo off
:: gdhami-net/dotnet-benchmarks — one command per SDK release.
:: Runs the pinned suite on net9.0 + net10.0, exports full JSON,
:: files results under results\ and commits locally. Never pushes.
setlocal
cd /d "%~dp0"
for /f %%v in ('dotnet --version') do set SDKVER=%%v
echo Running suite with SDK %SDKVER% ...
dotnet run -c Release --project src --framework net10.0 -- --filter * --runtimes net9.0 net10.0 %*
if errorlevel 1 exit /b 1
python scripts\collect.py %SDKVER%
if errorlevel 1 exit /b 1
git add results
git commit -m "results: SDK %SDKVER% on pinned hardware"
echo Done. Review the numbers, then push when satisfied.
