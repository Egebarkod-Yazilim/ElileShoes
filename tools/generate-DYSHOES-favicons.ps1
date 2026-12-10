# Generates the DYSHOES favicon set from the brand mark source PNG.
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$here = $PSScriptRoot
$repoRoot = Split-Path $here -Parent
$localSource = Join-Path $here "DYSHOES-favicon-source.png"
$outDir = Join-Path $repoRoot "src\Presentation\Nop.Web\wwwroot\icons\icons_0"

$found = Get-ChildItem -LiteralPath (Join-Path $env:USERPROFILE ".cursor\projects") -Recurse -Filter "DYSHOES-favicon-source.png" -ErrorAction SilentlyContinue |
    Select-Object -First 1
if ($found) {
    Copy-Item -LiteralPath $found.FullName -Destination $localSource -Force
}

if (-not (Test-Path -LiteralPath $localSource)) {
    throw "Source mark not found. Expected $localSource"
}
if (-not (Test-Path -LiteralPath $outDir)) {
    New-Item -ItemType Directory -Path $outDir | Out-Null
}

$src = [System.Drawing.Image]::FromFile($localSource)

function New-ResizedBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $bmp.SetResolution(72, 72)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::FromArgb(255, 28, 24, 20))
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.DrawImage($src, 0, 0, $size, $size)
    $g.Dispose()
    return $bmp
}

function Save-Png([System.Drawing.Bitmap]$bmp, [string]$path) {
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
}

$squareSizes = @(16, 32, 36, 48, 57, 60, 70, 72, 76, 96, 114, 120, 144, 150, 152, 180, 192, 256, 310)
$bitmaps = @{}
foreach ($size in $squareSizes) {
    $bitmaps[$size] = New-ResizedBitmap $size
}

Save-Png $bitmaps[16]  (Join-Path $outDir "favicon-16x16.png")
Save-Png $bitmaps[32]  (Join-Path $outDir "favicon-32x32.png")
Save-Png $bitmaps[36]  (Join-Path $outDir "android-chrome-36x36.png")
Save-Png $bitmaps[48]  (Join-Path $outDir "android-chrome-48x48.png")
Save-Png $bitmaps[72]  (Join-Path $outDir "android-chrome-72x72.png")
Save-Png $bitmaps[96]  (Join-Path $outDir "android-chrome-96x96.png")
Save-Png $bitmaps[144] (Join-Path $outDir "android-chrome-144x144.png")
Save-Png $bitmaps[192] (Join-Path $outDir "android-chrome-192x192.png")
Save-Png $bitmaps[256] (Join-Path $outDir "android-chrome-256x256.png")

foreach ($size in @(57, 60, 72, 76, 114, 120, 144, 152, 180)) {
    Save-Png $bitmaps[$size] (Join-Path $outDir "apple-touch-icon-${size}x${size}.png")
    Save-Png $bitmaps[$size] (Join-Path $outDir "apple-touch-icon-${size}x${size}-precomposed.png")
}
Save-Png $bitmaps[180] (Join-Path $outDir "apple-touch-icon.png")
Save-Png $bitmaps[180] (Join-Path $outDir "apple-touch-icon-precomposed.png")

Save-Png $bitmaps[70]  (Join-Path $outDir "mstile-70x70.png")
Save-Png $bitmaps[144] (Join-Path $outDir "mstile-144x144.png")
Save-Png $bitmaps[150] (Join-Path $outDir "mstile-150x150.png")
Save-Png $bitmaps[310] (Join-Path $outDir "mstile-310x310.png")

$wide = New-Object System.Drawing.Bitmap 310, 150
$wide.SetResolution(72, 72)
$wg = [System.Drawing.Graphics]::FromImage($wide)
$wg.Clear([System.Drawing.Color]::FromArgb(255, 28, 24, 20))
$wg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$wg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$wg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$markSize = 118
$markX = [int]((310 - $markSize) / 2)
$markY = [int]((150 - $markSize) / 2)
$wg.DrawImage($src, $markX, $markY, $markSize, $markSize)
$wg.Dispose()
Save-Png $wide (Join-Path $outDir "mstile-310x150.png")
$wide.Dispose()

function Save-Ico([string]$path, [System.Drawing.Bitmap[]]$images) {
    $pngBytes = New-Object System.Collections.Generic.List[byte[]]
    foreach ($img in $images) {
        $ms = New-Object System.IO.MemoryStream
        $img.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        [void]$pngBytes.Add($ms.ToArray())
        $ms.Dispose()
    }

    $fs = [System.IO.File]::Open($path, [System.IO.FileMode]::Create)
    $bw = New-Object System.IO.BinaryWriter $fs
    $bw.Write([uint16]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]$images.Count)
    $offset = 6 + (16 * $images.Count)
    for ($i = 0; $i -lt $images.Count; $i++) {
        $w = $images[$i].Width
        $h = $images[$i].Height
        $wByte = 0
        $hByte = 0
        if ($w -lt 256) { $wByte = $w }
        if ($h -lt 256) { $hByte = $h }
        $bw.Write([byte]$wByte)
        $bw.Write([byte]$hByte)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([uint16]1)
        $bw.Write([uint16]32)
        $bw.Write([uint32]$pngBytes[$i].Length)
        $bw.Write([uint32]$offset)
        $offset += $pngBytes[$i].Length
    }
    foreach ($bytes in $pngBytes) { $bw.Write($bytes) }
    $bw.Flush()
    $bw.Dispose()
    $fs.Dispose()
}

Save-Ico (Join-Path $outDir "favicon.ico") @($bitmaps[16], $bitmaps[32], $bitmaps[48])

foreach ($size in $squareSizes) { $bitmaps[$size].Dispose() }
$src.Dispose()

Write-Output "Favicon set written to $outDir"
Get-ChildItem -LiteralPath $outDir -File | Select-Object Name, Length | Format-Table -AutoSize

