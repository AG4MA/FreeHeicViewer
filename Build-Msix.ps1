#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Builds an MSIX package for Free HEIC Viewer.

.DESCRIPTION
    1. Publishes the app as self-contained (win-x64).
    2. Copies the appxmanifest into the publish folder.
    3. Generates placeholder visual assets (if missing).
    4. Calls MakeAppx.exe to create the .msix.

.PARAMETER Certificate
    Optional path to a .pfx file. If provided, the MSIX is signed with SignTool.

.EXAMPLE
    .\Build-Msix.ps1
    .\Build-Msix.ps1 -Certificate .\cert.pfx -CertPassword "pass"
#>

param(
    [string]$Certificate,
    [string]$CertPassword,
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$root       = $PSScriptRoot
$projDir    = Join-Path $root "src\FreeHeicViewer\FreeHeicViewer"
$publishDir = Join-Path $root "publish\msix-content"
$outputDir  = Join-Path $root "publish"
$msixPath   = Join-Path $outputDir "FreeHeicViewer.msix"

Write-Host "=== Step 1: Publish self-contained app ===" -ForegroundColor Cyan
dotnet publish "$projDir\FreeHeicViewer.csproj" `
    -c $Configuration `
    -r win-x64 `
    --self-contained true `
    -o $publishDir `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=false

if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Write-Host "=== Step 2: Copy appxmanifest ===" -ForegroundColor Cyan
Copy-Item (Join-Path $root "packaging\Package.appxmanifest") `
          (Join-Path $publishDir "AppxManifest.xml") -Force

Write-Host "=== Step 3: Generate placeholder assets ===" -ForegroundColor Cyan
$assetsDir = Join-Path $publishDir "Assets"
if (-not (Test-Path $assetsDir)) { New-Item $assetsDir -ItemType Directory | Out-Null }

# Placeholder PNG generator (solid #89B4FA square)
function New-PlaceholderPng([string]$Path, [int]$Size) {
    if (Test-Path $Path) { return }
    Add-Type -AssemblyName System.Drawing
    $bmp = New-Object System.Drawing.Bitmap($Size, $Size)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::FromArgb(0x89, 0xB4, 0xFA))
    $g.Dispose()
    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "  Created placeholder: $Path ($Size x $Size)"
}

# Required MSIX visual assets
New-PlaceholderPng (Join-Path $assetsDir "StoreLogo.png")          50
New-PlaceholderPng (Join-Path $assetsDir "Square44x44Logo.png")    44
New-PlaceholderPng (Join-Path $assetsDir "Square150x150Logo.png") 150
New-PlaceholderPng (Join-Path $assetsDir "Wide310x150Logo.png")   310  # will be rectangular but OK for placeholder
New-PlaceholderPng (Join-Path $assetsDir "SmallTile.png")          71
New-PlaceholderPng (Join-Path $assetsDir "LargeTile.png")         310
New-PlaceholderPng (Join-Path $assetsDir "SplashScreen.png")      620
New-PlaceholderPng (Join-Path $assetsDir "heic-icon.png")          64

Write-Host "=== Step 4: Create MSIX with MakeAppx ===" -ForegroundColor Cyan

# Find MakeAppx.exe from Windows SDK
$sdkBinPaths = @(
    "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe"
    "${env:ProgramFiles}\Windows Kits\10\bin\*\x64\makeappx.exe"
)
$makeAppx = $sdkBinPaths | ForEach-Object { Get-Item $_ -ErrorAction SilentlyContinue } |
            Sort-Object { $_.Directory.Parent.Name } -Descending | Select-Object -First 1

if (-not $makeAppx) {
    Write-Warning "MakeAppx.exe not found in Windows SDK. Falling back to manual packaging."
    Write-Host "The publish folder is ready at: $publishDir"
    Write-Host "You can create the MSIX manually with:"
    Write-Host "  MakeAppx.exe pack /d `"$publishDir`" /p `"$msixPath`" /o"
    exit 0
}

Write-Host "  Using: $($makeAppx.FullName)"

if (Test-Path $msixPath) { Remove-Item $msixPath -Force }
& $makeAppx.FullName pack /d $publishDir /p $msixPath /o
if ($LASTEXITCODE -ne 0) { throw "MakeAppx failed" }

Write-Host "`n=== Step 5: Sign (optional) ===" -ForegroundColor Cyan
if ($Certificate) {
    $signTool = $makeAppx.FullName -replace 'makeappx\.exe$', 'signtool.exe'
    $args = @("sign", "/fd", "SHA256", "/f", $Certificate)
    if ($CertPassword) { $args += @("/p", $CertPassword) }
    $args += $msixPath
    & $signTool @args
    if ($LASTEXITCODE -ne 0) { throw "SignTool failed" }
    Write-Host "  Signed successfully."
} else {
    Write-Host "  No certificate provided, skipping signing."
    Write-Host "  The Store will re-sign the package automatically."
}

Write-Host "`n✅ MSIX package created: $msixPath" -ForegroundColor Green
Write-Host "   Size: $([math]::Round((Get-Item $msixPath).Length / 1MB, 2)) MB"
