<#
.SYNOPSIS
    Builds the multi-resolution Windows icon used by the application from a source PNG.

.DESCRIPTION
    WPF cannot use a PNG as the executable icon: the compiler wants a real .ico, and Windows wants the
    individual sizes it asks for (16 px in the title bar, 32 px in the taskbar, 256 px in Explorer). This
    script renders every size from one source image and packs them into a single .ico, so the artwork can be
    replaced by dropping in a new PNG.

    The GenerateApplicationIcon target in the WPF project runs this automatically whenever the PNG is newer
    than the .ico, so it is normally not called by hand.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $Png,

    [Parameter(Mandatory = $true)]
    [string] $Ico,

    [int[]] $Sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $Png)) {
    Write-Host "[icon] FAILED: icon source not found: $Png"
    exit 1
}

Add-Type -AssemblyName System.Drawing

$frames = @()
$source = $null

try {
    $source = [System.Drawing.Image]::FromFile((Resolve-Path -LiteralPath $Png).Path)

    foreach ($size in $Sizes) {
        $bitmap = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $attributes = New-Object System.Drawing.Imaging.ImageAttributes

        try {
            $graphics.InterpolationMode = 'HighQualityBicubic'
            $graphics.PixelOffsetMode = 'HighQuality'
            $graphics.SmoothingMode = 'HighQuality'
            $graphics.CompositingQuality = 'HighQuality'
            $graphics.Clear([System.Drawing.Color]::Transparent)

            # TileFlipXY stops the resampler from sampling transparent black outside the source, which
            # otherwise leaves a dark fringe around the artwork.
            $attributes.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)

            # Fit the artwork inside the square rather than stretching it, so a non-square source is not
            # distorted; it is centred and the remainder stays transparent.
            $scale = [Math]::Min($size / $source.Width, $size / $source.Height)
            $width = [int][Math]::Max(1, [Math]::Round($source.Width * $scale))
            $height = [int][Math]::Max(1, [Math]::Round($source.Height * $scale))
            $left = [int](($size - $width) / 2)
            $top = [int](($size - $height) / 2)

            $destination = New-Object System.Drawing.Rectangle($left, $top, $width, $height)
            $graphics.DrawImage(
                $source,
                $destination,
                0,
                0,
                $source.Width,
                $source.Height,
                [System.Drawing.GraphicsUnit]::Pixel,
                $attributes)
        }
        finally {
            $attributes.Dispose()
            $graphics.Dispose()
        }

        $stream = New-Object System.IO.MemoryStream
        try {
            # Vista and later accept PNG-compressed frames at every size, which keeps the file small.
            $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
            $frames += , @($size, $stream.ToArray())
        }
        finally {
            $bitmap.Dispose()
            $stream.Dispose()
        }
    }
}
catch {
    Write-Host "[icon] FAILED: could not read $Png - $($_.Exception.Message)"
    exit 1
}
finally {
    if ($null -ne $source) { $source.Dispose() }
}

$directory = Split-Path -Parent $Ico
if ($directory -and -not (Test-Path -LiteralPath $directory)) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}

$buffer = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter($buffer)

try {
    # ICONDIR: reserved, type 1 (icon), image count.
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$frames.Count)

    # ICONDIRENTRY: 16 bytes per frame, followed by the frame payloads.
    $offset = 6 + (16 * $frames.Count)
    foreach ($frame in $frames) {
        $size = $frame[0]
        $payload = $frame[1]

        # A dimension byte of 0 means 256.
        $dimension = $size
        if ($size -ge 256) { $dimension = 0 }

        $writer.Write([byte]$dimension)
        $writer.Write([byte]$dimension)
        $writer.Write([byte]0)          # palette colours
        $writer.Write([byte]0)          # reserved
        $writer.Write([uint16]1)        # colour planes
        $writer.Write([uint16]32)       # bits per pixel
        $writer.Write([uint32]$payload.Length)
        $writer.Write([uint32]$offset)

        $offset += $payload.Length
    }

    foreach ($frame in $frames) { $writer.Write($frame[1]) }
    $writer.Flush()

    [System.IO.File]::WriteAllBytes($Ico, $buffer.ToArray())
}
catch {
    Write-Host "[icon] FAILED: could not write $Ico - $($_.Exception.Message)"
    exit 1
}
finally {
    $writer.Dispose()
    $buffer.Dispose()
}

Write-Host "[icon] Wrote $Ico ($($frames.Count) sizes: $($Sizes -join ', ')) from $Png"
exit 0
