#Requires -Version 7
<#
    HardeningRegression.ps1 - Haertungstests fuer mkv2mp4.
    Aufruf: pwsh -NoProfile -File .\tests\HardeningRegression.ps1 [-Exe .\dist\mkv2mp4_v3.94.exe]

    - In-Prozess-Tests (tests\HardeningHarness.cs, Reflection) in %TEMP%-Kopien der EXE:
      Argument-Roundtrip (Quoting/Shell-Zeichen/Unicode), PATH mit kaputten Eintraegen,
      lastdir.txt gross/normal, Protokoll > 2000 Zeilen, Log-Rotation, Puffergrenzen mit
      Verlustkennzeichnung, wiederholte Schreibfehler, Zeitlimit mit Prozessaufraeumen,
      langer Diagnose-Dateiname, Laufwerkswurzel in ProgrammOrdner.
    - End-to-End mit der gestarteten EXE: -dateien mit Semikolon im Dateinamen,
      Konvertierung in einem Ordner mit Sonderzeichen/Unicode, Fehlbedienung ohne Absturz.
    Testdaten nur in %TEMP%; gestartete EXEs werden immer beendet.
#>
param([string]$Exe = (Join-Path $PSScriptRoot '..\dist\mkv2mp4_v3.94.exe'))
$ErrorActionPreference = 'Stop'
$Exe = [IO.Path]::GetFullPath($Exe)
if (-not (Test-Path -LiteralPath $Exe)) { throw "EXE fehlt: $Exe" }
try { Add-Type -AssemblyName UIAutomationClient; Add-Type -AssemblyName UIAutomationTypes } catch { }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$ffmpeg = (Get-Command ffmpeg -ErrorAction Stop).Source
$ffprobe = (Get-Command ffprobe -ErrorAction Stop).Source
$harnessCs = Join-Path $PSScriptRoot 'HardeningHarness.cs'
$root = Join-Path $env:TEMP ('mkv2mp4_hardening_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root -Force | Out-Null
$fehler = 0
$harnessExe = Join-Path $root 'harness.exe'

function Compile-Cs([string]$Quelle, [string]$Ziel) {
    & $csc /nologo /target:exe /optimize+ "/out:$Ziel" /reference:System.dll /reference:System.Core.dll $Quelle
    if ($LASTEXITCODE -ne 0) { throw "Kompilieren fehlgeschlagen: $Quelle" }
}

function Invoke-Harness([string]$Name, [string]$Extra = '') {
    $dir = Join-Path $root $Name
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    Copy-Item -LiteralPath $Exe -Destination (Join-Path $dir 'app.exe')
    Copy-Item -LiteralPath $harnessExe -Destination (Join-Path $dir 'harness.exe')
    $h = Join-Path $dir 'harness.exe'
    $appExe = Join-Path $dir 'app.exe'
    if ($Extra) { $out = & $h $appExe $Name $dir $Extra 2>&1 } else { $out = & $h $appExe $Name $dir 2>&1 }
    $code = $LASTEXITCODE
    foreach ($z in $out) { Write-Host ([string]$z) }
    if ($code -eq 0) { Write-Host "PASS Szenario $Name" } else { $script:fehler++; Write-Host "FAIL Szenario $Name (ExitCode $code)" }
}

function Get-UiTexts {
    param([int]$ProcessId)
    try {
        $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ProcessIdProperty, $ProcessId)
        $win = [Windows.Automation.AutomationElement]::RootElement.FindFirst([Windows.Automation.TreeScope]::Children, $cond)
        if ($null -eq $win) { return @() }
        $all = $win.FindAll([Windows.Automation.TreeScope]::Descendants, [Windows.Automation.Condition]::TrueCondition)
        $texte = New-Object System.Collections.Generic.List[string]
        foreach ($e in $all) { $n = $e.Current.Name; if (-not [string]::IsNullOrWhiteSpace($n)) { $texte.Add($n) } }
        return $texte.ToArray()
    } catch { return @() }
}

