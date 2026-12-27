#Requires -Version 7
<#
    ImportRegression.ps1 - automatisierte Regressionstests fuer Dateiimport und Titelversion.
    Aufruf: pwsh -NoProfile -File .\tests\ImportRegression.ps1 [-Exe .\dist\mkv2mp4_v<version>.exe]
    Legt Testdateien nur in %TEMP% an, startet die EXE minimiert und beendet sie immer wieder.
    Die Faelle nutzen den regulaeren Importweg (-dateien), nicht nur interne Methoden.
#>
param([string]$Exe = (Join-Path $PSScriptRoot '..\dist\mkv2mp4_v3.83.exe'))
$ErrorActionPreference = 'Stop'
$Exe = [IO.Path]::GetFullPath($Exe)
if (-not (Test-Path -LiteralPath $Exe)) { throw "EXE fehlt: $Exe" }
$ffmpeg = (Get-Command ffmpeg -ErrorAction Stop).Source
$dir = Join-Path $env:TEMP ('mkv2mp4_regression_' + [Guid]::NewGuid().ToString('N'))
$log = Join-Path (Split-Path $Exe -Parent) 'log\dnd_diagnose.log'
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$procs = New-Object System.Collections.Generic.List[Diagnostics.Process]
$fehler = 0

function Invoke-Fall {
    param([string]$Name, [string]$Pfad, [string]$Erwartet, [string]$TitelMuster = '',
          [string]$Schalter = '', [string]$ZielDarfNichtEntstehen = '', [string]$ZielMussInhaltHaben = '')
    $args = '-dndlog ' + $Schalter + ' -dateien "' + $Pfad + '"'
    $p = Start-Process -FilePath $Exe -ArgumentList $args -WindowStyle Minimized -PassThru
    $procs.Add($p)
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $treffer = $null
    while ($sw.ElapsedMilliseconds -lt 20000) {
        Start-Sleep -Milliseconds 200
        if (Test-Path -LiteralPath $log) {
            $treffer = Get-Content -LiteralPath $log -ErrorAction SilentlyContinue |
                Where-Object { $_.Contains("[$($p.Id)] Import per Zugabe") } | Select-Object -Last 1
            if ($treffer) { break }
        }
        if ($p.HasExited) { break }
    }
    $zeilen = @()
    if (Test-Path -LiteralPath $log) {
        $zeilen = Get-Content -LiteralPath $log -ErrorAction SilentlyContinue |
            Where-Object { $_.Contains("[$($p.Id)]") }
    }
    $titel = ''
    try { $p.Refresh(); $titel = $p.MainWindowTitle } catch { }
    $text = [string]::Join("`n", $zeilen)
    $ok = [bool]$treffer -and [regex]::IsMatch($text, $Erwartet, [Text.RegularExpressions.RegexOptions]::Singleline)
    if ($TitelMuster -and $titel -notmatch $TitelMuster) { $ok = $false }
    if ($ZielDarfNichtEntstehen -and (Test-Path -LiteralPath $ZielDarfNichtEntstehen)) { $ok = $false }
    if ($ZielMussInhaltHaben -and (Test-Path -LiteralPath $ZielMussInhaltHaben)) {
        if ((Get-Content -LiteralPath $ZielMussInhaltHaben -Raw).Trim() -ne 'ALT-ZIEL') { $ok = $false }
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
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24:duration=1' -c:v mpeg2video -q:v 5 -f matroska $inkompatibel
    $inkompatibelZiel = Join-Path $dir 'inkompatibel.mp4'
    Set-Content -LiteralPath $inkompatibelZiel -Value 'ALT-ZIEL' -Encoding ASCII
    $version = (Get-Item -LiteralPath $Exe).VersionInfo.FileVersion.Split('.')[0..1] -join '.'
    $titelMuster = [regex]::Escape("v$version")

    Invoke-Fall 'gueltige_MKV' $gueltig 'ffprobe Analyse: .*Exit=0,.*Import per Zugabe: 1 abgelegt, 1 neu' $titelMuster
    Invoke-Fall 'beschaedigte_MKV' $kaputt 'ffprobe Analyse: .*Exit=1,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen'
    Invoke-Fall 'beschaedigte_MP4' $kaputtMp4 'ffprobe Analyse: .*Exit=1,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart' '' $kaputtMp4Ziel
    Invoke-Fall 'beschaedigte_MKV_vorhandenes_Ziel' $kaputtMkv2 'ffprobe Analyse: .*Exit=1,.*Import per Zugabe: 1 abgelegt, 1 neu, .*0 abgewiesen' '' '-autostart' '' $kaputtMkv2Ziel
    Invoke-Fall 'inkompatibler_Hauptcodec' $inkompatibel 'ffprobe Analyse: .*Exit=0,.*Import per Zugabe: 1 abgelegt, 1 neu' '' '-autostart' (Join-Path $dir 'neu_darf_nicht_entstehen.mp4') $inkompatibelZiel
    Invoke-Fall 'nicht_erreichbar' (Join-Path $dir 'fehlt.mkv') 'Abgewiesen \(nicht erreichbar\).*Import per Zugabe: 1 abgelegt, 0 neu, .*1 abgewiesen'
    Invoke-Fall 'nicht_unterstuetzt' $txt 'Abgewiesen \(Endung\).*Import per Zugabe: 1 abgelegt, 0 neu, .*1 abgewiesen'
}
finally {
    foreach ($p in $procs) { try { if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force } } catch { } }
    Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fehler -gt 0) { throw "$fehler Regressionstest(s) fehlgeschlagen." }
Write-Host 'Alle Import-Regressionstests erfolgreich.'
