@echo off
title CAD AI Assistant Uninstaller
powershell -NoProfile -ExecutionPolicy Bypass -Command "$target = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\CadAiAssistant.bundle'; if (Test-Path $target) { Remove-Item -Path $target -Recurse -Force; Write-Host 'Uninstalled successfully!' -ForegroundColor Green } else { Write-Host 'Plugin not found.' -ForegroundColor Yellow }"
pause
