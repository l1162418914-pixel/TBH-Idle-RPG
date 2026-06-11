@echo off
setlocal EnableDelayedExpansion
set "PROJECT=%~dp0"
if "%PROJECT:~-1%"=="\" set "PROJECT=%PROJECT:~0,-1%"

echo.
echo TBH CQ - Open Unity Project
echo ===========================
echo %PROJECT%
echo.

set "HUB="
if exist "%LOCALAPPDATA%\Programs\Unity Hub\Unity Hub.exe" set "HUB=%LOCALAPPDATA%\Programs\Unity Hub\Unity Hub.exe"
if exist "%ProgramFiles%\Unity Hub\Unity Hub.exe" set "HUB=%ProgramFiles%\Unity Hub\Unity Hub.exe"

if defined HUB (
    start "" "!HUB!" -- --projectPath "%PROJECT%"
) else (
    start "" explorer.exe "%PROJECT%"
    echo Unity Hub not found — add this folder in Hub manually.
)
pause
