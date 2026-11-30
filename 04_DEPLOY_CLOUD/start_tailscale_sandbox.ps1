<#
.SYNOPSIS
    Khởi chạy độc lập Bản Sandbox (cổng 5001 -> DB cách ly wms_guest_test_db) và bật Tailscale Funnel HTTPS cố định.
    - Hỗ trợ chạy tự động khi mở máy Windows (Startup) hoặc chạy thủ công.
    - Chạy ĐỘC LẬP ngoài phiên chat Antigravity (không bị sập khi Antigravity đóng/khởi động lại).
    - CHỈ mở hộp cát wms_guest_test_db (cổng 5001); KHÔNG BAO GIỜ mở DB chính wms_demo_db (cổng 5000).
    - KHÔNG xóa hay reset dữ liệu Sandbox (dữ liệu khách test được giữ nguyên qua các lần tắt/mở máy).
    - Chống lỗi NativeCommandError của PowerShell 5.1 khi pg_ctl / tailscale ghi cảnh báo ra stderr lúc vừa bật PC.
#>
$ErrorActionPreference = 'Continue'

$repoRoot   = Split-Path -Parent $PSScriptRoot
$apiDir     = Join-Path $repoRoot '01_SOURCE_CODE\backend\WmsDemo.Api'
$apiDll     = Join-Path $apiDir 'bin\Release\net8.0\WmsDemo.Api.dll'
$dotnet     = "$env:LOCALAPPDATA\Programs\dotnet\dotnet.exe"
$pgBin      = 'C:\Users\Tran Dai\AppData\Local\Programs\pgsql16\bin'
$pgCtl      = Join-Path $pgBin 'pg_ctl.exe'
$pgIsReady  = Join-Path $pgBin 'pg_isready.exe'
$pgData     = 'C:\Users\Tran Dai\AppData\Local\WmsDemo\pgdata'
$tailscale  = 'C:\Program Files\Tailscale\tailscale.exe'
$stateDir   = Join-Path $env:LOCALAPPDATA 'WmsDemo'
$secretFile = Join-Path $stateDir 'sandbox_jwt_secret.txt'
$logFile    = Join-Path $stateDir 'sandbox_autostart.log'

New-Item -ItemType Directory -Path $stateDir -Force | Out-Null

function Write-Log {
    param([string]$Message, [string]$Color = 'White')
    $ts = (Get-Date).ToString('yyyy-MM-dd HH:mm:ss')
    $line = "[$ts] $Message"
    Add-Content -Path $logFile -Value $line -Encoding UTF8
    Write-Host $line -ForegroundColor $Color
}

function Test-PostgresReady {
    & $pgIsReady -h 127.0.0.1 -p 5432 2>$null | Out-Null
    return ($LASTEXITCODE -eq 0)
}

