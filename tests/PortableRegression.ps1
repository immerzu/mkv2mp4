#Requires -Version 7
<#
    PortableRegression.ps1 - praktischer Funktionstest der portablen ZIP-Auslieferung.
    Aufruf: pwsh -NoProfile -File .\tests\PortableRegression.ps1 [-Zip .\1Ausgabe\mkv2mp4_v3.91_portable.zip] [-Keep]

    - Entpackt die ZIP in %TEMP%, prueft Dateiliste, Versionen und SHA-256 der Hilfsprogramme.
    - Startet die entpackte EXE mit stark eingeschraenktem PATH (nur Windows-Systemordner),
      also ohne jedes FFmpeg/ffprobe/mp4fpsmod aus einer Installation oder Entwicklerumgebung.
    - MKV- und TS-Konvertierung, 23,9-Hz-Korrektur einer MKV (mp4fpsmod) und Reparatur einer
      MP4-Quelle (mp4fpsmod direkt), jeweils ohne Neukodierung.
    - Zusatzlauf mit einem PATH, in dem 'ffmpeg.exe', 'ffprobe.exe' und 'mp4fpsmod.exe' auf ein
      unpassendes Programm (where.exe) zeigen: die beiliegenden Programme muessen bevorzugt werden.
    - Ordner verschieben/umbenennen und danach erneut konvertieren.
    - Beendet gestartete EXEs immer; Testdaten nur in %TEMP% (werden ohne -Keep geloescht).
#>
param(
    [string]$Zip = (Join-Path $PSScriptRoot '..\1Ausgabe\mkv2mp4_v3.91_portable.zip'),
    [switch]$Keep
)
$ErrorActionPreference = 'Stop'
$Zip = [IO.Path]::GetFullPath($Zip)
if (-not (Test-Path -LiteralPath $Zip -PathType Leaf)) { throw "Portable ZIP fehlt: $Zip" }
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$sysffmpeg = (Get-Command ffmpeg -ErrorAction Stop).Source
$work = Join-Path $env:TEMP ('mkv2mp4_portable_' + [Guid]::NewGuid().ToString('N'))
$procs = New-Object System.Collections.Generic.List[Diagnostics.Process]
$fehler = 0

function Test-Pass {
    param([string]$Name, [bool]$Ok, [string]$Detail = '')
    if ($Ok) { Write-Host "PASS $Name" }
    else { $script:fehler++; Write-Host "FAIL $Name $Detail" }
}

function Get-UiTexts {
    param([int]$ProcessId)
    try {
        $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $ProcessId)
        $fenster = [Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children, $cond)
        $texte = New-Object System.Collections.Generic.List[string]
        foreach ($w in $fenster) {
            $all = $w.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition)
            foreach ($e in $all) { $n = $e.Current.Name; if (-not [string]::IsNullOrWhiteSpace($n)) { $texte.Add($n) } }
        }
        return $texte.ToArray()
    } catch { return @() }
}

function Invoke-OkButton {
    param([int]$ProcessId)
    try {
        $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $ProcessId)
        $fenster = [Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children, $cond)
        foreach ($w in $fenster) {
            $btnCond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Button)
            foreach ($b in $w.FindAll([Windows.Automation.TreeScope]::Descendants, $btnCond)) {
                if ($b.Current.Name -eq 'OK') {
                    $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
                    return $true
                }
            }
        }
    } catch { }
    return $false
}

