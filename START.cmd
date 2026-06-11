@echo off
cd /d "%~dp0"
set "EXE=%~dp0Build\TBH_CQ.exe"

if not exist "%EXE%" (
    echo.
    echo [TBH CQ] Not found: Build\TBH_CQ.exe
    echo         Run BUILD.cmd first ^(close Unity^).
    echo.
    pause
    exit /b 1
)

taskkill /IM TBH_CQ.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul

echo [TBH CQ] Starting desktop mode...
start "" "%EXE%" --desktop
exit /b 0
