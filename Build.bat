@echo off
chcp 65001 >nul
echo ========================================================
echo    Building CAD AI Assistant (AutoCAD 2020 - 2025+)
echo ========================================================
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
echo.
pause
