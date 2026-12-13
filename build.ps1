$ErrorActionPreference = "Stop"
$baseDir = $PSScriptRoot
$proj = Join-Path $baseDir "CadAiAssistant.csproj"
$rootDll = Join-Path $baseDir "CadAiAssistant.dll"
$bundleContents = Join-Path $baseDir "bundle\CadAiAssistant.bundle\Contents"
$bundleNet48 = Join-Path $bundleContents "net48\CadAiAssistant.dll"
$bundleNet8 = Join-Path $bundleContents "net8\CadAiAssistant.dll"

New-Item -ItemType Directory -Path (Split-Path $bundleNet48) -Force | Out-Null
New-Item -ItemType Directory -Path (Split-Path $bundleNet8) -Force | Out-Null

# Remove old single-target root DLL inside bundle Contents so multi-target paths stay authoritative
$legacyBundleDll = Join-Path $bundleContents "CadAiAssistant.dll"
if (Test-Path $legacyBundleDll) { Remove-Item $legacyBundleDll -Force }

$builtNet48 = $false
$builtNet8 = $false

# 1. Try SDK-style dotnet build for net472 (AutoCAD 2020-2024 via NuGet AutoCAD.NET 23.1.0)
Write-Host "=== Building Target: net472 (AutoCAD 2020 - 2024) ===" -ForegroundColor Cyan
$assetsFile = Join-Path $baseDir "obj\project.assets.json"
$hasNugetCache = (Test-Path $assetsFile) -and ((Get-Content $assetsFile -Raw) -match 'AutoCAD\.NET')

if ($hasNugetCache) {
    & dotnet build $proj -c Release -f net472 --no-restore --nologo
    if ($LASTEXITCODE -eq 0) {
        $out472 = Join-Path $baseDir "bin\Release\net472\CadAiAssistant.dll"
        if (-not (Test-Path $out472)) { $out472 = Join-Path $baseDir "bin\x64\Release\net472\CadAiAssistant.dll" }
        if (Test-Path $out472) {
            Copy-Item $out472 $rootDll -Force
            Copy-Item $out472 $bundleNet48 -Force
            $builtNet48 = $true
            Write-Host "[OK] Built AutoCAD 2020-2024 (net472 / NuGet 23.1.0) -> Contents\net48\CadAiAssistant.dll" -ForegroundColor Green
        }
    }
}

# Fallback to local AutoCAD 2022 Roslyn build if offline without NuGet cache
if (-not $builtNet48) {
    $csc = "C:\Program Files\dotnet\sdk\8.0.425\Roslyn\bincore\csc.dll"
    $acad22 = "C:\Program Files\Autodesk\AutoCAD 2022"
    if ((Test-Path $csc) -and (Test-Path (Join-Path $acad22 "acdbmgd.dll"))) {
        Write-Host "[INFO] Offline fallback: compiling net48 leg using local AutoCAD 2022 assemblies..." -ForegroundColor Yellow
        $refs = @(
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Drawing.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Windows.Forms.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Web.Extensions.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Net.Http.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll",
            "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsFormsIntegration.dll",
            (Join-Path $acad22 "accoremgd.dll"),
            (Join-Path $acad22 "acdbmgd.dll"),
            (Join-Path $acad22 "acmgd.dll")
        )
        $refArgs = $refs | ForEach-Object { "/r:$_" }
        $src = Get-ChildItem (Join-Path $baseDir "src\*.cs") | ForEach-Object { $_.FullName }
        & dotnet exec $csc /target:library "/out:$rootDll" /platform:x64 /langversion:latest $refArgs $src
        if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
        Copy-Item $rootDll $bundleNet48 -Force
        $builtNet48 = $true
        Write-Host "[OK] Built net48 leg -> Contents\net48\CadAiAssistant.dll" -ForegroundColor Green
    } else {
        throw "Could not build net472/net48 target. Run 'dotnet restore' or install AutoCAD 2022+."
    }
}

# 2. Build net8.0-windows (AutoCAD 2025+) via NuGet 25.0.0 or local AutoCAD 2025
Write-Host "=== Building Target: net8.0-windows (AutoCAD 2025+) ===" -ForegroundColor Cyan
$acad25 = "C:\Program Files\Autodesk\AutoCAD 2025"
if ($hasNugetCache) {
    & dotnet build $proj -c Release -f net8.0-windows --no-restore --nologo
    if ($LASTEXITCODE -eq 0) {
        $outNet8 = Join-Path $baseDir "bin\Release\net8.0-windows\CadAiAssistant.dll"
        if (-not (Test-Path $outNet8)) { $outNet8 = Join-Path $baseDir "bin\x64\Release\net8.0-windows\CadAiAssistant.dll" }
        if (Test-Path $outNet8) {
            Copy-Item $outNet8 $bundleNet8 -Force
            $builtNet8 = $true
            Write-Host "[OK] Built AutoCAD 2025+ (net8.0-windows / NuGet 25.0.1) -> Contents\net8\CadAiAssistant.dll" -ForegroundColor Green
        }
    } else {
        throw "net8.0-windows compilation failed!"
    }
} elseif (Test-Path (Join-Path $acad25 "acdbmgd.dll")) {
    & dotnet build $proj -c Release -f net8.0-windows -p:UseLocalAutoCAD2025Refs=true "-p:LocalAutoCAD2025Dir=$acad25" --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { throw "Local AutoCAD 2025 net8.0-windows compilation failed!" }
    $outNet8 = Join-Path $baseDir "bin\Release\net8.0-windows\CadAiAssistant.dll"
    if (Test-Path $outNet8) {
        Copy-Item $outNet8 $bundleNet8 -Force
        $builtNet8 = $true
        Write-Host "[OK] Built local AutoCAD 2025 (net8.0-windows) -> Contents\net8\CadAiAssistant.dll" -ForegroundColor Green
    }
} else {
    Write-Host "[WARN] Skipped net8 DLL (run 'dotnet restore' online or build via GitHub Actions for AutoCAD 2025+ binaries)." -ForegroundColor Yellow
}

Write-Host "[SUCCESS] Build complete (net48=$builtNet48, net8=$builtNet8)!" -ForegroundColor Green
