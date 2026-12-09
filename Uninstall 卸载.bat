@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
echo.
echo   ==================== 卸载深度沟通 ====================
echo.
echo   将会删除：
echo     1) DSH 配置里的插件登记
echo     2) node_modules 里的链接（只删链接）
echo.
echo   本文件夹里的 plugin\、图标、config.json 都不会动。
echo   想重装：再双击 Deep Conversation 深度沟通.exe 即可自动接回去。
echo.
echo   ======================================================
echo.
set "ans="
set /p "ans=  确认卸载请输入 YES 再回车（直接回车取消）："
if /i not "%ans%"=="YES" goto :cancel
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0uninstall.ps1"
echo.
pause
exit /b 0
:cancel
echo.
echo   已取消，什么都没改。
echo.
pause
exit /b 1