@echo off
cd /d "%~dp0.."
set "EXE=%~dp0..\Build\TBH_CQ.exe"
set "SILENT=%~1"

if /i "%SILENT%"=="silent" goto launch

if not exist "%EXE%" (
    echo.
    echo [TBH CQ] Missing: Build\TBH_CQ.exe
    echo         Run BUILD.cmd first.
    echo.
    choice /C YN /M "Build now"
    if errorlevel 2 exit /b 1
    call "%~dp0..\BUILD.cmd"
    if not exist "%EXE%" exit /b 1
)

:launch
if not exist "%EXE%" exit /b 1

taskkill /IM TBH_CQ.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul

if /i not "%SILENT%"=="silent" (
    echo [TBH CQ] Starting desktop mode...
)

start "" "%EXE%" --desktop
exit /b 0
