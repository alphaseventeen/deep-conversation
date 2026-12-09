@echo off
chcp 65001 >nul
setlocal
echo.
echo   ==== 恢复 Windows 截图接管 ====
echo.
for /f "tokens=3" %%a in ('reg query "HKCU\Control Panel\Keyboard" /v PrintScreenKeyForSnippingEnabled 2^>nul ^| findstr PrintScreenKeyForSnippingEnabled') do set BEFORE=%%a
if "%BEFORE%"=="" set BEFORE=（未设置）
echo   当前值：%BEFORE%
reg add "HKCU\Control Panel\Keyboard" /v PrintScreenKeyForSnippingEnabled /t REG_DWORD /d 1 /f >nul
if errorlevel 1 (
  echo   写入失败。
  echo.
  pause
  exit /b 1
)
echo   已恢复为 1 —— 按 PrtSc 由 Windows 截图工具接管。
echo.
echo   提醒：深度沟通的 PrtSc 截图不受影响，仍然可用。
echo.
pause