function Invoke-Portable {
    param([string]$AppExe, [string]$Quelle, [string]$Ziel, [string]$PathWert, [int]$TimeoutSec = 60)
    $dir = Split-Path -Parent $Quelle
    if (Test-Path -LiteralPath $Ziel) { Remove-Item -LiteralPath $Ziel -Force }
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $AppExe
    $psi.Arguments = '-dndlog -autostart -alle -dateien "' + $Quelle + '"'
    $psi.UseShellExecute = $false
    $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Minimized
    $psi.EnvironmentVariables['PATH'] = $PathWert
    $p = [System.Diagnostics.Process]::Start($psi)
    $procs.Add($p)
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $fertig = $false
    while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
        Start-Sleep -Milliseconds 500
        if ($p.HasExited) { break }
        # Der modale Hinweis "23,9-Hz-Bug erkannt" erscheint auch bei -autostart; er muss bestaetigt werden.
        $uiJetzt = [string]::Join("`n", @(Get-UiTexts $p.Id))
        if ($uiJetzt -match '23,9-Hz-Bug erkannt') { [void](Invoke-OkButton $p.Id) }
        if (Test-Path -LiteralPath $Ziel -PathType Leaf) {
            $parts = @(Get-ChildItem -LiteralPath $dir -Filter '*.mkv2mp4-part' -ErrorAction SilentlyContinue)
            if ($parts.Count -eq 0) {
                Start-Sleep -Milliseconds 900
                $ui = [string]::Join("`n", @(Get-UiTexts $p.Id))
                if ($ui -match 'Fertig: 1' -or $ui -match 'MP4-Datei umgewandelt') { $fertig = $true; break }
                if ($sw.Elapsed.TotalSeconds -gt 12) { $fertig = $true; break }   # Ziel ist final bereitgestellt
            }
        }
    }
    try {
        if (-not $p.HasExited) { [void]$p.CloseMainWindow(); if (-not $p.WaitForExit(4000)) { Stop-Process -Id $p.Id -Force } }
    } catch { }
    $log = Join-Path (Split-Path -Parent $AppExe) 'log\dnd_diagnose.log'
    $zeilen = @()
    if (Test-Path -LiteralPath $log) { $zeilen = @(Get-Content -LiteralPath $log -ErrorAction SilentlyContinue | Where-Object { $_.Contains("[$($p.Id)]") }) }
    return [pscustomobject]@{ Fertig = $fertig; ExitCode = $(if ($p.HasExited) { $p.ExitCode } else { $null }); Log = $zeilen }
}

function Get-Streams {
    param([string]$Ffprobe, [string]$Datei)
    $j = & $Ffprobe -v error -show_entries stream=codec_type,codec_name -of json -- $Datei | ConvertFrom-Json
    $liste = @()
    foreach ($s in $j.streams) { $liste += [pscustomobject]@{ Typ = [string]$s.codec_type; Codec = [string]$s.codec_name } }
    return $liste
}

function Get-PaketZahlen {
    param([string]$Ffprobe, [string]$Datei)
    $o = & $Ffprobe -v error -count_packets -show_entries stream=codec_type,nb_read_packets -of csv=p=0 -- $Datei
    $h = @{}
    foreach ($l in $o) {
        $f = $l -split ','
        if ($f.Count -ge 2 -and -not $h.ContainsKey($f[0])) { $h[$f[0]] = $f[1] }
    }
    return $h
}

function Test-GleichePakete {
    param([string]$Name, [string]$Ffprobe, [string]$Quelle, [string]$Ziel)
    $a = Get-PaketZahlen $Ffprobe $Quelle
    $b = Get-PaketZahlen $Ffprobe $Ziel
    $ok = ($a['video'] -and $b['video'] -and $a['video'] -eq $b['video'] -and $a['audio'] -and $b['audio'] -and $a['audio'] -eq $b['audio'])
    Test-Pass $Name $ok ("Quelle video=$($a['video']) audio=$($a['audio']); Ziel video=$($b['video']) audio=$($b['audio'])")
}

