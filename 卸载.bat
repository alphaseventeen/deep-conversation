@echo off
chcp 936 >nul
setlocal
cd /d "%~dp0"
echo.
echo   ==================== 卸载 深度沟通 ====================
echo.
echo   这会删掉两样东西：
echo     1) DSH 配置里的插件登记
echo     2) node_modules 里那条链接（只删链接）
echo.
echo   本文件夹（含 plugin\）、截图、config.json 都不会动。
echo   想再装回来：双击 深度沟通.exe 即可，它会自己接回去。
echo.
echo   ======================================================
echo.
set "ans="
set /p "ans=  确认卸载请输入 YES 再回车（直接回车＝取消）："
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
