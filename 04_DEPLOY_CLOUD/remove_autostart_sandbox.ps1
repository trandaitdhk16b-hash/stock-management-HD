<#
.SYNOPSIS
    Tắt chế độ tự khởi động WMS Sandbox khi mở máy Windows VÀ tắt luôn link Tailscale Funnel công khai.
#>
$ErrorActionPreference = 'Stop'

$startupDir = [Environment]::GetFolderPath('Startup')
$shortcutPath = Join-Path $startupDir 'WMS_Sandbox_AutoStart.lnk'
$tailscale = 'C:\Program Files\Tailscale\tailscale.exe'

if (Test-Path $shortcutPath) {
    Remove-Item -Path $shortcutPath -Force
    Write-Host "Da go tu dong khoi dong cung Windows: $shortcutPath" -ForegroundColor Green
} else {
    Write-Host 'Che do tu dong khoi dong da duoc go tu truoc.' -ForegroundColor Yellow
}

if (Test-Path $tailscale) {
    Write-Host 'Dang tat Tailscale Funnel cong khai...' -ForegroundColor Cyan
    & $tailscale funnel --https=443 off 2>&1
    & $tailscale funnel status 2>&1
}

Write-Host 'HOAN TAT! Khi mo may lan sau, Sandbox & link cong khai se khong tu bat nua.' -ForegroundColor Green
