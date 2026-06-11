@echo off
chcp 65001 >nul
setlocal
echo.
echo ========================================
echo  删除 Desktop\TBH_CQ（旧重复工程）
echo  唯一目录请用: TBH_Idle_RPG_v2
echo ========================================
echo.
echo 若提示「文件夹正在使用」：
echo   1. 关掉正在显示 TBH_CQ 的资源管理器窗口
echo   2. 关掉从 TBH_CQ 里打开的黑色 cmd 窗口
echo   3. 任务管理器结束 TBH_CQ.exe（若有）
echo   4. 再按任意键重试
echo.
pause

:retry
taskkill /IM TBH_CQ.exe /F >nul 2>&1

if not exist "C:\Users\19173\Desktop\TBH_CQ" (
    echo.
    echo [OK] Desktop\TBH_CQ 已不存在。
    goto :done
)

rem 先删子目录（若还有残留）
if exist "C:\Users\19173\Desktop\TBH_CQ\Build" rmdir /S /Q "C:\Users\19173\Desktop\TBH_CQ\Build" 2>nul
if exist "C:\Users\19173\Desktop\TBH_CQ\Library" rmdir /S /Q "C:\Users\19173\Desktop\TBH_CQ\Library" 2>nul

rmdir /S /Q "C:\Users\19173\Desktop\TBH_CQ" 2>nul
if exist "C:\Users\19173\Desktop\TBH_CQ" (
    echo.
    echo [FAIL] 仍被占用。请关闭资源管理器里选中的 TBH_CQ 窗口后，
    echo        在本窗口再按任意键重试；或注销/重启后再删空文件夹。
    pause
    goto :retry
)

echo.
echo [OK] 已删除 C:\Users\19173\Desktop\TBH_CQ

:done
echo.
pause
