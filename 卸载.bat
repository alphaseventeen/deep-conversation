@echo off
chcp 936 >nul
setlocal
cd /d "%~dp0"
echo.
echo   ==================== ж�� ��ȹ�ͨ ====================
echo.
echo   ���ɾ������������
echo     1) DSH ������Ĳ���Ǽ�
echo     2) node_modules ���������ӣ�ֻɾ���ӣ�
echo.
echo   ���ļ��У��� plugin\������ͼ��config.json �����ᶯ��
echo   ����װ������˫�� ��ȹ�ͨ.exe ���ɣ������Լ��ӻ�ȥ��
echo.
echo   ======================================================
echo.
set "ans="
set /p "ans=  ȷ��ж�������� YES �ٻس���ֱ�ӻس���ȡ������"
if /i not "%ans%"=="YES" goto :cancel
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0uninstall.ps1"
echo.
pause
exit /b 0
:cancel
echo.
echo   ��ȡ����ʲô��û�ġ�
echo.
pause
exit /b 1
