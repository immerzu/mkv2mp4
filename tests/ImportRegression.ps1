#Requires -Version 7
<#
    ImportRegression.ps1 - automatisierte Regressionstests fuer Dateiimport und Titelversion.
    Aufruf: pwsh -NoProfile -File .\tests\ImportRegression.ps1 [-Exe .\dist\mkv2mp4_v<version>.exe]
    Legt Testdateien nur in %TEMP% an, startet die EXE minimiert und beendet sie immer wieder.
    Die Faelle nutzen den regulaeren Importweg (-dateien), nicht nur interne Methoden.
#>
param([string]$Exe = (Join-Path $PSScriptRoot '..\dist\mkv2mp4_v3.90.exe'))
$ErrorActionPreference = 'Stop'
$Exe = [IO.Path]::GetFullPath($Exe)
if (-not (Test-Path -LiteralPath $Exe)) { throw "EXE fehlt: $Exe" }
$ffmpeg = (Get-Command ffmpeg -ErrorAction Stop).Source
$ffprobe = (Get-Command ffprobe -ErrorAction Stop).Source
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
try { Add-Type -AssemblyName UIAutomationClient; Add-Type -AssemblyName UIAutomationTypes } catch { }
$dir = Join-Path $env:TEMP ('mkv2mp4_regression_' + [Guid]::NewGuid().ToString('N'))
$log = Join-Path (Split-Path $Exe -Parent) 'log\dnd_diagnose.log'
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$procs = New-Object System.Collections.Generic.List[Diagnostics.Process]
$fehler = 0

function Test-GueltigeMp4 {
    param([string]$Pfad)
    if (-not (Test-Path -LiteralPath $Pfad)) { return $false }
    try {
        $out = & $ffprobe -v error -select_streams v:0 -show_entries stream=codec_name -of csv=p=0 $Pfad 2>$null
        return ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace([string]$out))
    } catch { return $false }
}

function Get-UiTexts {
    param([int]$ProcessId)
    try {
        $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $ProcessId)
        $root = [Windows.Automation.AutomationElement]::RootElement.FindFirst([Windows.Automation.TreeScope]::Children, $cond)
        if ($null -eq $root) { return @() }
        $all = $root.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition)
        $texte = New-Object System.Collections.Generic.List[string]
        foreach ($e in $all) { $n = $e.Current.Name; if (-not [string]::IsNullOrWhiteSpace($n)) { $texte.Add($n) } }
        return $texte.ToArray()
    } catch { return @() }
}

