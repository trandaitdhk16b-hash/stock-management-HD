param(
    [switch]$Foreground
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceRoot = Split-Path -Parent $scriptDir
$repoRoot = Split-Path -Parent $sourceRoot

$env:Path = "$env:LOCALAPPDATA\Programs\dotnet;$env:LOCALAPPDATA\Programs\pgsql16\bin;$env:Path"

Write-Host "[WMS Demo] 1/5 Kiem tra PostgreSQL 16 (127.0.0.1:5432)..." -ForegroundColor Cyan
$pgdata = Join-Path $env:LOCALAPPDATA "WmsDemo\pgdata"
$pglog = Join-Path $env:LOCALAPPDATA "WmsDemo\postgres.log"
$pgListening = Get-NetTCPConnection -LocalPort 5432 -State Listen -ErrorAction SilentlyContinue
if (-not $pgListening) {
    if (-not (Test-Path $pgdata)) {
        throw "Khong tim thay thu muc PGDATA tai $pgdata"
    }
    Remove-Item (Join-Path $pgdata "postmaster.pid") -ErrorAction SilentlyContinue
    Start-Process -FilePath "postgres.exe" -ArgumentList "-D `"$pgdata`"" -RedirectStandardError $pglog -WindowStyle Hidden | Out-Null
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Milliseconds 250
        if (Get-NetTCPConnection -LocalPort 5432 -State Listen -ErrorAction SilentlyContinue) { break }
    }
    if (-not (Get-NetTCPConnection -LocalPort 5432 -State Listen -ErrorAction SilentlyContinue)) {
        throw "Khong the khoi dong PostgreSQL 16 tren cong 5432."
    }
    Write-Host "[WMS Demo] Da khoi dong PostgreSQL 16 thanh cong." -ForegroundColor Green
} else {
    Write-Host "[WMS Demo] PostgreSQL 16 dang chay san tai cong 5432." -ForegroundColor Green
}

Write-Host "[WMS Demo] 2/5 Kiem tra schema 07_DATABASE_UD (orders, import_batches, duplicate_material_queue, pending_code_materials & v_the_kho_tong)..." -ForegroundColor Cyan
$env:PGPASSWORD = "wms_demo_local_only"
$schemaCheckSql = "SELECT CASE WHEN to_regclass('public.orders') IS NOT NULL AND to_regclass('public.v_the_kho_tong') IS NOT NULL AND to_regclass('public.import_batches') IS NOT NULL AND to_regclass('public.duplicate_material_queue') IS NOT NULL AND to_regclass('public.pending_code_materials') IS NOT NULL AND to_regclass('public.material_plant_profiles') IS NOT NULL AND to_regclass('public.v_purchase_order_below_min') IS NOT NULL THEN 'OK' ELSE 'MISSING' END;"
$schemaStatus = (& psql.exe -h 127.0.0.1 -p 5432 -U postgres -d wms_demo_db -tAc $schemaCheckSql 2>$null)
$schemaCheckExit = $LASTEXITCODE
if ($schemaCheckExit -ne 0 -or [string]::IsNullOrWhiteSpace($schemaStatus) -or $schemaStatus.Trim() -ne "OK") {
    $initSqlRel = "02_DATABASE\migrations\001_init_07db_core.sql"
    $seedSqlRel = "02_DATABASE\seed_demo\002_seed_07db_demo.sql"
    Write-Host "[WMS Demo] Schema chua cap nhat (thieu orders, v_the_kho_tong, import_batches, duplicate_material_queue hoac pending_code_materials) - tu dong apply 001_init_07db_core.sql & 002_seed_07db_demo.sql..." -ForegroundColor Yellow
    Push-Location $repoRoot
    try {
        & psql.exe -v ON_ERROR_STOP=1 -h 127.0.0.1 -p 5432 -U postgres -d wms_demo_db -f $initSqlRel
        if ($LASTEXITCODE -ne 0) { throw "Apply 001_init_07db_core.sql that bai." }
        & psql.exe -v ON_ERROR_STOP=1 -h 127.0.0.1 -p 5432 -U postgres -d wms_demo_db -f $seedSqlRel
        if ($LASTEXITCODE -ne 0) { throw "Apply 002_seed_07db_demo.sql that bai." }
    } finally {
        Pop-Location
    }
    Write-Host "[WMS Demo] Da cap nhat schema 07_DATABASE_UD & seed demo thanh cong." -ForegroundColor Green
} else {
    Write-Host "[WMS Demo] Schema 07_DATABASE_UD (orders, import_batches, duplicate_material_queue, pending_code_materials & v_the_kho_tong) da san sang." -ForegroundColor Green
}

Write-Host "[WMS Demo] 3/5 Dong bo Frontend build (neu co) vao WmsDemo.Api/wwwroot..." -ForegroundColor Cyan
$frontendDist = Join-Path $sourceRoot "frontend\dist"
$backendRoot = Join-Path $sourceRoot "backend"
$apiProject = Join-Path $backendRoot "WmsDemo.Api\WmsDemo.Api.csproj"
$wwwroot = Join-Path $backendRoot "WmsDemo.Api\wwwroot"
if (Test-Path (Join-Path $frontendDist "index.html")) {
    New-Item -ItemType Directory -Path $wwwroot -Force | Out-Null
    Get-ChildItem -Path $wwwroot -Force | Remove-Item -Recurse -Force
    Copy-Item -Path (Join-Path $frontendDist "*") -Destination $wwwroot -Recurse -Force
    Write-Host "[WMS Demo] Da copy frontend/dist/* -> WmsDemo.Api/wwwroot/" -ForegroundColor Green
} else {
    Write-Host "[WMS Demo] Chua co frontend/dist/index.html - bo qua copy static assets." -ForegroundColor Yellow
}

Write-Host "[WMS Demo] 4/5 Dung tien trinh cu tren cong 5000 (neu co) & build Backend .NET 8..." -ForegroundColor Cyan
$existing5000 = Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue
foreach ($conn in $existing5000) {
    if ($conn.OwningProcess -gt 0) {
        Stop-Process -Id $conn.OwningProcess -Force -ErrorAction SilentlyContinue
    }
}

dotnet build $apiProject -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet build that bai." }

$apiDll = Join-Path $backendRoot "WmsDemo.Api\bin\Release\net8.0\WmsDemo.Api.dll"
Write-Host "[WMS Demo] 5/5 Khoi chay WmsDemo.Api tai http://localhost:5000 ..." -ForegroundColor Cyan

if ($Foreground) {
    dotnet $apiDll
} else {
    $proc = Start-Process -FilePath "dotnet" -ArgumentList "`"$apiDll`"" -WorkingDirectory (Join-Path $backendRoot "WmsDemo.Api") -PassThru -WindowStyle Hidden
    $ready = $false
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Milliseconds 250
        try {
            $health = Invoke-RestMethod -Uri "http://127.0.0.1:5000/api/v1/health" -Method Get -TimeoutSec 2
            if ($health.status -eq "HEALTHY") { $ready = $true; break }
        } catch {}
    }
    if (-not $ready) { throw "WmsDemo.Api khong phan hoi /api/v1/health." }
    Write-Host "[WMS Demo] SAN SANG! Truy cap Web Demo tai: http://localhost:5000 (PID=$($proc.Id))" -ForegroundColor Green
}
