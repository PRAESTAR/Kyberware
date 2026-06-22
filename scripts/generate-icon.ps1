#requires -Version 5.1
<#
.SYNOPSIS
    Generates the Kyberware multi-size .ico (for the .exe / process tree / taskbar)
    and the web favicon from the branding PNG.

.DESCRIPTION
    Source of truth: assets/branding/kyberware.png. This script downsizes it to the
    standard icon sizes and writes a multi-image .ico:
      - assets/branding/kyberware.ico  -> embedded into Kyberware.Web.exe / Kyberware.Api.exe
                                          via <ApplicationIcon> (shown in the process tree).
      - src/Kyberware.Web.Client/wwwroot/favicon.ico + favicon-32.png -> browser tab.

    Uses System.Drawing (Windows PowerShell 5.1 / Windows). The .ico entries are stored
    as PNG, which Windows (Vista+) and the .NET apphost icon writer both support.
    Re-run this whenever assets/branding/kyberware.png changes.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/generate-icon.ps1
#>
[CmdletBinding()]
param(
    [string]$Source,
    [int[]]$Sizes = @(16, 24, 32, 48, 64, 128, 256)
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not $Source) { $Source = Join-Path $repoRoot 'assets\branding\kyberware.png' }
if (-not (Test-Path $Source)) { throw "Source PNG not found: $Source" }

Add-Type -AssemblyName System.Drawing

function Get-ResizedPng {
    param([System.Drawing.Image]$Image, [int]$Size)
    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)
        $g.DrawImage($Image, 0, 0, $Size, $Size)
    } finally { $g.Dispose() }
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return , $ms.ToArray()
}

function Save-PngFile {
    param([System.Drawing.Image]$Image, [int]$Size, [string]$Path)
    $bytes = Get-ResizedPng -Image $Image -Size $Size
    [System.IO.File]::WriteAllBytes($Path, $bytes)
}

function Save-Ico {
    param([System.Drawing.Image]$Image, [int[]]$IconSizes, [string]$Path)
    $blobs = @()
    foreach ($s in $IconSizes) { $blobs += , (Get-ResizedPng -Image $Image -Size $s) }

    $fs = [System.IO.File]::Create($Path)
    $bw = New-Object System.IO.BinaryWriter($fs)
    try {
        $count = $IconSizes.Count
        $bw.Write([UInt16]0)        # reserved
        $bw.Write([UInt16]1)        # type: 1 = icon
        $bw.Write([UInt16]$count)   # image count
        $offset = 6 + (16 * $count) # data starts after dir
        for ($i = 0; $i -lt $count; $i++) {
            $s = $IconSizes[$i]
            $len = $blobs[$i].Length
            if ($s -ge 256) { $dim = 0 } else { $dim = $s }  # 0 means 256 in ICO spec
            $bw.Write([Byte]$dim)    # width
            $bw.Write([Byte]$dim)    # height
            $bw.Write([Byte]0)       # palette colors
            $bw.Write([Byte]0)       # reserved
            $bw.Write([UInt16]1)     # color planes
            $bw.Write([UInt16]32)    # bits per pixel
            $bw.Write([UInt32]$len)  # bytes in resource
            $bw.Write([UInt32]$offset)
            $offset += $len
        }
        foreach ($blob in $blobs) { $bw.Write($blob) }
    } finally { $bw.Dispose(); $fs.Dispose() }
}

$img = [System.Drawing.Image]::FromFile($Source)
try {
    $icoPath = Join-Path $repoRoot 'assets\branding\kyberware.ico'
    Save-Ico -Image $img -IconSizes $Sizes -Path $icoPath
    Write-Host "[ok] $icoPath  (sizes: $($Sizes -join ', '))"

    $wwwroot = Join-Path $repoRoot 'src\Kyberware.Web.Client\wwwroot'
    if (Test-Path $wwwroot) {
        $faviconIco = Join-Path $wwwroot 'favicon.ico'
        Save-Ico -Image $img -IconSizes @(16, 24, 32, 48, 64) -Path $faviconIco
        Write-Host "[ok] $faviconIco"

        $favicon32 = Join-Path $wwwroot 'favicon-32.png'
        Save-PngFile -Image $img -Size 32 -Path $favicon32
        Write-Host "[ok] $favicon32"
    }

    # MkDocs site favicon (browser tab on the docs site).
    $docsAssets = Join-Path $repoRoot 'docs\assets'
    New-Item -ItemType Directory -Force -Path $docsAssets | Out-Null
    $docsFavicon = Join-Path $docsAssets 'favicon.ico'
    Save-Ico -Image $img -IconSizes @(16, 24, 32, 48, 64) -Path $docsFavicon
    Write-Host "[ok] $docsFavicon"
} finally {
    $img.Dispose()
}

Write-Host 'Done.'
