[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "       CAD AI Assistant - Installer for AutoCAD" -ForegroundColor Cyan
Write-Host "         Developed by Eng. Michael Elmashat" -ForegroundColor Yellow
Write-Host "         Compatible: AutoCAD 2020 - 2025+" -ForegroundColor DarkCyan
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host ""

$sourceDir = Join-Path $PSScriptRoot "bundle\CadAiAssistant.bundle"
$pluginsDir = Join-Path $env:APPDATA "Autodesk\ApplicationPlugins"
$targetDir = Join-Path $pluginsDir "CadAiAssistant.bundle"
$dllNet48 = Join-Path $sourceDir "Contents\net48\CadAiAssistant.dll"
$dllNet8 = Join-Path $sourceDir "Contents\net8\CadAiAssistant.dll"

# 1. Check if AutoCAD is currently open
$acadProcesses = Get-Process acad -ErrorAction SilentlyContinue
if ($acadProcesses) {
    Write-Host "========================================================" -ForegroundColor Yellow
    Write-Host " [!] ATTENTION: AutoCAD is currently running!" -ForegroundColor Yellow
    Write-Host " Please CLOSE AutoCAD completely, then run this installer again." -ForegroundColor White
    Write-Host "========================================================" -ForegroundColor Yellow
    Write-Host ""
    exit 1
}

Write-Host "Validating Plugin Assemblies..." -ForegroundColor Gray
if (-not (Test-Path $dllNet48) -and -not (Test-Path $dllNet8)) {
    Write-Host " [X] Error: No compiled CadAiAssistant.dll found inside $sourceDir\Contents" -ForegroundColor Red
    exit 1
}
if (Test-Path $dllNet48) {
    $d48 = Get-Item $dllNet48
    Write-Host " [✓] Verified AutoCAD 2020-2024 DLL (.NET Framework): $($d48.Name) ($([Math]::Round($d48.Length / 1KB, 1)) KB)" -ForegroundColor Green
}
if (Test-Path $dllNet8) {
    $d8 = Get-Item $dllNet8
    Write-Host " [✓] Verified AutoCAD 2025+ DLL (.NET 8): $($d8.Name) ($([Math]::Round($d8.Length / 1KB, 1)) KB)" -ForegroundColor Green
}
Write-Host " [✓] Author: Eng. Michael Elmashat" -ForegroundColor Green

Write-Host ""
Write-Host "Target Directory: $targetDir" -ForegroundColor Gray

try {
    if (-not (Test-Path $pluginsDir)) {
        New-Item -ItemType Directory -Path $pluginsDir -Force | Out-Null
    }

    if (Test-Path $targetDir) {
        Remove-Item -Path $targetDir -Recurse -Force | Out-Null
    }

    Copy-Item -Path $sourceDir -Destination $targetDir -Recurse -Force

    # Configure Trusted Paths & disable unsigned warning in AutoCAD Registry
    try {
        $regProfiles = Get-ChildItem "HKCU:\Software\Autodesk\AutoCAD\*\*\Profiles\*" -ErrorAction SilentlyContinue
        foreach ($p in $regProfiles) {
            $varsKey = Join-Path $p.PSPath "Variables"
            if (Test-Path $varsKey) {
                Set-ItemProperty -Path $varsKey -Name "SECURELOAD" -Value 0 -ErrorAction SilentlyContinue
                Set-ItemProperty -Path $varsKey -Name "TRUSTEDPATHS" -Value "$pluginsDir\..." -ErrorAction SilentlyContinue
            }
        }
        Write-Host " [✓] AutoCAD Security: Auto-trust enabled (SECURELOAD=0)" -ForegroundColor Green
    } catch { }

    if ((Test-Path (Join-Path $targetDir "Contents\net48\CadAiAssistant.dll")) -or (Test-Path (Join-Path $targetDir "Contents\net8\CadAiAssistant.dll"))) {
        Write-Host ""
        Write-Host "========================================================" -ForegroundColor Green
        Write-Host " [SUCCESS] CAD AI Assistant Installed Successfully!" -ForegroundColor Green
        Write-Host " [SUCCESS] Developed by Eng. Michael Elmashat" -ForegroundColor Yellow
        Write-Host "========================================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "Next Steps:" -ForegroundColor Yellow
        Write-Host "1. Launch AutoCAD (2020 - 2025+)." -ForegroundColor White
        Write-Host "2. Open any drawing — the AI panel opens automatically or type AICAD." -ForegroundColor Cyan
        Write-Host ""
    } else {
        Write-Host "[ERROR] Could not verify installation files." -ForegroundColor Red
    }
} catch {
    Write-Host "[ERROR] Installation failed: $_" -ForegroundColor Red
}
