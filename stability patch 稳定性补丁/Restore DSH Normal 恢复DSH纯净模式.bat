@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Restore DSH Normal 恢复DSH纯净模式.ps1"
echo.
pause
