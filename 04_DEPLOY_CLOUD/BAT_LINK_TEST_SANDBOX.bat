@echo off
chcp 65001 >nul
title WMS Sandbox - Bat Link Test Tailscale
echo ============================================================
echo   DANG KHOI DONG WMS SANDBOX (CONG 5001) + TAILSCALE FUNNEL
echo   (Du lieu chinh cong 5000 / wms_demo_db duoc bao ve 100%%)
echo ============================================================
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%LOCALAPPDATA%\WmsDemo\autostart_sandbox_launcher.ps1"
echo.
echo ============================================================
echo   XONG! Ban co the dong cua so nay (Sandbox van chay nen).
echo   Link gui nguoi test: https://desktop-g3tfhno.tail5770a6.ts.net
echo ============================================================
pause
