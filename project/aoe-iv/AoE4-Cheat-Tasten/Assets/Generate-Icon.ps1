$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundedPath([single] $x, [single] $y, [single] $width, [single] $height, [single] $radius) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $diameter = $radius * 2
    $path.AddArc($x, $y, $diameter, $diameter, 180, 90)
    $path.AddArc($x + $width - $diameter, $y, $diameter, $diameter, 270, 90)
    $path.AddArc($x + $width - $diameter, $y + $height - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($x, $y + $height - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return ,$path
}

# Vektorgeometrie aus App.svg für Windows-Icons in mehreren Größen exportieren.
function New-IconBitmap([int] $size) {
    $bitmap = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.ScaleTransform($size / 512.0, $size / 512.0)
    $outer = New-RoundedPath 8 8 496 496 108
    $inner = New-RoundedPath 54 62 404 388 66
    $navy = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Point]::new(0, 8), [System.Drawing.Point]::new(0, 504), [System.Drawing.ColorTranslator]::FromHtml('#20324e'), [System.Drawing.ColorTranslator]::FromHtml('#101926'))
    $gold = [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.Point]::new(0, 142), [System.Drawing.Point]::new(0, 350), [System.Drawing.ColorTranslator]::FromHtml('#f5cc78'), [System.Drawing.ColorTranslator]::FromHtml('#d58d35'))
    $panel = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#162338'))
    $border = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#41516b'), 8)
    $amber = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#db9640'))
    $shine = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(128, 100, 112, 135), 7)
    $space = New-RoundedPath 154 390 204 16 8
    try {
        $graphics.FillPath($navy, $outer)
        $graphics.FillPath($panel, $inner)
        $graphics.DrawPath($border, $inner)
        $graphics.FillRectangle($gold, 100, 142, 98, 36)
        $graphics.FillRectangle($gold, 129, 178, 40, 135)
        $graphics.FillRectangle($gold, 100, 313, 98, 37)
        $points = [System.Drawing.PointF[]]@(
            [System.Drawing.PointF]::new(210,142), [System.Drawing.PointF]::new(268,142),
            [System.Drawing.PointF]::new(317,279), [System.Drawing.PointF]::new(366,142),
            [System.Drawing.PointF]::new(424,142), [System.Drawing.PointF]::new(343,350),
            [System.Drawing.PointF]::new(291,350)
        )
        $graphics.FillPolygon($gold, $points)
        $graphics.FillPath($amber, $space)
        $graphics.DrawLine($shine, 112, 96, 396, 96)
    }
    finally {
        $graphics.Dispose()
        foreach ($resource in @($outer, $inner, $navy, $gold, $panel, $border, $amber, $shine, $space)) { $resource.Dispose() }
    }
    return ,$bitmap
}

$preview = New-IconBitmap 512
try { $preview.Save((Join-Path $PSScriptRoot 'App.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
finally { $preview.Dispose() }
$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$frames = foreach ($size in $sizes) {
    $bitmap = New-IconBitmap $size
    $stream = [System.IO.MemoryStream]::new()
    try {
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        ,$stream.ToArray()
    }
    finally { $stream.Dispose(); $bitmap.Dispose() }
}
$file = [System.IO.File]::Create((Join-Path $PSScriptRoot 'App.ico'))
$writer = [System.IO.BinaryWriter]::new($file)
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($index = 0; $index -lt $sizes.Count; $index++) {
        $dimension = if ($sizes[$index] -eq 256) { 0 } else { $sizes[$index] }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$frames[$index].Length); $writer.Write([uint32]$offset)
        $offset += $frames[$index].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
}
finally { $writer.Dispose() }
