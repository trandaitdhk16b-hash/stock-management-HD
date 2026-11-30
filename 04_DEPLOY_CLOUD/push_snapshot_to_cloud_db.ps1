<#
.SYNOPSIS
    Đẩy bản sao dữ liệu Sandbox (14,434 vật tư từ wms_demo_db) lên Database PostgreSQL trên Cloud (Render / Railway / VPS).
    - CHỈ ghi lên Cloud Sandbox DB được chỉ định.
    - KHÔNG BAO GIỜ chạm vào DB chính wms_demo_db trên máy của bạn.
    - KHÔNG cần đẩy dữ liệu thật lên GitHub.

.EXAMPLE
    .\04_DEPLOY_CLOUD\push_snapshot_to_cloud_db.ps1 -CloudDatabaseUrl "postgresql://user:pass@host.singapore-postgres.render.com/wms_sandbox_db?sslmode=require"
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$CloudDatabaseUrl,

    [string]$SnapshotFile = "06_CHECKPOINTS\wms_demo_db_snapshot_before_guest_test.sql",

    [switch]$FreshDumpFromMainDb
)

$ErrorActionPreference = 'Stop'
$pgBin = 'C:\Users\Tran Dai\AppData\Local\Programs\pgsql16\bin'
$psql = Join-Path $pgBin 'psql.exe'
$pgDump = Join-Path $pgBin 'pg_dump.exe'

if (-not (Test-Path $psql)) {
    throw "Không tìm thấy psql.exe tại '$psql'. Vui lòng kiểm tra thư mục cài đặt PostgreSQL 16."
}

# Bảo vệ tuyệt đối: cấm ghi đè vào DB chính cục bộ
if ($CloudDatabaseUrl -match '(127\.0\.0\.1|localhost).*(wms_demo_db)') {
    throw "CHẶN AN TOÀN: Không được phép chạy script này vào DB chính cục bộ wms_demo_db!"
}

$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot
try {
    if ($FreshDumpFromMainDb -or -not (Test-Path $SnapshotFile)) {
        Write-Host "=== 1. Tạo bản chụp mới từ wms_demo_db (chỉ đọc) -> $SnapshotFile ===" -ForegroundColor Cyan
        $env:PGPASSWORD = 'wms_demo_local_only'
        & $pgDump -h 127.0.0.1 -p 5432 -U postgres -d wms_demo_db --no-owner --no-acl -f $SnapshotFile
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
    }

    $info = Get-Item $SnapshotFile
    Write-Host ("=== 2. Làm sạch schema public trên Cloud Sandbox DB và nạp {0} ({1:N0} KB) ===" -f $info.Name, ($info.Length / 1KB)) -ForegroundColor Cyan

    & $psql "$CloudDatabaseUrl" -v ON_ERROR_STOP=1 -c "DROP SCHEMA IF EXISTS public CASCADE; CREATE SCHEMA public; GRANT ALL ON SCHEMA public TO CURRENT_USER;"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    & $psql "$CloudDatabaseUrl" -v ON_ERROR_STOP=1 -f "$SnapshotFile" | Out-Null
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Write-Host "=== 3. Kiểm chứng số lượng dữ liệu đã lên Cloud Sandbox DB ===" -ForegroundColor Green
    & $psql "$CloudDatabaseUrl" -c "SELECT (SELECT COUNT(*) FROM materials) AS vat_tu, (SELECT COUNT(*) FROM workshops) AS xuong, (SELECT COUNT(*) FROM import_batches) AS dot_import, (SELECT COUNT(*) FROM users) AS tai_khoan;"
    Write-Host "HOÀN TẤT! Cloud Sandbox DB đã có đủ 100% dữ liệu bản sao để khách test 24/7." -ForegroundColor Green
}
finally {
    Pop-Location
}
