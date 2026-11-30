@echo off
chcp 65001 >nul
title WMS Sandbox - Tat Link & Go Tu Dong Chay
echo ============================================================
echo   DANG TAT LINK CONG KHAI VA GO TU DONG CHAY KHI MO MAY...
echo ============================================================
echo.
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$p = [System.IO.File]::ReadAllText((Join-Path $env:LOCALAPPDATA 'WmsDemo\sandbox_script_path.txt'), [System.Text.Encoding]::UTF8).Trim(); $dir = Split-Path -Parent $p; & (Join-Path $dir 'remove_autostart_sandbox.ps1')"
echo.
echo ============================================================
echo   HOAN TAT!
echo ============================================================
pause