function Invoke-Fall {
    param([string]$Name, [string]$Pfad, [string]$Erwartet, [string]$TitelMuster = '',
          [string]$Schalter = '', [string]$ZielDarfNichtEntstehen = '', [string]$ZielMussInhaltHaben = '',
          [string]$ZielMussUeberschriebenSein = '', [string]$WarteAufDatei = '', [int]$NachWarteMs = 0,
          [string]$TestExe = '', [string]$TestLog = '', [string]$UiMuss = '', [string]$UiDarfNicht = '',
          [string]$Marker = '')
    $laufExe = if ($TestExe) { $TestExe } else { $Exe }
    $laufLog = if ($TestLog) { $TestLog } else { $log }
    if ($Marker) { Set-Content -LiteralPath $Marker -Value '1' -Encoding ASCII }
    $args = '-dndlog ' + $Schalter + ' -dateien "' + $Pfad + '"'
    $p = Start-Process -FilePath $laufExe -ArgumentList $args -WindowStyle Minimized -PassThru
    $procs.Add($p)
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $treffer = $null
    while ($sw.ElapsedMilliseconds -lt 20000) {
        Start-Sleep -Milliseconds 200
        if (Test-Path -LiteralPath $laufLog) {
            $treffer = Get-Content -LiteralPath $laufLog -ErrorAction SilentlyContinue |
                Where-Object { $_.Contains("[$($p.Id)] Import per Zugabe") } | Select-Object -Last 1
            if ($treffer) { break }
        }
        if ($p.HasExited) { break }
    }
    $zeilen = @()
    if (Test-Path -LiteralPath $laufLog) {
        $zeilen = Get-Content -LiteralPath $laufLog -ErrorAction SilentlyContinue |
            Where-Object { $_.Contains("[$($p.Id)]") }
    }
    $titel = ''
    try { $p.Refresh(); $titel = $p.MainWindowTitle } catch { }
    $text = [string]::Join("`n", $zeilen)
    if ($NachWarteMs -gt 0) { Start-Sleep -Milliseconds $NachWarteMs }
    if ($WarteAufDatei) {
        $tw = [Diagnostics.Stopwatch]::StartNew()
        while ($tw.ElapsedMilliseconds -lt 15000 -and -not (Test-GueltigeMp4 $WarteAufDatei)) { Start-Sleep -Milliseconds 150 }
        try { $p.Refresh(); $titel = $p.MainWindowTitle } catch { }
    }
    if ($ZielMussUeberschriebenSein) {
        $tw = [Diagnostics.Stopwatch]::StartNew()
        while ($tw.ElapsedMilliseconds -lt 10000) {
            if ((Test-Path -LiteralPath $ZielMussUeberschriebenSein) -and (Test-GueltigeMp4 $ZielMussUeberschriebenSein)) { break }
            Start-Sleep -Milliseconds 150
        }
        try { $p.Refresh(); $titel = $p.MainWindowTitle } catch { }
    }
    $uiText = ''
    if ($UiMuss -or $UiDarfNicht) {
        for ($versuch = 0; $versuch -lt 15; $versuch++) {
            $uiArr = @(Get-UiTexts $p.Id); $uiText = [string]::Join("`n", $uiArr)
            $mussOk = (-not $UiMuss) -or [regex]::IsMatch($uiText, $UiMuss, [Text.RegularExpressions.RegexOptions]::Singleline)
            $darfOk = (-not $UiDarfNicht) -or -not [regex]::IsMatch($uiText, $UiDarfNicht, [Text.RegularExpressions.RegexOptions]::Singleline)
            if ($mussOk -and $darfOk) { break }
            Start-Sleep -Milliseconds 100
        }
    }
    $ok = [bool]$treffer -and [regex]::IsMatch($text, $Erwartet, [Text.RegularExpressions.RegexOptions]::Singleline)
    if ($TitelMuster -and $titel -notmatch $TitelMuster) { $ok = $false }
    if ($UiMuss -and -not [regex]::IsMatch($uiText, $UiMuss, [Text.RegularExpressions.RegexOptions]::Singleline)) { $ok = $false }
    if ($UiDarfNicht -and [regex]::IsMatch($uiText, $UiDarfNicht, [Text.RegularExpressions.RegexOptions]::Singleline)) { $ok = $false }
    if ($ZielDarfNichtEntstehen -and (Test-Path -LiteralPath $ZielDarfNichtEntstehen)) { $ok = $false }
    if ($ZielMussInhaltHaben -and (Test-Path -LiteralPath $ZielMussInhaltHaben)) {
        if ((Get-Content -LiteralPath $ZielMussInhaltHaben -Raw).Trim() -ne 'ALT-ZIEL') { $ok = $false }
    }
    if ($ZielMussInhaltHaben -and -not (Test-Path -LiteralPath $ZielMussInhaltHaben)) { $ok = $false }
    if ($WarteAufDatei -and -not (Test-GueltigeMp4 $WarteAufDatei)) { $ok = $false }
    if ($ZielMussUeberschriebenSein) {
        if (-not (Test-Path -LiteralPath $ZielMussUeberschriebenSein)) { $ok = $false }
        else {
            if ((Get-Content -LiteralPath $ZielMussUeberschriebenSein -Raw).Trim() -eq 'ALT-ZIEL') { $ok = $false }
            if (-not (Test-GueltigeMp4 $ZielMussUeberschriebenSein)) { $ok = $false }
        }
    }
    if ($ok) { Write-Host "PASS $Name ($($sw.ElapsedMilliseconds) ms)" }
    else { $script:fehler++; Write-Host "FAIL $Name (erwartet: $Erwartet; Titel: '$titel')" }
    try { if (-not $p.HasExited) { [void]$p.CloseMainWindow(); if (-not $p.WaitForExit(3000)) { Stop-Process -Id $p.Id -Force } } } catch { }
}

