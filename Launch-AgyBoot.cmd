@echo off
chcp 65001 >nul
cd /d "%~dp0"
if exist "%~dp0AgyBoot.exe" (
    start "" "%~dp0AgyBoot.exe" %*
) else if exist "%~dp0bin\Release\net8.0-windows\AgyBoot.exe" (
    start "" "%~dp0bin\Release\net8.0-windows\AgyBoot.exe" %*
) else (
    echo [AgyBoot] 尚未编译，正在通过 dotnet run 启动...
    dotnet run -c Release -- %*
)
