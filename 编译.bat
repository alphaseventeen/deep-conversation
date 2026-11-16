@echo off
chcp 936 >nul
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo 找不到 csc.exe，请确认装了 .NET Framework 4.x
  pause
  exit /b 1
)
taskkill /IM 深度沟通.exe /F >nul 2>nul
taskkill /IM 深度沟通控制台.exe /F >nul 2>nul
echo 正在编译 深度沟通.exe ...
"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /out:"深度沟通.exe" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "src\DeepTalk.cs"
if errorlevel 1 goto fail
echo 正在编译 深度沟通控制台.exe ...
"%CSC%" /nologo /target:winexe /codepage:65001 /optimize+ /out:"深度沟通控制台.exe" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "src\Console.cs"
if errorlevel 1 goto fail
echo.
echo 编译完成：深度沟通.exe 与 深度沟通控制台.exe
pause
exit /b 0
:fail
echo.
echo 编译失败，看上面的报错。
pause
exit /b 1