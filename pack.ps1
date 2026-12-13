$ProgressPreference = 'SilentlyContinue'
$base = $PSScriptRoot
$zip = Join-Path $base "CadAiAssistant-v1.0.0.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }

$filesToZip = @(
    (Join-Path $base "Install.bat"),
    (Join-Path $base "Uninstall.bat"),
    (Join-Path $base "setup.ps1"),
    (Join-Path $base "README.md"),
    (Join-Path $base "README.ar.md"),
    (Join-Path $base "LICENSE"),
    (Join-Path $base "bundle")
)

Compress-Archive -Path $filesToZip -DestinationPath $zip -CompressionLevel Optimal
$item = Get-Item $zip
Write-Host "ZIP Created: $($item.FullName) - $($item.Length) bytes"
