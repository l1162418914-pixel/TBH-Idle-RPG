@echo off
setlocal
set "G=%~dp0Build"
cd /d "%G%"
if not exist "%G%\TBH_CQ.exe" (
    echo Run BUILD.cmd first.
    pause
    exit /b 1
)
taskkill /IM TBH_CQ.exe /F >nul 2>&1
echo Safe mode - normal window, no passthrough
start "" /wait "%G%\TBH_CQ.exe" --safe
pause
