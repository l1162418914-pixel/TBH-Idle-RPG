@echo off
chcp 65001 >nul
cd /d "%~dp0..\Build"
if not exist "TBH_CQ.exe" (
    echo 未找到 Build\TBH_CQ.exe
    echo 请先运行 BUILD.cmd 或 Unity 菜单 TBH - Build - Windows x64
    pause
    exit /b 1
)
start "" /wait "%~dp0..\Build\TBH_CQ.exe"
pause
