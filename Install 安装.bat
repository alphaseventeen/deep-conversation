@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo.
echo   Deep Conversation 深度沟通 - Install 安装
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
echo.
pause
