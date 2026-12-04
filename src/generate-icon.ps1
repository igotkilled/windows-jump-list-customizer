# Generates a multi-resolution Windows 11 Fluent-style icon (src/app.ico)
# Sizes: 16, 24, 32, 48, 64, 128, 256 px (PNG-in-ICO format)

param(
    [string]$OutputPath = (Join-Path $PSScriptRoot "app.ico")
)

Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-IconPng {
    param([int]$size)
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [float]$size
    $pad = $s * 0.06
    $rectSize = $s - ($pad * 2)
    $radius = $s * 0.22

    # Soft Fluent blue gradient rounded tile
    $tilePath = New-RoundedRectPath $pad $pad $rectSize $rectSize $radius
    $gradRect = New-Object System.Drawing.RectangleF($pad, $pad, $rectSize, $rectSize)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $gradRect,
        [System.Drawing.Color]::FromArgb(255, 0, 148, 255),
        [System.Drawing.Color]::FromArgb(255, 0, 82, 180),
        45.0
    )
    $g.FillPath($brush, $tilePath)

    # Subtle top-left gloss highlight
    $hlPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(70, 255, 255, 255), [Math]::Max(1.0, $s * 0.025))
    $g.DrawPath($hlPen, $tilePath)

    # Floating Jump List card silhouette inside the tile
    $cardX = $s * 0.21
    $cardY = $s * 0.19
    $cardW = $s * 0.58
    $cardH = $s * 0.52
    $cardR = $s * 0.09
    $cardPath = New-RoundedRectPath $cardX $cardY $cardW $cardH $cardR
    $cardBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 255, 255, 255))
    $g.FillPath($cardBrush, $cardPath)

    # Crisp jump list rows inside card
    $rowColor1 = [System.Drawing.Color]::FromArgb(255, 0, 103, 192)
    $rowColor2 = [System.Drawing.Color]::FromArgb(255, 92, 140, 196)
    $rowColor3 = [System.Drawing.Color]::FromArgb(255, 130, 168, 212)
    $rowColors = @($rowColor1, $rowColor2, $rowColor3)
    $rowWidths = @(0.38, 0.31, 0.24)
    $rowH = [Math]::Max(1.5, $s * 0.068)
    $rowStartY = $cardY + ($cardH * 0.19)
    $rowGap = $cardH * 0.26

    for ($i = 0; $i -lt 3; $i++) {
        $ry = $rowStartY + ($i * $rowGap)
        $rx = $cardX + ($cardW * 0.15)
        $rw = $s * $rowWidths[$i]
        $rb = New-Object System.Drawing.SolidBrush($rowColors[$i])
        if ($size -ge 24) {
            $rp = New-RoundedRectPath $rx $ry $rw $rowH ($rowH * 0.45)
            $g.FillPath($rb, $rp)
            $rp.Dispose()
        } else {
            $g.FillRectangle($rb, $rx, $ry, $rw, $rowH)
        }
        $rb.Dispose()
    }

    # Bottom taskbar dock bar accent
    $barX = $s * 0.24
    $barY = $s * 0.77
    $barW = $s * 0.52
    $barH = [Math]::Max(2.0, $s * 0.085)
    $barBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 190, 232, 255))
    if ($size -ge 24) {
        $barPath = New-RoundedRectPath $barX $barY $barW $barH ($barH * 0.48)
        $g.FillPath($barBrush, $barPath)
        $barPath.Dispose()
    } else {
        $g.FillRectangle($barBrush, $barX, $barY, $barW, $barH)
    }

    $barBrush.Dispose()
    $cardBrush.Dispose()
    $cardPath.Dispose()
    $hlPen.Dispose()
    $brush.Dispose()
    $tilePath.Dispose()
    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return $ms.ToArray()
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = @()
foreach ($sz in $sizes) {
    $images += ,@($sz, (Render-IconPng $sz))
}

$fs = [System.IO.File]::Create($OutputPath)
$bw = New-Object System.IO.BinaryWriter($fs)

# ICONDIR header
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$images.Count)

$offset = 6 + (16 * $images.Count)
foreach ($entry in $images) {
    $sz = [int]$entry[0]
    $bytes = [byte[]]$entry[1]
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($dim)
    $bw.Write($dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$bytes.Length)
    $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}

foreach ($entry in $images) {
    $bw.Write([byte[]]$entry[1])
}

$bw.Flush()
$bw.Close()
$fs.Close()
Write-Host "Generated multi-resolution icon: $OutputPath ($((Get-Item $OutputPath).Length) bytes)"
