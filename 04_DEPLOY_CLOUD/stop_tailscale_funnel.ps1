<#
.SYNOPSIS
    Tắt link công khai Tailscale Funnel ngay lập tức sau khi khách test xong.
#>
$ErrorActionPreference = 'Stop'
$tailscale = 'C:\Program Files\Tailscale\tailscale.exe'
if (-not (Test-Path $tailscale)) {
    Write-Host "Không tìm thấy Tailscale tại '$tailscale'." -ForegroundColor Yellow
    exit 0
}

Write-Host '=== Đang tắt Tailscale Funnel (ngắt truy cập từ bên ngoài) ===' -ForegroundColor Cyan
& $tailscale funnel --https=443 off 2>&1
& $tailscale funnel reset 2>&1
& $tailscale funnel status 2>&1
Write-Host 'ĐÃ TẮT LINK TAILSCALE FUNNEL THÀNH CÔNG!' -ForegroundColor Green
