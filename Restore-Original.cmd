@echo off
chcp 65001 >nul
echo [AgyBoot] 正在还原原始快捷方式...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\integrate.ps1" -Action Restore -AppRoot "%~dp0."
pause
