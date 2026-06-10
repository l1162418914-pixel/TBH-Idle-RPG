@echo off
chcp 65001 >nul
setlocal
set "PROJECT=%~dp0"
if "%PROJECT:~-1%"=="\" set "PROJECT=%PROJECT:~0,-1%"

echo.
echo TBH CQ - New Project
echo ====================
echo Path: %PROJECT%
echo.
echo 1. Unity Hub - Add - select this folder
echo 2. Open with Unity 2022.3.30f1
echo 3. Open Assets/Scenes/Main.unity
echo 4. Press Play
echo.
start "" explorer.exe "%PROJECT%"
pause
