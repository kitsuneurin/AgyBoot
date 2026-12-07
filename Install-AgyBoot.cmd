@echo off
chcp 65001 >nul
echo [AgyBoot] 正在运行快捷方式接管程序...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\integrate.ps1" -Action Install -AppRoot "%~dp0."
pause
