param(
    [ValidateSet("Install", "Restore", "Status")]
    [string]$Action = "Status",
    [string]$AppRoot = ""
)

if (-not $AppRoot) {
    $AppRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
}

$AppRoot = (Resolve-Path $AppRoot).Path

$AgyBootExe = Join-Path $AppRoot "AgyBoot.exe"
if (-not (Test-Path $AgyBootExe)) {
    $AgyBootExe = Join-Path $AppRoot "bin\Release\net8.0-windows\AgyBoot.exe"
}

if (-not (Test-Path $AgyBootExe)) {
    Write-Error "找不到 AgyBoot.exe，请先执行 dotnet build -c Release 或将其放在项目根目录。"
    exit 1
}

$IntegrationDir = Join-Path $AppRoot ".integration"
$BackupDir = Join-Path $IntegrationDir "backups"
$StateFile = Join-Path $IntegrationDir "state.json"

[void](New-Item -ItemType Directory -Force -Path $BackupDir)

$WScriptShell = New-Object -ComObject WScript.Shell

function Get-AntigravityShortcuts {
    $desktop = [Environment]::GetFolderPath('Desktop')
    $programs = [Environment]::GetFolderPath('Programs')
    $candidates = @(
        (Join-Path $desktop "Antigravity.lnk"),
        (Join-Path $programs "Antigravity.lnk"),
        (Join-Path $programs "Antigravity\Antigravity.lnk")
    ) | Where-Object { $_ -and (Test-Path $_) }
    return @($candidates | Select-Object -Unique)
}

if ($Action -eq "Install") {
    Write-Host "[AgyBoot] 开始接管 Antigravity 启动入口..." -ForegroundColor Cyan
    $shortcuts = Get-AntigravityShortcuts

    if ($shortcuts.Count -eq 0) {
        Write-Warning "未在桌面或开始菜单发现 Antigravity.lnk"
        exit 0
    }

    $stateList = @()
    if (Test-Path $StateFile) {
        try {
            $existing = Get-Content -Path $StateFile -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($existing) {
                $stateList = @($existing)
            }
        } catch { }
    }

    $added = 0
    foreach ($lnk in $shortcuts) {
        $sh = $WScriptShell.CreateShortcut($lnk)
        $oldTarget = $sh.TargetPath
        $oldIcon = $sh.IconLocation

        if ($oldTarget -like "*AgyBoot.exe*") {
            Write-Host "  [跳过] 已由 AgyBoot 接管: $lnk" -ForegroundColor Yellow
            continue
        }

        # 备份原始快捷方式
        $fileName = [System.IO.Path]::GetFileName($lnk)
        $backupPath = Join-Path $BackupDir "$fileName.bak"
        if (Test-Path $backupPath) {
            $stamp = (Get-Date).ToString("yyyyMMddHHmmss")
            $backupPath = Join-Path $BackupDir "$fileName.$stamp.bak"
        }
        Copy-Item -Path $lnk -Destination $backupPath -Force

        $sha256 = (Get-FileHash -Path $lnk -Algorithm SHA256).Hash

        # 保持图标来自原有的 Antigravity.exe
        $iconToUse = if ($oldIcon) { $oldIcon } else { "$oldTarget,0" }

        # 重定向到 AgyBoot
        $sh.TargetPath = $AgyBootExe
        $sh.WorkingDirectory = $AppRoot
        $sh.IconLocation = $iconToUse
        $sh.Save()

        Write-Host "  [成功替换] $lnk -> $AgyBootExe" -ForegroundColor Green

        $stateList = @($stateList | Where-Object { $_.Path -ne $lnk })
        $stateList += [PSCustomObject]@{
            Path = $lnk
            BackupPath = $backupPath
            OriginalTarget = $oldTarget
            SHA256 = $sha256
            InstalledAt = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
        }
        $added++
    }

    if ($added -gt 0) {
        ConvertTo-Json -InputObject @($stateList) -Depth 4 | Set-Content -Path $StateFile -Encoding UTF8
    }
    Write-Host "[AgyBoot] 接管完成！现在双击桌面或开始菜单中的 Antigravity 即可触发动画启动。" -ForegroundColor Green
    exit 0
}

if ($Action -eq "Restore") {
    Write-Host "[AgyBoot] 正在还原原始快捷方式..." -ForegroundColor Cyan

    if (-not (Test-Path $StateFile)) {
        Write-Warning "未找到安装记录文件 $StateFile"
        exit 0
    }

    $states = @(Get-Content -Path $StateFile -Raw -Encoding UTF8 | ConvertFrom-Json)
    foreach ($item in $states) {
        if ($item.BackupPath -and (Test-Path $item.BackupPath)) {
            Copy-Item -Path $item.BackupPath -Destination $item.Path -Force
            Write-Host "  [已恢复] $($item.Path)" -ForegroundColor Green
        }
    }

    Remove-Item -Path $StateFile -Force -ErrorAction SilentlyContinue
    Write-Host "[AgyBoot] 全部快捷方式已无损还原为官方原生配置！" -ForegroundColor Green
    exit 0
}

if ($Action -eq "Status") {
    $shortcuts = Get-AntigravityShortcuts
    foreach ($lnk in $shortcuts) {
        $sh = $WScriptShell.CreateShortcut($lnk)
        Write-Host "$lnk -> $($sh.TargetPath)"
    }
}
