$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$repoRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $repoRoot "Assets/Controlix-Mascot.png"
$iconPath = Join-Path $repoRoot "Assets/Controlix.ico"

if (-not (Test-Path $sourcePath)) {
    throw "Mascot source image not found: $sourcePath"
}

$source = [System.Drawing.Image]::FromFile($sourcePath)
$pngFrames = [System.Collections.Generic.List[byte[]]]::new()

try {
    foreach ($size in @(16, 24, 32, 48, 64, 128, 256)) {
        $bitmap = [System.Drawing.Bitmap]::new(
            $size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)

        try {
            $graphics.Clear([System.Drawing.Color]::Transparent)
            $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

            $scale = [Math]::Min($size / $source.Width, $size / $source.Height)
            $drawWidth = [Math]::Max(1, [int][Math]::Round($source.Width * $scale))
            $drawHeight = [Math]::Max(1, [int][Math]::Round($source.Height * $scale))
            $left = [int][Math]::Floor(($size - $drawWidth) / 2)
            $top = [int][Math]::Floor(($size - $drawHeight) / 2)
            $graphics.DrawImage($source, $left, $top, $drawWidth, $drawHeight)

            $stream = [System.IO.MemoryStream]::new()
            try {
                $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
                $pngFrames.Add($stream.ToArray())
            }
            finally {
                $stream.Dispose()
            }
        }
        finally {
            $graphics.Dispose()
            $bitmap.Dispose()
        }
    }
}
finally {
    $source.Dispose()
}

$directorySize = 6 + (16 * $pngFrames.Count)
$offset = $directorySize
$iconStream = [System.IO.File]::Create($iconPath)
$writer = [System.IO.BinaryWriter]::new($iconStream)

try {
    $writer.Write([UInt16]0) # Reserved
    $writer.Write([UInt16]1) # ICO type
    $writer.Write([UInt16]$pngFrames.Count)

    for ($i = 0; $i -lt $pngFrames.Count; $i++) {
        $size = @(16, 24, 32, 48, 64, 128, 256)[$i]
        $frame = $pngFrames[$i]

        $writer.Write([byte]$(if ($size -eq 256) { 0 } else { $size }))
        $writer.Write([byte]$(if ($size -eq 256) { 0 } else { $size }))
        $writer.Write([byte]0)       # Palette colors
        $writer.Write([byte]0)       # Reserved
        $writer.Write([UInt16]1)     # Color planes
        $writer.Write([UInt16]32)    # Bits per pixel
        $writer.Write([UInt32]$frame.Length)
        $writer.Write([UInt32]$offset)
        $offset += $frame.Length
    }

    foreach ($frame in $pngFrames) {
        $writer.Write($frame)
    }
}
finally {
    $writer.Dispose()
    $iconStream.Dispose()
}

Write-Host "Created multi-resolution application icon: $iconPath"
