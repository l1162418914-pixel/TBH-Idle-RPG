@echo off
setlocal
set "ROOT=%~dp0"
set "G=%ROOT%Build"
set "EXE=%G%\TBH_CQ.exe"
set "LOG=%G%\TBH_CQ_last_run.txt"

echo.
echo ===== TBH CQ =====
echo.

if not exist "%EXE%" (
    echo [ERROR] Missing: %EXE%
    echo         Run BUILD.cmd first.
    pause
    exit /b 1
)

taskkill /IM TBH_CQ.exe /F >nul 2>&1
timeout /t 1 /nobreak >nul

echo Starting normal window (1280x720)...
echo Log: %LOG%
echo Close game: Alt+F4
echo.

start "" /wait "%EXE%"
set ERR=%ERRORLEVEL%

echo.
if exist "%LOG%" (
    echo --- last log ---
    type "%LOG%"
    echo.
) else (
    echo [WARN] Log not found: %LOG%
    echo        Also check Desktop or OneDrive\Desktop
)

if %ERR% NEQ 0 echo Exit code: %ERR%
pause
