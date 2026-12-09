@echo off
chcp 65001 >nul
setlocal
echo.
echo   ==== 关闭 Windows 截图接管 ====
echo.
for /f "tokens=3" %%a in ('reg query "HKCU\Control Panel\Keyboard" /v PrintScreenKeyForSnippingEnabled 2^>nul ^| findstr PrintScreenKeyForSnippingEnabled') do set BEFORE=%%a
if "%BEFORE%"=="" set BEFORE=（未设置）
echo   当前值：%BEFORE%
reg add "HKCU\Control Panel\Keyboard" /v PrintScreenKeyForSnippingEnabled /t REG_DWORD /d 0 /f >nul
if errorlevel 1 (
  echo   写入失败。
  echo.
  pause
  exit /b 1
)
echo   已设为 0 —— 按 PrtSc 不再弹出系统截图工具。
echo.
echo   说明：
echo     1. 深度沟通的 PrtSc 不受这个开关影响，能正常截图。
echo     2. 系统截图没有消失，Win+Shift+S 随时可用。
echo     3. 想还原，双击同目录的「恢复Windows截图接管（双击启动）.bat」。
echo.
pause