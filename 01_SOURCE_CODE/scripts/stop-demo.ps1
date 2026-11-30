$ErrorActionPreference = "SilentlyContinue"

Write-Host "[WMS Demo] Dang dung Backend API tren cong 5000..." -ForegroundColor Cyan
$ports = @(5000)
$stoppedCount = 0

foreach ($port in $ports) {
    $conns = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
    foreach ($c in $conns) {
        if ($c.OwningProcess -gt 0) {
            Stop-Process -Id $c.OwningProcess -Force -ErrorAction SilentlyContinue
            $stoppedCount++
            Write-Host "[WMS Demo] Da dung tien trinh PID $($c.OwningProcess) tren cong $port." -ForegroundColor Green
        }
    }
}

if ($stoppedCount -eq 0) {
    Write-Host "[WMS Demo] Cong 5000 da trong." -ForegroundColor Yellow
}

Write-Host "[WMS Demo] Giu nguyen PostgreSQL 16 (cong 5432) an toan du lieu." -ForegroundColor Cyan