try {
    $gueltig = Join-Path $dir 'gueltig.mkv'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24' -f lavfi -i 'sine=frequency=440' -t 1 -c:v mpeg4 -c:a aac -shortest $gueltig
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $gueltig)) { throw 'Test-MKV konnte nicht erzeugt werden.' }
    $kaputt = Join-Path $dir 'kaputt.mkv'
    Set-Content -LiteralPath $kaputt -Value 'kein gueltiges Matroska' -Encoding ASCII
    $txt = Join-Path $dir 'notiz.txt'
    Set-Content -LiteralPath $txt -Value 'keine Videodatei' -Encoding ASCII
    $kaputtMp4 = Join-Path $dir 'kaputt.mp4'
    Set-Content -LiteralPath $kaputtMp4 -Value 'kein gueltiges MP4' -Encoding ASCII
    $kaputtMp4Ziel = Join-Path $dir 'kaputt_korrigiert.mp4'
    Set-Content -LiteralPath $kaputtMp4Ziel -Value 'ALT-ZIEL' -Encoding ASCII
    $kaputtMkv2 = Join-Path $dir 'kaputt_mit_ziel.mkv'
    Set-Content -LiteralPath $kaputtMkv2 -Value 'kein gueltiges Matroska' -Encoding ASCII
    $kaputtMkv2Ziel = Join-Path $dir 'kaputt_mit_ziel.mp4'
    Set-Content -LiteralPath $kaputtMkv2Ziel -Value 'ALT-ZIEL' -Encoding ASCII
    $inkompatibel = Join-Path $dir 'inkompatibel.mkv'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=1' -f lavfi -i 'sine=frequency=440:duration=1' -c:v mpeg2video -q:v 5 -c:a aac -shortest -f matroska $inkompatibel
    $inkompatibelZiel = Join-Path $dir 'inkompatibel.mp4'
    Set-Content -LiteralPath $inkompatibelZiel -Value 'ALT-ZIEL' -Encoding ASCII
    $tinyMp4 = Join-Path $dir 'wenige_pts.mp4'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=0.5' -f lavfi -i 'sine=frequency=440:duration=0.5' -c:v mpeg4 -q:v 5 -c:a aac -shortest -movflags +faststart $tinyMp4
    $ohneTonMkv = Join-Path $dir 'ohne_ton.mkv'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=2' -c:v mpeg4 -q:v 5 $ohneTonMkv
    $ohneTonMitZiel = Join-Path $dir 'ohne_ton_mit_ziel.mkv'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=2' -c:v mpeg4 -q:v 5 $ohneTonMitZiel
    $ohneTonMitZielZiel = Join-Path $dir 'ohne_ton_mit_ziel.mp4'
    Set-Content -LiteralPath $ohneTonMitZielZiel -Value 'ALT-ZIEL' -Encoding ASCII
    $ohneTonMp4 = Join-Path $dir 'ohne_ton_video.mp4'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=2' -c:v mpeg4 -q:v 5 -movflags +faststart $ohneTonMp4
    $ohneTonMp4MitZiel = Join-Path $dir 'ohne_ton_video_mit_ziel.mp4'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=2' -c:v mpeg4 -q:v 5 -movflags +faststart $ohneTonMp4MitZiel
    $ohneTonMp4MitZielZiel = Join-Path $dir 'ohne_ton_video_mit_ziel_korrigiert.mp4'
    Set-Content -LiteralPath $ohneTonMp4MitZielZiel -Value 'ALT-ZIEL' -Encoding ASCII
    $konvertieren = Join-Path $dir 'konvertieren.mkv'
    Copy-Item -LiteralPath $gueltig -Destination $konvertieren
    $ueberschreiben = Join-Path $dir 'ueberschreiben.mkv'
    Copy-Item -LiteralPath $gueltig -Destination $ueberschreiben
    $ueberschreibenZiel = Join-Path $dir 'ueberschreiben.mp4'
    Set-Content -LiteralPath $ueberschreibenZiel -Value 'ALT-ZIEL' -Encoding ASCII
    $behalten = Join-Path $dir 'behalten.mkv'
    Copy-Item -LiteralPath $gueltig -Destination $behalten
    $behaltenZiel = Join-Path $dir 'behalten.mp4'
    Set-Content -LiteralPath $behaltenZiel -Value 'ALT-ZIEL' -Encoding ASCII
    $behalten2 = Join-Path $dir 'behalten2.mkv'
    Copy-Item -LiteralPath $gueltig -Destination $behalten2
    $behalten2Ziel = Join-Path $dir 'behalten2.mp4'
    Set-Content -LiteralPath $behalten2Ziel -Value 'ALT-ZIEL' -Encoding ASCII
    # MPEG-Transportstrom (.ts): wie MKV, Ziel <Name>.mp4 neben der Quelle
    $tsGueltig = Join-Path $dir 'gueltig.ts'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=3' -f lavfi -i 'sine=frequency=440:duration=3' -c:v libx264 -pix_fmt yuv420p -g 12 -c:a aac -shortest -f mpegts $tsGueltig
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $tsGueltig)) { throw 'Test-TS konnte nicht erzeugt werden.' }
    $tsKonvertieren = Join-Path $dir 'ts_konvertieren.ts'
    Copy-Item -LiteralPath $tsGueltig -Destination $tsKonvertieren
    $tsGross = Join-Path $dir 'GROSS.TS'
    Copy-Item -LiteralPath $tsGueltig -Destination $tsGross
    $tsBehalten = Join-Path $dir 'ts_behalten.ts'
    Copy-Item -LiteralPath $tsGueltig -Destination $tsBehalten
    $tsBehaltenZiel = Join-Path $dir 'ts_behalten.mp4'
    Set-Content -LiteralPath $tsBehaltenZiel -Value 'ALT-ZIEL' -Encoding ASCII
    $tsOhneTon = Join-Path $dir 'ts_ohne_ton.ts'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=2' -c:v libx264 -pix_fmt yuv420p -f mpegts $tsOhneTon
    $tsInkompatibel = Join-Path $dir 'ts_inkompatibel.ts'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=2' -f lavfi -i 'sine=frequency=440:duration=2' -c:v mpeg2video -q:v 5 -c:a aac -shortest -f mpegts $tsInkompatibel
    $tsKaputt = Join-Path $dir 'ts_kaputt.ts'
    Set-Content -LiteralPath $tsKaputt -Value 'kein gueltiger Transportstrom' -Encoding ASCII
    $m2ts = Join-Path $dir 'film.m2ts'
    Copy-Item -LiteralPath $tsGueltig -Destination $m2ts
    $tsOrdner = Join-Path $dir 'ts_ordner'
    New-Item -ItemType Directory -Path (Join-Path $tsOrdner 'unter') -Force | Out-Null
    Copy-Item -LiteralPath $tsGueltig -Destination (Join-Path $tsOrdner 'a.ts')
    Copy-Item -LiteralPath $gueltig -Destination (Join-Path $tsOrdner 'unter\b.mkv')
    Copy-Item -LiteralPath $tsGueltig -Destination (Join-Path $tsOrdner 'unter\c.TS')
    Set-Content -LiteralPath (Join-Path $tsOrdner 'notiz.txt') -Value 'x' -Encoding ASCII
    $version = (Get-Item -LiteralPath $Exe).VersionInfo.FileVersion.Split('.')[0..1] -join '.'
    $titelMuster = [regex]::Escape("v$version")

    Invoke-Fall 'gueltige_MKV' $gueltig 'ffprobe Analyse: .*Exit=0,.*Import per Zugabe: 1 abgelegt, 1 neu' $titelMuster -UiMuss 'Wartet · OK'
    Invoke-Fall 'ohne_Tonspur_MKV' $ohneTonMkv 'Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart -alle' (Join-Path $dir 'ohne_ton.mp4') '' '' '' 1500 -UiMuss 'Fehlerhaft – ohne Tonspur' -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'ohne_Tonspur_MKV_vorhandenes_Ziel' $ohneTonMitZiel 'Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart -alle' '' $ohneTonMitZielZiel '' '' 1000 -UiMuss 'Fehlerhaft – ohne Tonspur' -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'ohne_Tonspur_MP4' $ohneTonMp4 'Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart -alle' (Join-Path $dir 'ohne_ton_video_korrigiert.mp4') '' '' '' 1500 -UiMuss 'Fehlerhaft – ohne Tonspur' -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'ohne_Tonspur_MP4_vorhandenes_Ziel' $ohneTonMp4MitZiel 'Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart -alle' '' $ohneTonMp4MitZielZiel '' '' 1000 -UiMuss 'Fehlerhaft – ohne Tonspur' -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'beschaedigte_MKV' $kaputt 'ffprobe Analyse: .*Exit=1,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' -UiMuss 'Fehler: 1'
    Invoke-Fall 'beschaedigte_MP4' $kaputtMp4 'ffprobe Analyse: .*Exit=1,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart' '' $kaputtMp4Ziel -UiMuss 'Fehler: 1'
    Invoke-Fall 'beschaedigte_MKV_vorhandenes_Ziel' $kaputtMkv2 'ffprobe Analyse: .*Exit=1,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart' '' $kaputtMkv2Ziel -UiMuss 'Fehler: 1'
    Invoke-Fall 'inkompatibler_Hauptcodec' $inkompatibel 'ffprobe Analyse: .*Exit=0,.*Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart' (Join-Path $dir 'inkompatibel_neu_darf_nicht_entstehen.mp4') $inkompatibelZiel -UiMuss 'Auswahl · 23,9-Hz ungeprüft'
    Invoke-Fall 'nicht_erreichbar' (Join-Path $dir 'fehlt.mkv') 'Abgewiesen \(nicht erreichbar\).*Import per Zugabe: 1 abgelegt, 0 neu, .*1 abgewiesen'
    Invoke-Fall 'nicht_unterstuetzt' $txt 'Abgewiesen \(Endung\).*Import per Zugabe: 1 abgelegt, 0 neu, .*1 abgewiesen'
    Invoke-Fall 'ungepruefte_MP4_wenige_PTS' $tinyMp4 'PTS-Nachanalyse.*Code=zu_wenige_video_pts.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart -alle' ($tinyMp4 -replace '\.mp4$','_korrigiert.mp4') '' '' '' 1200 -UiMuss 'Auswahl · 23,9-Hz ungeprüft' -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'konvertierung_autostart_dateien' $konvertieren 'Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart' '' '' '' (Join-Path $dir 'konvertieren.mp4') 0 -UiMuss 'MP4-Datei umgewandelt'
    Invoke-Fall 'cli_ueberschreiben' $ueberschreiben 'Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart -ueberschreiben' '' '' $ueberschreibenZiel '' 0 -UiMuss 'MP4-Datei umgewandelt'
    Invoke-Fall 'cli_behalten' $behalten 'Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart -behalten' '' $behaltenZiel '' '' 1200 -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'cli_ueberschreiben_dann_behalten' $behalten2 'Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart -ueberschreiben -behalten' '' $behalten2Ziel '' '' 1200 -UiDarfNicht 'MP4-Datei umgewandelt'
    $ueberschreiben2 = Join-Path $dir 'ueberschreiben2.mkv'
    Copy-Item -LiteralPath $gueltig -Destination $ueberschreiben2
    $ueberschreiben2Ziel = Join-Path $dir 'ueberschreiben2.mp4'
    Set-Content -LiteralPath $ueberschreiben2Ziel -Value 'ALT-ZIEL' -Encoding ASCII
    Invoke-Fall 'cli_behalten_dann_ueberschreiben' $ueberschreiben2 'Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart -behalten -ueberschreiben' '' '' $ueberschreiben2Ziel '' 0 -UiMuss 'MP4-Datei umgewandelt'

    # TS-Quellen (v3.90): alle Einlesewege nutzen dieselbe Endungspruefung.
    Invoke-Fall 'gueltige_TS' $tsGueltig 'ffprobe Analyse: .*Exit=0,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' $titelMuster -UiMuss 'Wartet .{1,3} OK'
    Invoke-Fall 'gueltige_TS_Grossbuchstaben' $tsGross 'ffprobe Analyse: .*Exit=0,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' -UiMuss 'Wartet .{1,3} OK'
    $tsZiel = Join-Path $dir 'ts_konvertieren.mp4'
    Invoke-Fall 'konvertierung_TS_autostart' $tsKonvertieren 'Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart' '' '' '' $tsZiel 0 -UiMuss 'MP4-Datei umgewandelt'
    $tsOk = $false
    if (Test-Path -LiteralPath $tsZiel) {
        $q = & $ffprobe -v error -count_packets -show_entries stream=codec_type,codec_name,nb_read_packets -of csv=p=0 $tsGueltig 2>$null | Where-Object { $_ -match 'video|audio' } | Sort-Object
        $z = & $ffprobe -v error -count_packets -show_entries stream=codec_type,codec_name,nb_read_packets -of csv=p=0 $tsZiel 2>$null | Where-Object { $_ -match 'video|audio' } | Sort-Object
        $zAlle = @(& $ffprobe -v error -show_entries stream=codec_type -of csv=p=0 $tsZiel 2>$null)
        $tsOk = ((($q -join ';') -eq ($z -join ';')) -and ($zAlle.Count -eq 2) -and ($z.Count -eq 2))
    }
    if ($tsOk) { Write-Host 'PASS ts_ziel_paketgleich_ohne_datenspur' }
    else { $script:fehler++; Write-Host "FAIL ts_ziel_paketgleich_ohne_datenspur (Quelle: $($q -join ';'); Ziel: $($z -join ';'))" }
    Invoke-Fall 'ohne_Tonspur_TS' $tsOhneTon 'Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart -alle' (Join-Path $dir 'ts_ohne_ton.mp4') '' '' '' 1500 -UiMuss 'Fehlerhaft .{1,3} ohne Tonspur' -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'inkompatibler_Hauptcodec_TS' $tsInkompatibel 'ffprobe Analyse: .*Exit=0,.*Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart' (Join-Path $dir 'ts_inkompatibel.mp4') -UiMuss 'Auswahl' -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'beschaedigte_TS' $tsKaputt 'ffprobe Analyse: .*Exit=1,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' -UiMuss 'Fehler: 1'
    Invoke-Fall 'cli_behalten_TS' $tsBehalten 'Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart -behalten' '' $tsBehaltenZiel '' '' 1200 -UiDarfNicht 'MP4-Datei umgewandelt'
    Invoke-Fall 'm2ts_weiterhin_nicht_unterstuetzt' $m2ts 'Abgewiesen \(Endung\).*Import per Zugabe: 1 abgelegt, 0 neu, .*1 abgewiesen'
    Invoke-Fall 'ordnerimport_TS_MKV_TS_gross' $tsOrdner 'Import per Zugabe: 1 abgelegt, 3 neu, .*0 abgewiesen' -UiMuss 'Quelldateien \(MKV/MP4/TS\).{0,6}3'

    # Fake-ffprobe: kombinierter Aufruf liefert 600 Pakete (30 gueltige Video-PTS + 570 pts=N/A),
    # gezielte Nachanalyse liefert 300 Video-PTS oder (mit Marker) Exit 1.
    $fakeDir = Join-Path $dir 'fakeapp'
    New-Item -ItemType Directory -Path $fakeDir -Force | Out-Null
    $fakeExe = Join-Path $fakeDir 'mkv2mp4_fake.exe'
    Copy-Item -LiteralPath $Exe -Destination $fakeExe
    $fakeLog = Join-Path $fakeDir 'log\dnd_diagnose.log'
    $marker = Join-Path $fakeDir 'fail_pts.marker'
    $fakeMkv = Join-Path $fakeDir 'probe.mkv'
    Copy-Item -LiteralPath $gueltig -Destination $fakeMkv
    $fakeCs = @'
