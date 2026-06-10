@echo off
setlocal
set "PROJECT=%~dp0"
if "%PROJECT:~-1%"=="\" set "PROJECT=%PROJECT:~0,-1%"
set "HUB=%LOCALAPPDATA%\Programs\Unity Hub\Unity Hub.exe"
if not exist "%HUB%" set "HUB=%ProgramFiles%\Unity Hub\Unity Hub.exe"
if exist "%HUB%" (
    start "" "%HUB%" -- --projectPath "%PROJECT%"
) else (
    start "" explorer.exe "%PROJECT%"
)
pause