try {
    Write-Log '=== BAT DAU KHOI CHAY WMS SANDBOX (5001) + TAILSCALE FUNNEL ===' 'Cyan'

    if (-not (Test-Path $tailscale)) {
        throw "Chưa tìm thấy Tailscale tại '$tailscale'. Vui lòng cài đặt Tailscale for Windows trước."
    }
    if (-not (Test-Path $apiDll)) {
        throw "Chưa tìm thấy '$apiDll'. Hãy build bản Release trước."
    }

    # 1. Đảm bảo PostgreSQL 16 đang chạy & chấp nhận kết nối (không crash khi pg_ctl cảnh báo stderr lúc boot)
    if (Test-PostgresReady) {
        Write-Log '1. PostgreSQL 16 dang chay san (accepting connections)' 'Green'
    } else {
        Write-Log '1. Khoi dong PostgreSQL 16 (doc lap)...' 'Cyan'
        $pgLogPath = Join-Path $stateDir 'postgres.log'
        Start-Process -FilePath $pgCtl -ArgumentList "start -D `"$pgData`" -l `"$pgLogPath`"" -WindowStyle Hidden | Out-Null

        $pgUp = $false
        for ($i = 1; $i -le 30; $i++) {
            Start-Sleep -Seconds 1
            if (Test-PostgresReady) {
                $pgUp = $true
                Write-Log "   PostgreSQL 16 da san sang sau ${i}s (accepting connections)" 'Green'
                break
            }
        }
        if (-not $pgUp) {
            throw 'PostgreSQL 16 không sẵn sàng trên 127.0.0.1:5432 sau 30 giây. Kiểm tra postgres.log.'
        }
    }

    # 2. Đọc/sinh khóa JWT riêng cho Sandbox (lưu ngoài repo để bảo mật)
    if (-not (Test-Path $secretFile)) {
        $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        $buf = New-Object byte[] 48
        $rng.GetBytes($buf)
        [Convert]::ToBase64String($buf) | Set-Content -Path $secretFile -NoNewline
    }
    $jwtSecret = (Get-Content -Path $secretFile -Raw).Trim()

    # 3. Đảm bảo Sandbox API cổng 5001 (wms_guest_test_db) đang chạy độc lập
    $sandboxUp = $false
    try {
        $h = Invoke-RestMethod 'http://127.0.0.1:5001/api/v1/health' -TimeoutSec 2 -ErrorAction Stop
        if ($h.status -eq 'HEALTHY') { $sandboxUp = $true }
    } catch { }

    if (-not $sandboxUp) {
        Write-Log '2. Khoi dong WMS Sandbox (127.0.0.1:5001 -> wms_guest_test_db)...' 'Cyan'
        $oldUrls = $env:ASPNETCORE_URLS
        $oldConn = $env:ConnectionStrings__DefaultConnection
        $oldJwt  = $env:Jwt__SecretKey
        try {
            $env:ASPNETCORE_URLS = 'http://127.0.0.1:5001'
            $env:ConnectionStrings__DefaultConnection = 'Host=127.0.0.1;Port=5432;Database=wms_guest_test_db;Username=postgres;Password=wms_demo_local_only'
            $env:Jwt__SecretKey = $jwtSecret
            $proc = Start-Process -FilePath $dotnet -ArgumentList "`"$apiDll`"" -WorkingDirectory $apiDir -WindowStyle Hidden -PassThru
            Write-Log "   Da bat tien trinh Sandbox PID=$($proc.Id), dang cho API san sang..." 'Cyan'
        } finally {
            $env:ASPNETCORE_URLS = $oldUrls
            $env:ConnectionStrings__DefaultConnection = $oldConn
            $env:Jwt__SecretKey = $oldJwt
        }

        for ($i = 1; $i -le 20; $i++) {
            Start-Sleep -Seconds 1
            try {
                $h = Invoke-RestMethod 'http://127.0.0.1:5001/api/v1/health' -TimeoutSec 3 -ErrorAction Stop
                if ($h.status -eq 'HEALTHY') {
                    $sandboxUp = $true
                    Write-Log "   SANDBOX_5001: HEALTHY (DB=$($h.database.connected))" 'Green'
                    break
                }
            } catch { }
        }
        if (-not $sandboxUp) {
            throw 'Sandbox 5001 không phản hồi HEALTHY sau 20 giây.'
        }
    } else {
        Write-Log '2. WMS Sandbox (127.0.0.1:5001) dang chay san (HEALTHY)' 'Green'
    }

    # 4. Chờ Tailscale kết nối mạng (hữu ích khi vừa bật máy Windows) rồi bật Funnel 5001
    Write-Log '3. Kiem tra ket noi Tailscale & bat Funnel (--bg 5001)...' 'Cyan'
    $tsReady = $false
    for ($i = 1; $i -le 30; $i++) {
        try {
            $stJson = & $tailscale status --json 2>$null
            if ($stJson) {
                $st = $stJson | ConvertFrom-Json
                if ($st.BackendState -eq 'Running') {
                    $tsReady = $true
                    break
                }
            }
        } catch { }
        Start-Sleep -Seconds 3
    }

    if (-not $tsReady) {
        Write-Log 'CANH BAO: Tailscale chua chuyen sang Running sau 90 giay (kiem tra mang Internet).' 'Yellow'
    } else {
        $funnelOut = (& $tailscale funnel --bg 5001 2>&1 | ForEach-Object { "$_" }) -join ' | '
        Write-Log "   Funnel activate: $funnelOut" 'Green'
        $statusOut = (& $tailscale funnel status 2>&1 | ForEach-Object { "$_" }) -join ' | '
        Write-Log "4. Trang thai Funnel: $statusOut" 'Green'
    }

    Write-Log '=== HOAN TAT! LINK CO DINH: https://desktop-g3tfhno.tail5770a6.ts.net ===' 'Green'
} catch {
    Write-Log "LOI NGHIEM TRONG: $($_.Exception.Message)" 'Red'
    exit 1
}
