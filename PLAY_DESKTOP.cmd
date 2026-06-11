@echo off
setlocal
set "ROOT=%~dp0"
set "G=%ROOT%Build"
set "EXE=%G%\TBH_CQ.exe"
set "LOG=%G%\TBH_CQ_last_run.txt"

if not exist "%EXE%" (
    echo Run BUILD.cmd first.
    pause
    exit /b 1
)

taskkill /IM TBH_CQ.exe /F >nul 2>&1
timeout /t 1 /nobreak >nul

echo.
echo === Desktop passthrough mode ===
echo   Top area: see desktop, clicks pass through
echo   Bottom strip: transparent gaps + buildings/UI, clicks on blocks only
echo   Esc or Alt+F4 to quit
echo   Log: %LOG%
echo.

start "" /wait "%EXE%" --desktop

echo.
if exist "%LOG%" (
    echo --- last log ---
    type "%LOG%"
    echo.
) else (
    echo [WARN] Log not found: %LOG%
)

pause
