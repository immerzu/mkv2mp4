#Requires -Version 7
<#
    mkv2mp4.ps1 - findet MKV-Dateien in einem Ordner (rekursiv) und packt sie
    verlustfrei in MP4 um. Es wird NICHT neu kodiert (Remux, -c copy).

    Aufruf ohne Parameter: Ordnerauswahl per Dialog.
    Aufruf: mkv2mp4.ps1 -Ordner "Z:\VU Serien" [-Loeschen] [-OhnePruefung] [-WasTun]

    Verhalten:
      - Ausgabe liegt neben der Quelle, gleicher Name mit .mp4.
      - Vorhandene .mp4 werden uebersprungen (ausser -Ueberschreiben).
      - Nur Video (erste Spur) + alle Tonspuren werden uebernommen.
        Untertitel/Kapitel bleiben aussen vor (MP4 kann kein PGS).
      - Nach jeder Datei: Pruefung von Dauer und Videopaketzahl gegen die Quelle.
      - Quelle wird nur mit -Loeschen entfernt, und nur nach bestandener Pruefung.
      - Protokoll: mkv2mp4-<zeitstempel>.log im gewaehlten Ordner.
#>
[CmdletBinding()]
param(
    [string]$Ordner,
    [switch]$Loeschen,
    [switch]$OhnePruefung,
    [switch]$Ueberschreiben,
    [switch]$WasTun
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'mkv2mp4-lib.ps1')
Test-Mkv2Mp4Werkzeuge

function Get-OrdnerDialog {
    Add-Type -AssemblyName System.Windows.Forms | Out-Null
    $d = New-Object System.Windows.Forms.FolderBrowserDialog
    $d.Description = 'Ordner mit MKV-Dateien waehlen'
    $d.ShowNewFolderButton = $false
    if ($d.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { return $d.SelectedPath }
    return $null
}

# ---------------------------------------------------------------- Start

if ([string]::IsNullOrWhiteSpace($Ordner)) { $Ordner = Get-OrdnerDialog }
if ([string]::IsNullOrWhiteSpace($Ordner)) { Write-Host 'Abgebrochen - kein Ordner gewaehlt.'; exit 0 }
if (-not (Test-Path -LiteralPath $Ordner -PathType Container)) { throw "Ordner nicht gefunden: $Ordner" }

$Ordner = (Resolve-Path -LiteralPath $Ordner).Path
$log = Join-Path $Ordner ('mkv2mp4-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
$notizen = [System.Collections.Generic.List[string]]::new()

function Write-Log([string]$Text, [string]$Farbe = 'Gray') {
    Write-Host $Text -ForegroundColor $Farbe
    $notizen.Add($Text)
}

Write-Log ''
Write-Log 'mkv2mp4 - MKV nach MP4 ohne Neukodierung' 'Cyan'
Write-Log ("  Ordner: " + $Ordner)
Write-Log ("  Modus : " + $(if ($WasTun) { 'nur anzeigen' } else { 'umwandeln' }) +
    $(if ($Loeschen) { ', Quelle loeschen' } else { ', Quelle behalten' }))
Write-Log ''

$dateien = @(Get-ChildItem -LiteralPath $Ordner -Recurse -File -Filter '*.mkv' |
    Sort-Object FullName)

if ($dateien.Count -eq 0) {
    Write-Log 'Keine MKV-Dateien gefunden.' 'Yellow'
    Write-Log ''
    $notizen | Set-Content -LiteralPath $log -Encoding utf8
    Write-Log ("Protokoll: " + $log)
    exit 0
}

Write-Log ("Gefunden: " + $dateien.Count + " MKV-Datei(en)")
Write-Log ''

$ok = 0; $uebersprungen = 0; $fehler = 0
$nr = 0

foreach ($f in $dateien) {
    $nr++
    $dst = [System.IO.Path]::ChangeExtension($f.FullName, '.mp4')
    $rel = $f.FullName.Substring($Ordner.Length).TrimStart('\')
    Write-Log ("[" + $nr + "/" + $dateien.Count + "] " + $rel)

    if ((Test-Path -LiteralPath $dst) -and -not $Ueberschreiben) {
        Write-Log '   uebersprungen: MP4 existiert bereits' 'Yellow'
        $uebersprungen++
        continue
    }

    try {
        $probe = Get-Mkv2Mp4Probe $f.FullName
        $test = Test-Mkv2Mp4Kompatibel $probe
        if (-not $test.Ok) { throw $test.Grund }

        Write-Log ("   Quelle: " + (Format-Mkv2Mp4Groesse $f.Length) + " | " + $test.Video.codec_name +
            " " + $test.Video.width + "x" + $test.Video.height + " | " + $test.Audio + " Tonspur(en)")
        if ($test.Subs -gt 0) {
            Write-Log ("   Hinweis: " + $test.Subs + " Untertitelspur(en) nicht uebernommen") 'DarkYellow'
        }

        if ($WasTun) {
            Write-Log ("   waere umgewandelt nach: " + [System.IO.Path]::GetFileName($dst)) 'DarkGray'
            $ok++
            continue
        }

        $t0 = Get-Date
        & $script:Mkv2Mp4Ffmpeg -nostdin -hide_banner -loglevel error -i $f.FullName `
            -map 0:v:0 -map 0:a -c copy -map_metadata 0 -movflags +faststart -y $dst
        $code = $LASTEXITCODE
        if ($code -ne 0 -or -not (Test-Path -LiteralPath $dst)) {
            throw ("ffmpeg endete mit Code " + $code)
        }
        $sekunden = [Math]::Round(((Get-Date) - $t0).TotalSeconds, 1)

        if (-not $OhnePruefung) {
            $a = Get-Mkv2Mp4VideoCheck $f.FullName
            $b = Get-Mkv2Mp4VideoCheck $dst
            if ($null -eq $a -or $null -eq $b) { throw 'Pruefung nicht moeglich' }
            if ($a.Pakete -ne $b.Pakete) {
                throw ("Videopakete weichen ab: " + $a.Pakete + " -> " + $b.Pakete)
            }
            if ([Math]::Abs($a.Dauer - $b.Dauer) -gt 0.5) {
                throw ("Dauer weicht ab: " + $a.Dauer + " -> " + $b.Dauer)
            }
            Write-Log ("   ok: " + (Format-Mkv2Mp4Groesse (Get-Item -LiteralPath $dst).Length) + " | " +
                $b.Pakete + " Videopakete gleich | " + $sekunden + " s") 'Green'
        } else {
            Write-Log ("   ok: " + (Format-Mkv2Mp4Groesse (Get-Item -LiteralPath $dst).Length) + " | " + $sekunden + " s") 'Green'
        }

        if ($Loeschen) {
            Remove-Item -LiteralPath $f.FullName -Force
            Write-Log '   Quelle geloescht' 'DarkGray'
        }
        $ok++
    }
    catch {
        Write-Log ("   FEHLER: " + $_.Exception.Message) 'Red'
        $fehler++
    }
}

Write-Log ''
Write-Log ("Fertig: " + $ok + " umgewandelt, " + $uebersprungen + " uebersprungen, " + $fehler + " Fehler") `
    $(if ($fehler -gt 0) { 'Yellow' } else { 'Green' })
$notizen | Set-Content -LiteralPath $log -Encoding utf8
Write-Log ("Protokoll: " + $log)
Write-Log ''

if ($fehler -gt 0) { exit 1 }
exit 0
