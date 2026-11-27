#Requires -Version 7
<#
    make-icon.ps1 - erzeugt src\app.ico aus dem Programmlogo.

    Quelle: src\logo.png (256 px, aus 1Bilder\MKV zu MP4 Konverter-Icon.png abgeleitet).
    Ausgabe: ICO mit 16, 24, 32, 48, 64, 128 und 256 px, klassische DIB-Einträge
    (32 bpp, bottom-up, AND-Maske) - damit laden System.Drawing und csc sie sicher.

    Das Fenster zeigt dasselbe PNG (als Ressource eingebettet), siehe WpfMain.cs.
#>
[CmdletBinding()]
param(
    [string]$Quelle,
    [string]$Ziel
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
if (-not $Quelle) { $Quelle = Join-Path $root 'src\logo.png' }
if (-not $Ziel) { $Ziel = Join-Path $root 'src\app.ico' }
if (-not (Test-Path $Quelle)) { throw "Logo fehlt: $Quelle" }

$original = [System.Drawing.Image]::FromFile($Quelle)

function Neu-Skalierung([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.CompositingQuality = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.DrawImage($script:original, 0, 0, $s, $s)
    $g.Dispose()
    return $bmp
}

function Get-IcoDib([System.Drawing.Bitmap]$bmp) {
    $s = $bmp.Width
    $rect = New-Object System.Drawing.Rectangle(0, 0, $s, $s)
    $daten = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $daten.Stride
    $pixel = New-Object byte[] ($stride * $s)
    [System.Runtime.InteropServices.Marshal]::Copy($daten.Scan0, $pixel, 0, $pixel.Length)
    $bmp.UnlockBits($daten)

    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    # BITMAPINFOHEADER (Hoehe doppelt: Bild + Maske)
    $bw.Write([UInt32]40)
    $bw.Write([Int32]$s)
    $bw.Write([Int32]($s * 2))
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]($s * $s * 4))
    $bw.Write([Int32]0); $bw.Write([Int32]0)
    $bw.Write([UInt32]0); $bw.Write([UInt32]0)
    # Pixel von unten nach oben, BGRA
    for ($y = $s - 1; $y -ge 0; $y--) { $bw.Write($pixel, $y * $stride, $s * 4) }
    # AND-Maske (bei 32 bpp ungenutzt, muss aber vorhanden sein)
    $maskenzeile = [int][Math]::Ceiling($s / 8.0)
    $maskenzeile = [int]([Math]::Ceiling($maskenzeile / 4.0)) * 4
    $bw.Write((New-Object byte[] ($maskenzeile * $s)))
    $bw.Flush()
    # Komma verhindert, dass PowerShell das Byte-Array in Einzelbytes zerlegt
    return ,$ms.ToArray()
}

$groessen = @(16, 24, 32, 48, 64, 128, 256)
$bilder = @()
foreach ($s in $groessen) {
    $bmp = Neu-Skalierung $s
    $bilder += ,@($s, (Get-IcoDib $bmp))
    $bmp.Dispose()
}
$original.Dispose()

# ICO-Container: Header + Verzeichnis + Bilddaten
$ms = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($ms)
$w.Write([UInt16]0)                 # reserviert
$w.Write([UInt16]1)                 # Typ: Icon
$w.Write([UInt16]$bilder.Count)

$offset = 6 + 16 * $bilder.Count
foreach ($b in $bilder) {
    $s = $b[0]; $daten = $b[1]
    $w.Write([Byte]($(if ($s -ge 256) { 0 } else { $s })))   # Breite
    $w.Write([Byte]($(if ($s -ge 256) { 0 } else { $s })))   # Höhe
    $w.Write([Byte]0)               # Farbpalette
    $w.Write([Byte]0)               # reserviert
    $w.Write([UInt16]1)             # Farbebenen
    $w.Write([UInt16]32)            # Bit pro Pixel
    $w.Write([UInt32]$daten.Length)
    $w.Write([UInt32]$offset)
    $offset += $daten.Length
}
foreach ($b in $bilder) { $w.Write($b[1]) }
$w.Flush()
[IO.File]::WriteAllBytes($Ziel, $ms.ToArray())
$w.Dispose(); $ms.Dispose()

$pruef = [System.Drawing.Icon]::new($Ziel)
"Fertig: $Ziel ({0:N0} B), Standardgroesse {1}x{2}" -f (Get-Item $Ziel).Length, $pruef.Width, $pruef.Height
$pruef.Dispose()