function Stop-TestApp($Prozess) {
    try {
        if ($Prozess -and -not $Prozess.HasExited) {
            [void]$Prozess.CloseMainWindow()
            if (-not $Prozess.WaitForExit(3000)) { Stop-Process -Id $Prozess.Id -Force }
        }
    } catch { }
}

function Test-GueltigeMp4([string]$Pfad) {
    if (-not (Test-Path -LiteralPath $Pfad)) { return $false }
    try {
        $out = & $ffprobe -v error -select_streams v:0 -show_entries stream=codec_name -of csv=p=0 $Pfad 2>$null
        return ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace([string]$out))
    } catch { return $false }
}

function Finde-AppDir([string]$Name) {
    $dir = Join-Path $root $Name
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    Copy-Item -LiteralPath $Exe -Destination (Join-Path $dir 'app.exe')
    return $dir
}

try {
    Compile-Cs $harnessCs $harnessExe

    $argdumpCs = @'
using System; using System.IO; using System.Text;
class ArgDump {
  static int Main(string[] a) {
    string outp = Environment.GetEnvironmentVariable("ARGDUMP_OUT");
    if (string.IsNullOrEmpty(outp)) return 2;
    StringBuilder sb = new StringBuilder();
    foreach (string s in a) sb.AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(s)));
    File.WriteAllText(outp, sb.ToString(), new UTF8Encoding(false));
    return 0;
  }
}
'@
    Set-Content -LiteralPath (Join-Path $root 'argdump.cs') -Value $argdumpCs -Encoding ASCII
    $argdumpExe = Join-Path $root 'argdump.exe'
    Compile-Cs (Join-Path $root 'argdump.cs') $argdumpExe

    $endlosCs = @'
