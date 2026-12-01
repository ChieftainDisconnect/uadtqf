# Draws the Clearo app icon (violet tile, open ring, sparkle) and writes a multi-size .ico for Windows
# and a 1024 px PNG for macOS (build/macos/build-app.sh turns it into the .icns).
# The geometry follows ui/src/components/ClearoMark.tsx on a 48-unit grid.
# Usage: powershell -File tools/make-icon.ps1 [-Out src/DevSweep.App/Assets/clearo.ico] [-MacPng build/macos/clearo-1024.png]
param(
    [string]$Out = "$PSScriptRoot\..\src\DevSweep.App\Assets\clearo.ico",
    [string]$MacPng = "$PSScriptRoot\..\build\macos\clearo-1024.png"
)

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

# $padOverride: margin around the tile in pixels; macOS icons keep about 10% empty on each side.
function New-IconPng([int]$size, [double]$padOverride = -1) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)

    # Tile: rounded square with the brand gradient (#8B5CF6 to #6D28D9, 145 degrees).
    $s = $size / 48.0
    $pad = if ($padOverride -ge 0) { $padOverride } elseif ($size -le 24) { 0 } else { 1.5 * $s }
    $w = $size - 2 * $pad
    $r = $w * 0.25
    $tile = New-Object System.Drawing.Drawing2D.GraphicsPath
    $tile.AddArc($pad, $pad, 2 * $r, 2 * $r, 180, 90)
    $tile.AddArc($pad + $w - 2 * $r, $pad, 2 * $r, 2 * $r, 270, 90)
    $tile.AddArc($pad + $w - 2 * $r, $pad + $w - 2 * $r, 2 * $r, 2 * $r, 0, 90)
    $tile.AddArc($pad, $pad + $w - 2 * $r, 2 * $r, 2 * $r, 90, 90)
    $tile.CloseFigure()
    $rect = New-Object System.Drawing.RectangleF $pad, $pad, $w, $w
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(0x8B, 0x5C, 0xF6)), ([System.Drawing.Color]::FromArgb(0x6D, 0x28, 0xD9)), 55.0
    $g.FillPath($grad, $tile)

    # Mark: the 64px glyph on the 112px tile in the design; small sizes get a larger, bolder mark.
    $ratio = if ($size -le 24) { 0.8 } elseif ($size -le 48) { 0.68 } else { 64.0 / 112.0 }
    $m = $w * $ratio / 48.0
    $ox = $pad + ($w - 48 * $m) / 2
    $oy = $pad + ($w - 48 * $m) / 2
    $minStroke = if ($size -le 24) { 1.6 } else { 1.0 }
    $stroke = [Math]::Max(3.4 * $m, $minStroke)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $stroke
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    # Ring: centre (24,24), r 14, from east clockwise 270 degrees to north.
    $g.DrawArc($pen, [single]($ox + 10 * $m), [single]($oy + 10 * $m), [single](28 * $m), [single](28 * $m), 0, 270)
    # Sparkle polygon from the SVG path.
    $pts = @(@(35, 7), @(36.8, 11.7), @(41.5, 13.5), @(36.8, 15.3), @(35, 20), @(33.2, 15.3), @(28.5, 13.5), @(33.2, 11.7)) |
        ForEach-Object { New-Object System.Drawing.PointF ([single]($ox + $_[0] * $m)), ([single]($oy + $_[1] * $m)) }
    $g.FillPolygon([System.Drawing.Brushes]::White, [System.Drawing.PointF[]]$pts)

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return , $ms.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$images = foreach ($sz in $sizes) { , (New-IconPng $sz) }

# ICO container with PNG-compressed entries (supported since Windows Vista).
$outPath = [IO.Path]::GetFullPath($Out)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outPath)) | Out-Null
$fs = [IO.File]::Create($outPath)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]; $data = $images[$i]
    $dim = if ($sz -ge 256) { 0 } else { $sz }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$data.Length); $bw.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($data in $images) { $bw.Write([byte[]]$data) }
$bw.Dispose()
Write-Output "Wrote $outPath"

# macOS: 1024 px with Apple's grid (an 824 px tile centred on the canvas).
$macPath = [IO.Path]::GetFullPath($MacPng)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($macPath)) | Out-Null
[IO.File]::WriteAllBytes($macPath, (New-IconPng 1024 100))
Write-Output "Wrote $macPath"