function Test-Raster {
    param([string]$Name, [string]$Ffprobe, [string]$Ziel)
    if (-not (Test-Path -LiteralPath $Ziel -PathType Leaf)) { Test-Pass $Name $false 'Ziel fehlt'; return }
    $info = & $Ffprobe -v error -select_streams v:0 -show_entries stream=r_frame_rate,avg_frame_rate,time_base -of json -- $Ziel | ConvertFrom-Json
    $v = $info.streams[0]
    $j = & $Ffprobe -v error -select_streams v:0 -show_entries packet=pts,dts -of json -- $Ziel | ConvertFrom-Json
    $pts = @($j.packets | ForEach-Object { [long]$_.pts })
    $dts = @($j.packets | ForEach-Object { [long]$_.dts })
    $sortiert = @($pts | Sort-Object -Unique)
    # Zielraster aus der (von mp4fpsmod gesetzten) Ausgaberate und Zeitbasis ableiten: PTS-Abstand = Zeiteinheiten je Bild.
    $rateTeile = ([string]$v.r_frame_rate) -split '/'
    $tbTeile = ([string]$v.time_base) -split '/'
    $schritt = 0
    if ($rateTeile.Count -eq 2 -and $tbTeile.Count -eq 2 -and [double]$rateTeile[0] -gt 0 -and [double]$rateTeile[1] -gt 0) {
        $fps = [double]$rateTeile[0] / [double]$rateTeile[1]
        $schritt = [int][Math]::Round(([double]$tbTeile[1] / [double]$tbTeile[0]) / $fps)
    }
    $rasterOk = ($schritt -gt 0)
    $n = [Math]::Min(60, $sortiert.Count)
    if ($sortiert.Count -lt 24) { $rasterOk = $false }
    for ($i = 1; $i -lt $n; $i++) { if (($sortiert[$i] - $sortiert[$i - 1]) -ne $schritt) { $rasterOk = $false } }
    $dtsOk = $true
    for ($i = 1; $i -lt $dts.Count; $i++) { if ($dts[$i] -lt $dts[$i - 1]) { $dtsOk = $false } }
    $dtsLePts = $true
    for ($i = 0; $i -lt $pts.Count; $i++) { if ($dts[$i] -gt $pts[$i]) { $dtsLePts = $false } }
    # Uebliche Zielrate (24er-Fixture: 24/1 oder 24000/1001), r_frame_rate = avg_frame_rate, konstantes PTS-Raster.
    $rateOk = ($v.r_frame_rate -eq $v.avg_frame_rate) -and ($v.r_frame_rate -eq '24/1' -or $v.r_frame_rate -eq '24000/1001')
    $ok = ($rateOk -and $rasterOk -and $dtsOk -and $dtsLePts)
    Test-Pass $Name $ok ("r_frame_rate=$($v.r_frame_rate) avg_frame_rate=$($v.avg_frame_rate) time_base=$($v.time_base) ptsAbstand=$schritt rasterOk=$rasterOk dtsMonoton=$dtsOk dtsLePts=$dtsLePts pakete=$($pts.Count)")
}

