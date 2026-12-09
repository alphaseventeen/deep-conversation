@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Disable DSH Throttling 关闭DSH降频模式.ps1"
echo.
pause
