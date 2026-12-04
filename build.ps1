# Build script for Windows 11 Jump List Customizer v1.0
# Uses the built-in Windows .NET Framework 4.x C# compiler (no Visual Studio or .NET SDK required).

param(
    [string]$Version = "1.0.0",
    [switch]$RegenerateIcon
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$srcDir = Join-Path $root "src"
$releaseDir = Join-Path $root "release"
$iconPath = Join-Path $srcDir "app.ico"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc. Please ensure .NET Framework 4.x is available."
}

if ($RegenerateIcon -or -not (Test-Path $iconPath)) {
    Write-Host "Generating application icon..." -ForegroundColor Cyan
    & powershell -ExecutionPolicy Bypass -File (Join-Path $srcDir "generate-icon.ps1") -OutputPath $iconPath
}

if (-not (Test-Path $releaseDir)) {
    New-Item -ItemType Directory -Path $releaseDir | Out-Null
}

$portableExe = Join-Path $releaseDir "JumpListCustomizer-$Version-portable.exe"
$rootExe = Join-Path $root "JumpListCustomizer.exe"
$setupExe = Join-Path $releaseDir "JumpListCustomizer-Setup-$Version.exe"
$stagingPayload = Join-Path $releaseDir "JumpListCustomizer.exe"

Write-Host "Compiling Jump List Customizer v$Version..." -ForegroundColor Cyan
& $csc /nologo /optimize+ /target:winexe `
    /out:"$stagingPayload" `
    /win32icon:"$iconPath" `
    /r:System.dll `
    /r:System.Core.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    /r:System.Web.Extensions.dll `
    (Join-Path $srcDir "Program.cs") `
    (Join-Path $srcDir "JumpListNative.cs") `
    (Join-Path $srcDir "ModernControls.cs") `
    (Join-Path $srcDir "AboutForm.cs") `
    (Join-Path $srcDir "MainForm.cs")

if ($LASTEXITCODE -ne 0) {
    throw "Failed to compile JumpListCustomizer.exe (exit code $LASTEXITCODE)."
}

Copy-Item -Path $stagingPayload -Destination $portableExe -Force

# Update root JumpListCustomizer.exe if not locked by a running instance
try {
    Copy-Item -Path $stagingPayload -Destination $rootExe -Force
} catch {
    Write-Warning "Could not overwrite $rootExe (it may currently be running). Release outputs in $releaseDir are up to date."
}

Write-Host "Compiling Windows Installer (JumpListCustomizer-Setup-$Version.exe)..." -ForegroundColor Cyan
& $csc /nologo /optimize+ /target:winexe `
    /out:"$setupExe" `
    /win32icon:"$iconPath" `
    /resource:"$stagingPayload,JumpListCustomizer.exe" `
    /r:System.dll `
    /r:System.Core.dll `
    /r:System.Drawing.dll `
    /r:System.Windows.Forms.dll `
    (Join-Path $srcDir "Installer.cs") `
    (Join-Path $srcDir "ModernControls.cs")

if ($LASTEXITCODE -ne 0) {
    throw "Failed to compile installer (exit code $LASTEXITCODE)."
}

Remove-Item -Path $stagingPayload -Force -ErrorAction SilentlyContinue

# Generate SHA-256 checksums for GitHub Releases
$checksumPath = Join-Path $releaseDir "SHA256SUMS.txt"
$hashLines = @()
foreach ($file in @($setupExe, $portableExe)) {
    $h = (Get-FileHash -Path $file -Algorithm SHA256).Hash.ToLowerInvariant()
    $name = Split-Path $file -Leaf
    $hashLines += "$h  $name"
}
Set-Content -Path $checksumPath -Value ($hashLines -join "`r`n") -Encoding ASCII

Write-Host ""
Write-Host "Build succeeded!" -ForegroundColor Green
Write-Host "  Installer : $setupExe ($((Get-Item $setupExe).Length) bytes)"
Write-Host "  Portable  : $portableExe ($((Get-Item $portableExe).Length) bytes)"
Write-Host "  Checksums : $checksumPath"