try {
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    $entpackt = Join-Path $work 'entpackt'
    New-Item -ItemType Directory -Path $entpackt -Force | Out-Null
    [IO.Compression.ZipFile]::ExtractToDirectory($Zip, $entpackt)
    $appName = ([IO.Path]::GetFileNameWithoutExtension($Zip)) -replace '_portable$', ''
    $appOrdner = Join-Path $entpackt $appName
    $exeName = "$appName.exe"
    $appExe = Join-Path $appOrdner $exeName
    if ($Keep) { Write-Host "Testordner: $work" }

    "== Entpackte Auslieferung =="
    $erwartetDateien = @(
        $exeName, 'ffmpeg.exe', 'ffprobe.exe', 'mp4fpsmod.exe', 'LIESMICH.txt',
        'LIZENZEN\QUELLCODE.txt', 'LIZENZEN\FFmpeg\QUELLCODE.txt', 'LIZENZEN\FFmpeg\LICENSE.md',
        'LIZENZEN\FFmpeg\COPYING.GPLv3.txt', 'LIZENZEN\FFmpeg\COPYING.LGPLv3.txt',
        'LIZENZEN\FFmpeg\COPYING.GPLv2.txt', 'LIZENZEN\FFmpeg\COPYING.LGPLv2.1.txt',
        'LIZENZEN\FFmpeg\README-9.1-full_build-gyan.txt', 'LIZENZEN\mp4fpsmod\COPYING.txt', 'LIZENZEN\mp4fpsmod\README.txt'
    )
    $fehlend = @($erwartetDateien | Where-Object { -not (Test-Path -LiteralPath (Join-Path $appOrdner $_) -PathType Leaf) })
    Test-Pass 'dateiliste_vollstaendig' ($fehlend.Count -eq 0) ("fehlt: " + ($fehlend -join ', '))
    $erwartetHash = @{
        'ffmpeg.exe'    = '3AB4A9C404504EBFF6662D6A48661DB952F88EE7FB7D5949A711CAD7A763B2CF'
        'ffprobe.exe'   = 'FF181A5B52664AAE7A9F673C3A718440706B33511E8A3E38064FF4F21F1A7BED'
        'mp4fpsmod.exe' = '1B7707FE196429D228A177B6EC2BB6385D6E36FF5D4896D7C696E50A53D02B53'
    }
    foreach ($n in $erwartetHash.Keys) {
        $h = (Get-FileHash -LiteralPath (Join-Path $appOrdner $n) -Algorithm SHA256).Hash
        Test-Pass "sha256_$n" ($h -eq $erwartetHash[$n]) "ist $h"
    }
    $fv = (Get-Item -LiteralPath $appExe).VersionInfo.FileVersion
    $erwarteteVersion = ($appName -replace '^mkv2mp4_v', '') + '.0.0'
    Test-Pass 'exe_dateiversion' ($fv -eq $erwarteteVersion) "ist $fv"
    $ffprobe = Join-Path $appOrdner 'ffprobe.exe'

    "== Testdaten erzeugen (nur %TEMP%, mit System-ffmpeg) =="
    $q = Join-Path $work 'quellen'
    New-Item -ItemType Directory -Path $q -Force | Out-Null
    & $sysffmpeg -y -v error -f lavfi -i 'testsrc=size=320x240:rate=24:duration=6' -f lavfi -i 'sine=frequency=440:sample_rate=48000:duration=6' -c:v libx264 -pix_fmt yuv420p -g 24 -c:a aac -shortest -f matroska "$q\test.mkv"
    if ($LASTEXITCODE -ne 0) { throw 'Fixture test.mkv fehlgeschlagen.' }
    & $sysffmpeg -y -v error -f lavfi -i 'testsrc=size=320x240:rate=24:duration=6' -f lavfi -i 'sine=frequency=440:sample_rate=48000:duration=6' -c:v libx264 -pix_fmt yuv420p -g 24 -c:a aac -shortest -f mpegts "$q\ts_test.ts"
    if ($LASTEXITCODE -ne 0) { throw 'Fixture ts_test.ts fehlgeschlagen.' }
    & $sysffmpeg -y -v error -f lavfi -i 'testsrc=size=320x240:rate=30000/1001:duration=12' -f lavfi -i 'sine=frequency=440:sample_rate=48000:duration=12' -vf "select='not(eq(mod(n\,5)\,4))'" -fps_mode passthrough -c:v libx264 -pix_fmt yuv420p -g 48 -c:a aac -video_track_timescale 30000 -f mp4 "$q\grid.mp4"
    if ($LASTEXITCODE -ne 0) { throw 'Fixture grid.mp4 fehlgeschlagen.' }
    & $sysffmpeg -y -v error -i "$q\grid.mp4" -map 0 -c copy -f matroska "$q\gridmkv.mkv"
    if ($LASTEXITCODE -ne 0) { throw 'Fixture gridmkv.mkv fehlgeschlagen.' }
    Copy-Item -LiteralPath "$q\test.mkv" -Destination "$q\fake.mkv"
    Copy-Item -LiteralPath "$q\test.mkv" -Destination "$q\move.mkv"
    $fakebin = Join-Path $work 'fakebin'
    New-Item -ItemType Directory -Path $fakebin -Force | Out-Null
    foreach ($n in 'ffmpeg.exe', 'ffprobe.exe', 'mp4fpsmod.exe') { Copy-Item -LiteralPath "$env:WINDIR\System32\where.exe" -Destination (Join-Path $fakebin $n) }
    $minPath = "$env:WINDIR\System32;$env:WINDIR"
    $fakePath = "$fakebin;$minPath"

    "== Laeufe mit minimalem PATH (nur Windows-Systemordner) =="
    $r = Invoke-Portable $appExe "$q\test.mkv" "$q\test.mp4" $minPath
    Test-Pass 'mkv_konvertierung_ohne_ffmpeg_in_PATH' ($r.Fertig -and (Test-Path -LiteralPath "$q\test.mp4")) ("fertig=$($r.Fertig) log: " + ($r.Log | Select-Object -Last 3))
    Test-GleichePakete 'mkv_paketgleich' $ffprobe "$q\test.mkv" "$q\test.mp4"
    $sMkv = Get-Streams $ffprobe "$q\test.mp4"
    Test-Pass 'mkv_codecs' (($sMkv | Where-Object { $_.Typ -eq 'video' -and $_.Codec -eq 'h264' }).Count -eq 1 -and ($sMkv | Where-Object { $_.Typ -eq 'audio' -and $_.Codec -eq 'aac' }).Count -eq 1) ($sMkv | Out-String)

    $srcTs = Get-Streams $ffprobe "$q\ts_test.ts"
    $r = Invoke-Portable $appExe "$q\ts_test.ts" "$q\ts_test.mp4" $minPath
    Test-Pass 'ts_konvertierung_ohne_ffmpeg_in_PATH' ($r.Fertig -and (Test-Path -LiteralPath "$q\ts_test.mp4")) ("fertig=$($r.Fertig) log: " + ($r.Log | Select-Object -Last 3))
    Test-GleichePakete 'ts_paketgleich' $ffprobe "$q\ts_test.ts" "$q\ts_test.mp4"
    $sTs = Get-Streams $ffprobe "$q\ts_test.mp4"
    Test-Pass 'ts_nur_video_audio_ohne_datenspur' (($sTs | Where-Object { $_.Typ -eq 'data' }).Count -eq 0 -and ($sTs | Where-Object { $_.Typ -eq 'video' }).Count -eq 1 -and ($sTs | Where-Object { $_.Typ -eq 'audio' }).Count -eq 1) ("Quelle: " + (($srcTs | ForEach-Object { $_.Typ + ':' + $_.Codec }) -join ' ') + " | Ziel: " + (($sTs | ForEach-Object { $_.Typ + ':' + $_.Codec }) -join ' '))

    "== 23,9-Hz-Korrektur mit beiliegendem mp4fpsmod =="
    $r = Invoke-Portable $appExe "$q\gridmkv.mkv" "$q\gridmkv.mp4" $minPath 90
    Test-Pass 'mkv_rasterfehler_konvertiert' ($r.Fertig -and (Test-Path -LiteralPath "$q\gridmkv.mp4")) ("fertig=$($r.Fertig) log: " + ($r.Log | Select-Object -Last 4))
    Test-Raster 'mkv_rasterfehler_korrigiert' $ffprobe "$q\gridmkv.mp4"

    $hashVorher = (Get-FileHash -LiteralPath "$q\grid.mp4" -Algorithm SHA256).Hash
    $r = Invoke-Portable $appExe "$q\grid.mp4" "$q\grid_korrigiert.mp4" $minPath 90
    $hashNachher = (Get-FileHash -LiteralPath "$q\grid.mp4" -Algorithm SHA256).Hash
    Test-Pass 'mp4_rasterfehler_repariert' ($r.Fertig -and (Test-Path -LiteralPath "$q\grid_korrigiert.mp4")) ("fertig=$($r.Fertig) log: " + ($r.Log | Select-Object -Last 4))
    Test-Pass 'mp4_quelle_unveraendert' ($hashVorher -eq $hashNachher)
    Test-Raster 'mp4_rasterfehler_korrigiert' $ffprobe "$q\grid_korrigiert.mp4"

    "== Bevorzugung der beiliegenden Hilfsprogramme (PATH zeigt auf unpassende Programme) =="
    $r = Invoke-Portable $appExe "$q\fake.mkv" "$q\fake.mp4" $fakePath
    Test-Pass 'fake_PATH_wird_nicht_benutzt' ($r.Fertig -and (Test-Path -LiteralPath "$q\fake.mp4")) ("fertig=$($r.Fertig) log: " + ($r.Log | Select-Object -Last 3))
    Test-GleichePakete 'fake_PATH_paketgleich' $ffprobe "$q\fake.mkv" "$q\fake.mp4"

    "== Ordner verschieben und umbenennen =="
    $neu = Join-Path $work 'anderer_Ort\mkv2mp4_umbenannt'
    New-Item -ItemType Directory -Path (Split-Path -Parent $neu) -Force | Out-Null
    Move-Item -LiteralPath $appOrdner -Destination $neu
    $appOrdner = $neu
    $appExe = Join-Path $neu $exeName
    $ffprobe = Join-Path $neu 'ffprobe.exe'
    Test-Pass 'ordner_verschoben' ((Test-Path -LiteralPath $appExe) -and -not (Test-Path -LiteralPath (Join-Path $entpackt $appName)))
    $r = Invoke-Portable $appExe "$q\move.mkv" "$q\move.mp4" $minPath
    Test-Pass 'konvertierung_nach_verschieben' ($r.Fertig -and (Test-Path -LiteralPath "$q\move.mp4")) ("fertig=$($r.Fertig) log: " + ($r.Log | Select-Object -Last 3))
    Test-GleichePakete 'verschoben_paketgleich' $ffprobe "$q\move.mkv" "$q\move.mp4"
    $reste = @(Get-ChildItem -LiteralPath $q -Filter '*.mkv2mp4-part' -ErrorAction SilentlyContinue)
    Test-Pass 'keine_temporaren_reste' ($reste.Count -eq 0) ("Reste: " + ($reste.Name -join ', '))
}
finally {
    foreach ($p in $procs) { try { if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force } } catch { } }
    if (-not $Keep) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}
if ($fehler -gt 0) { throw "$fehler Portable-Regressionstest(s) fehlgeschlagen." }
Write-Host 'Alle Portable-Regressionstests erfolgreich.'
