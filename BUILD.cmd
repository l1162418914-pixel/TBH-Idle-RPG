@echo off
setlocal
set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

set "UNITY=C:\Program Files\Unity\Hub\Editor\2022.3.30f1\Editor\Unity.exe"
if not exist "%UNITY%" set "UNITY=D:\Unity\2022.3.30f1\Editor\Unity.exe"
if not exist "%UNITY%" (
    echo Unity 2022.3.30f1 not found.
    pause
    exit /b 1
)

echo.
echo ===== TBH CQ BUILD =====
echo.

echo [1/3] Closing Unity Editor (required)...
taskkill /IM Unity.exe /F >nul 2>&1
timeout /t 3 /nobreak >nul
del /f /q "%ROOT%\Library\UnityLockfile" 2>nul

for /f %%A in ('powershell -NoProfile -Command "(Get-Item '%ROOT%\Build\TBH_CQ.exe' -ErrorAction SilentlyContinue).LastWriteTime.Ticks"') do set "EXE_BEFORE=%%A"

echo [2/3] Building... 2-5 min, please wait
"%UNITY%" -batchmode -nographics -quit -projectPath "%ROOT%" -executeMethod TBH.CQ.Editor.CqShellEditorMenu.BuildWindowsBatch -logFile "%ROOT%\Build\build.log"
set "BUILD_EXIT=%ERRORLEVEL%"

findstr /C:"Fatal Error" "%ROOT%\Build\build.log" >nul 2>&1
if not errorlevel 1 (
    echo.
    echo BUILD FAILED: Unity still has project open.
    echo Close Unity manually, then run BUILD.cmd again.
    pause
    exit /b 1
)

findstr /C:"Scripts have compiler errors" "%ROOT%\Build\build.log" >nul 2>&1
if not errorlevel 1 (
    echo.
    echo BUILD FAILED: code compile error - see Build\build.log
    pause
    exit /b 1
)

if not "%BUILD_EXIT%"=="0" (
    echo.
    echo BUILD FAILED: Unity exit code %BUILD_EXIT%
    pause
    exit /b 1
)

if not exist "%ROOT%\Build\TBH_CQ.exe" (
    echo BUILD FAILED - exe not found, see Build\build.log
    pause
    exit /b 1
)

for /f %%A in ('powershell -NoProfile -Command "(Get-Item '%ROOT%\Build\TBH_CQ.exe').LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')"') do set "EXE_TIME=%%A"

echo.
echo [3/3] OK!  exe time: %EXE_TIME%
echo %ROOT%\Build\TBH_CQ.exe
echo.
echo Next: PLAY.cmd  or  PLAY_DESKTOP.cmd
pause
