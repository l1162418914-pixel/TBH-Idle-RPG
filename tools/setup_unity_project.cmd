@echo off
setlocal EnableDelayedExpansion

set "ROOT=%~dp0.."
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

echo.
echo TBH CQ Shell - Unity batch setup
echo =================================
echo Project: %ROOT%
echo.

set "UNITY=C:\Program Files\Unity\Hub\Editor\2022.3.30f1\Editor\Unity.exe"
if not exist "%UNITY%" set "UNITY=D:\Unity\2022.3.30f1\Editor\Unity.exe"

if not exist "%UNITY%" (
    echo Unity 2022.3.30f1 not found.
    echo Use Hub: TBH - Setup Project, then TBH - Rebuild Main Scene
    pause
    exit /b 1
)

if not exist "%ROOT%\Logs" mkdir "%ROOT%\Logs"

echo Using: %UNITY%
"%UNITY%" -batchmode -nographics -projectPath "%ROOT%" -executeMethod TBH.CQ.Editor.CqShellEditorMenu.SetupProjectBatch -logFile "%ROOT%\Logs\setup.log"

if errorlevel 1 (
    echo Setup failed. See Logs\setup.log
    pause
    exit /b 1
)

echo Setup done.
pause