using System; using System.Threading;
class Endlos {
  static int Main(string[] a) {
    string block = new string('X', 65536);
    while (true) { try { Console.Out.Write(block); Console.Out.Flush(); Console.Error.Write(block); Console.Error.Flush(); } catch { Thread.Sleep(10); } }
  }
}
'@
    Set-Content -LiteralPath (Join-Path $root 'endlos.cs') -Value $endlosCs -Encoding ASCII
    $endlosExe = Join-Path $root 'endlos.exe'
    Compile-Cs (Join-Path $root 'endlos.cs') $endlosExe

    $toolDir = Join-Path $root 'tools'
    New-Item -ItemType Directory -Path $toolDir -Force | Out-Null
    Copy-Item -LiteralPath $argdumpExe -Destination (Join-Path $toolDir 'ffprobe.exe')

    # ---- In-Prozess-Tests (Reflection) ----
    Invoke-Harness 'argumente_roundtrip' $argdumpExe
    Invoke-Harness 'findtool_path' $toolDir
    Invoke-Harness 'lastdir_gross'
    Invoke-Harness 'lastdir_normal'
    Invoke-Harness 'protokoll_viele_zeilen'
    Invoke-Harness 'protokoll_rotation'
    Invoke-Harness 'puffer_grenze'
    Invoke-Harness 'puffer_zeichen'
    Invoke-Harness 'schreibfehler_puffer'
    Invoke-Harness 'run_timeout' $endlosExe
    Invoke-Harness 'diagnose_lang'
    Invoke-Harness 'programmordner_wurzel'

    # ---- End-to-End: -dateien mit Semikolon im Dateinamen ----
    $dir = Finde-AppDir 'e2e_semikolon'
    $mkv = Join-Path $dir 'Film;Teil.mkv'
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24' -f lavfi -i 'sine=frequency=440' -t 1 -c:v mpeg4 -c:a aac -shortest $mkv
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $mkv)) { throw 'Test-MKV konnte nicht erzeugt werden.' }
    $p = Start-Process -FilePath (Join-Path $dir 'app.exe') -ArgumentList ('-sprache de -dateien "' + $mkv + '"') -WindowStyle Minimized -PassThru
    $ok = $false
    $ui = ''
    try {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        while ($sw.ElapsedMilliseconds -lt 10000) {
            Start-Sleep -Milliseconds 400
            $ui = [string]::Join("`n", @(Get-UiTexts $p.Id))
            if ([regex]::IsMatch($ui, 'Gesamt:\s*1\s+Datei')) { $ok = $true; break }
            try { $p.Refresh(); if ($p.HasExited) { break } } catch { }
        }
    } finally { Stop-TestApp $p }
    if ($ok) { Write-Host 'PASS dateien_semikolon (Gesamt: 1 Datei)' }
    else { $fehler++; Write-Host ("FAIL dateien_semikolon (kein Import der Datei mit Semikolon; UI: " + (($ui -replace "`r?`n", ' | ') -replace '\s+', ' ').Substring(0, [Math]::Min(160, (($ui -replace "`r?`n", ' | ') -replace '\s+', ' ').Length)) + ")") }

    # ---- End-to-End: Konvertierung in Ordner mit Sonderzeichen/Unicode ----
    $dir = Finde-AppDir 'e2e_sonderzeichen'
    $filmOrdner = Join-Path $dir 'Ordner & (Test) ^%! äöü 日本語 [x]; Teil'
    New-Item -ItemType Directory -Path $filmOrdner -Force | Out-Null
    $name = 'Film & Ton (1); äöü 日本語.mkv'
    $mkv = Join-Path $filmOrdner $name
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24' -f lavfi -i 'sine=frequency=440' -t 1 -c:v mpeg4 -c:a aac -shortest $mkv
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $mkv)) { throw 'Test-MKV (Sonderzeichen) konnte nicht erzeugt werden.' }
    $hashVor = (Get-FileHash -LiteralPath $mkv -Algorithm SHA256).Hash
    $ziel = Join-Path $filmOrdner ([IO.Path]::GetFileNameWithoutExtension($name) + '.mp4')
    $p = Start-Process -FilePath (Join-Path $dir 'app.exe') -ArgumentList ('-sprache de -autostart -alle -quelle "' + $filmOrdner + '"') -WindowStyle Minimized -PassThru
    $ok = $false
    try {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        while ($sw.ElapsedMilliseconds -lt 45000) {
            Start-Sleep -Milliseconds 300
            if (Test-GueltigeMp4 $ziel) { $ok = $true; break }
            try { $p.Refresh(); if ($p.HasExited) { break } } catch { }
        }
    } finally { Stop-TestApp $p }
    $hashNach = (Get-FileHash -LiteralPath $mkv -Algorithm SHA256).Hash
    $reste = @(Get-ChildItem -LiteralPath $filmOrdner -File | Where-Object { $_.Name -like '*mkv2mp4-part*' -or $_.Name -like '*.roh.mp4' })
    $quelleOk = ($hashVor -eq $hashNach)
    $keineReste = ($reste.Count -eq 0)
    if ($ok -and $quelleOk -and $keineReste) { Write-Host 'PASS sonderzeichen_konvertierung (MP4 gueltig, Quelle bytegleich, keine Reste)' }
    else { $fehler++; Write-Host "FAIL sonderzeichen_konvertierung (MP4 gueltig=$ok, Quelle unveraendert=$quelleOk, keine Reste=$keineReste)" }

    # ---- End-to-End: unbekannte/fehlende Parameter -> kein Absturz ----
    $dir = Finde-AppDir 'e2e_fehlbedienung'
    $p = Start-Process -FilePath (Join-Path $dir 'app.exe') -ArgumentList '-unbekannt -sprache xx -quelle' -WindowStyle Minimized -PassThru
    $lebt = $false
    try {
        Start-Sleep -Milliseconds 2500
        $p.Refresh()
        $lebt = -not $p.HasExited -and $p.MainWindowHandle -ne [IntPtr]::Zero
    } catch { } finally { Stop-TestApp $p }
    if ($lebt) { Write-Host 'PASS fehlbedienung_kein_absturz (unbekannter Parameter, ungueltige Sprache, fehlender Wert)' }
    else { $fehler++; Write-Host 'FAIL fehlbedienung_kein_absturz' }
}
finally {
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fehler -gt 0) { throw "$fehler Hardening-Test(s) fehlgeschlagen." }
Write-Host 'Alle Hardening-Tests erfolgreich.'
