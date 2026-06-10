@echo off
setlocal EnableDelayedExpansion

set "PROJECT=%~dp0"
if "%PROJECT:~-1%"=="\" set "PROJECT=%PROJECT:~0,-1%"

echo.
echo TBH CQ Shell - Open Project
echo ===========================
echo Project: %PROJECT%
echo.

start "" explorer.exe "%PROJECT%"

set "HUB="
if exist "%ProgramFiles%\Unity Hub\Unity Hub.exe" set "HUB=%ProgramFiles%\Unity Hub\Unity Hub.exe"
if exist "%ProgramFiles(x86)%\Unity Hub\Unity Hub.exe" set "HUB=%ProgramFiles(x86)%\Unity Hub\Unity Hub.exe"
if exist "%LOCALAPPDATA%\Programs\Unity Hub\Unity Hub.exe" set "HUB=%LOCALAPPDATA%\Programs\Unity Hub\Unity Hub.exe"

if defined HUB (
    echo Starting Unity Hub...
    start "" "!HUB!" -- --projectPath "%PROJECT%"
    goto :done
)

set "UNITY="
for /d %%E in ("%ProgramFiles%\Unity\Hub\Editor\*") do (
    if exist "%%E\Editor\Unity.exe" set "UNITY=%%E\Editor\Unity.exe"
)

if defined UNITY (
    echo Starting Unity Editor...
    start "" "!UNITY!" -projectPath "%PROJECT%"
    goto :done
)

echo Unity Hub / Editor not found in default paths.
echo.
echo Manual steps:
echo   1. Open Unity Hub from Start Menu
echo   2. Add project: %PROJECT%
echo   3. Open with Unity 2022.3.30f1
echo   4. Menu: TBH - Rebuild Main Scene
echo   5. Open Assets\Scenes\Main.unity and press Play
echo.

:done
pause
