<#
.SYNOPSIS
    Sao lưu nhanh toàn bộ DB chính wms_demo_db vào thư mục 04_BACKUP/ (được .gitignore bảo vệ).
#>
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$backupDir = Join-Path $repoRoot '04_BACKUP'
New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$outFile = Join-Path $backupDir "wms_demo_db_$stamp.sql"
$pgDump = 'C:\Users\Tran Dai\AppData\Local\Programs\pgsql16\bin\pg_dump.exe'
$env:PGPASSWORD = 'wms_demo_local_only'

& $pgDump -h 127.0.0.1 -p 5432 -U postgres -d wms_demo_db --no-owner --no-acl -f $outFile
Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$info = Get-Item $outFile
Write-Host ("BACKUP_SUCCESS: {0} ({1:N0} KB)" -f $info.FullName, ($info.Length / 1KB)) -ForegroundColor Green