using System;
class FakeFfprobe {
  static int Main(string[] args) {
    string all = string.Join(" ", args);
    string dir = AppDomain.CurrentDomain.BaseDirectory;
    if (all.Contains("packet=stream_index,pts")) {
      for (int i=0;i<30;i++) Console.WriteLine("stream_index=0|pts=" + (i*42));
      for (int i=0;i<570;i++) Console.WriteLine("stream_index=1|pts=N/A");
      Console.WriteLine("index=0|codec_name=h264|codec_type=video|width=160|height=120|r_frame_rate=24/1|avg_frame_rate=24/1|time_base=1/1000|duration=2|bit_rate=1000|disposition:default=1|disposition:forced=0|disposition:attached_pic=0|tag:handler_name=VideoHandler");
      Console.WriteLine("index=1|codec_name=aac|codec_type=audio|duration=2|bit_rate=64000|tag:handler_name=SoundHandler");
      Console.WriteLine("duration=2.000000");
      return 0;
    }
    if (all.Contains("-select_streams") && all.Contains("packet=pts")) {
      if (System.IO.File.Exists(System.IO.Path.Combine(dir,"fail_pts.marker"))) {
        Console.Error.WriteLine("simulierter PTS-Nachanalyse-Fehler"); return 1;
      }
      for (int i=0;i<300;i++) Console.WriteLine((i*42).ToString());
      return 0;
    }
    Console.Error.WriteLine("Fake: nicht unterstuetzte Abfrage"); return 1;
  }
}
'@
    $fakeSrc = Join-Path $fakeDir 'fake.cs'
    Set-Content -LiteralPath $fakeSrc -Value $fakeCs -Encoding ASCII
    & $csc /nologo /target:exe "/out:$fakeDir\ffprobe.exe" $fakeSrc
    if ($LASTEXITCODE -ne 0) { throw 'Fake-ffprobe konnte nicht kompiliert werden.' }
    Invoke-Fall 'fake_fehlende_PTS_Nachanalyse_Erfolg' $fakeMkv 'PTS-Nachanalyse Videospur 0: Exit=0,.*Geprueft=True, Betroffen=False, Code=geprueft_ok' -TestExe $fakeExe -TestLog $fakeLog -UiMuss 'Wartet · OK'
    Invoke-Fall 'fake_Nachanalysefehler_dann_Wiederimport' $fakeMkv 'PTS-Nachanalyse Videospur 0: Exit=1,.*Geprueft=False, Betroffen=False, Code=nachanalyse_fehler' -TestExe $fakeExe -TestLog $fakeLog -Marker $marker -UiMuss 'Wartet · 23,9-Hz ungeprüft'
    Remove-Item -LiteralPath $marker -Force -ErrorAction SilentlyContinue
    Invoke-Fall 'fake_Wiederimport_ohne_Fehler_ungepruefte_Datei' $fakeMkv 'PTS-Nachanalyse Videospur 0: Exit=0,.*Geprueft=True, Betroffen=False, Code=geprueft_ok' -TestExe $fakeExe -TestLog $fakeLog -UiMuss 'Wartet · OK'
}
finally {
    foreach ($p in $procs) { try { if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force } } catch { } }
    Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fehler -gt 0) { throw "$fehler Regressionstest(s) fehlgeschlagen." }
Write-Host 'Alle Import-Regressionstests erfolgreich.'
