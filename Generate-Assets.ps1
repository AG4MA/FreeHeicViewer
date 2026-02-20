#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Generates placeholder PNG assets for the MSIX package and a simple ICO app icon.
    Replace these with your own branded assets before publishing to the Store.

.DESCRIPTION
    Creates minimal colored-square PNGs at the sizes required by the Store manifest.
    Requires .NET 8+ (uses System.Drawing via Magick.NET or simple bitmap creation).
#>

$assetsDir = Join-Path $PSScriptRoot "src\FreeHeicViewer\FreeHeicViewer\Assets"
$packagingAssets = Join-Path $PSScriptRoot "packaging\Assets"

New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null
New-Item -ItemType Directory -Force -Path $packagingAssets | Out-Null

# Simple ICO file (16x16 blue square) - minimal valid ICO
# ICO header + one 16x16 32bpp entry + BMP DIB
function New-SimpleIco {
    param([string]$Path, [byte]$R = 0x89, [byte]$G = 0xB4, [byte]$B = 0xFA)
    
    $size = 16
    $bpp = 32
    $pixelDataSize = $size * $size * 4
    $dibHeaderSize = 40
    $imageSize = $dibHeaderSize + $pixelDataSize
    
    $ms = [System.IO.MemoryStream]::new()
    $bw = [System.IO.BinaryWriter]::new($ms)
    
    # ICO header: reserved=0, type=1(icon), count=1
    $bw.Write([UInt16]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]1)
    
    # Directory entry: width, height, colors, reserved, planes, bpp, size, offset
    $bw.Write([byte]$size)
    $bw.Write([byte]$size)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]$bpp)
    $bw.Write([UInt32]$imageSize)
    $bw.Write([UInt32]22)  # offset = 6 (header) + 16 (entry)
    
    # BITMAPINFOHEADER
    $bw.Write([UInt32]$dibHeaderSize)
    $bw.Write([Int32]$size)
    $bw.Write([Int32]($size * 2))  # height doubled for ICO
    $bw.Write([UInt16]1)           # planes
    $bw.Write([UInt16]$bpp)
    $bw.Write([UInt32]0)           # compression
    $bw.Write([UInt32]$pixelDataSize)
    $bw.Write([Int32]0)
    $bw.Write([Int32]0)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]0)
    
    # Pixel data (BGRA, bottom-up)
    for ($y = 0; $y -lt $size; $y++) {
        for ($x = 0; $x -lt $size; $x++) {
            $bw.Write([byte]$B)  # Blue
            $bw.Write([byte]$G)  # Green
            $bw.Write([byte]$R)  # Red
            $bw.Write([byte]255) # Alpha
        }
    }
    
    [System.IO.File]::WriteAllBytes($Path, $ms.ToArray())
    $bw.Dispose()
    $ms.Dispose()
    Write-Host "  Created: $Path"
}

Write-Host "Generating placeholder assets..." -ForegroundColor Cyan

# App icon
New-SimpleIco -Path (Join-Path $assetsDir "icon.ico")

Write-Host ""
Write-Host "Assets created. Replace these with branded assets before Store submission." -ForegroundColor Yellow
Write-Host ""
Write-Host "Required Store assets (create as PNG with transparency):" -ForegroundColor White
Write-Host "  - StoreLogo.png         50x50"
Write-Host "  - Square44x44Logo.png   44x44"
Write-Host "  - SmallTile.png         71x71"
Write-Host "  - Square150x150Logo.png 150x150"
Write-Host "  - LargeTile.png         310x310"
Write-Host "  - Wide310x150Logo.png   310x150"
Write-Host "  - SplashScreen.png      620x300"
Write-Host "  - heic-icon.png         64x64"
