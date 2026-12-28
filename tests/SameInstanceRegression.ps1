#Requires -Version 7
<#
    SameInstanceRegression.ps1 - deterministische Tests in DERSELBEN Programminstanz.
    Kompiliert tests\SameInstanceHarness.cs und startet die produktiven MainWindow-Pfade
    (DateienHinzufuegen/Starten) ohne Desktop-Automation. Temporäre Dateien nur in %TEMP%.
#>
param([string]$Exe = (Join-Path $PSScriptRoot '..\dist\mkv2mp4_v3.91.exe'))
$ErrorActionPreference = 'Stop'
$Exe = [IO.Path]::GetFullPath($Exe)
if (-not (Test-Path -LiteralPath $Exe)) { throw "EXE fehlt: $Exe" }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\WPF'
$ffmpeg = (Get-Command ffmpeg -ErrorAction Stop).Source
$harnessCs = Join-Path $PSScriptRoot 'SameInstanceHarness.cs'
$root = Join-Path $env:TEMP ('mkv2mp4_sameinstance_' + [Guid]::NewGuid().ToString('N'))
$fakeDir = Join-Path $root 'fake'
$realDir = Join-Path $root 'real'
New-Item -ItemType Directory -Path $fakeDir, $realDir -Force | Out-Null
$fehler = 0

function Compile-Harness([string]$outDir) {
    $out = Join-Path $outDir 'harness.exe'
    & $csc /nologo /target:exe /optimize+ "/out:$out" "/reference:$wpf\WindowsBase.dll" /reference:System.dll /reference:System.Core.dll $harnessCs
    if ($LASTEXITCODE -ne 0) { throw 'Harness konnte nicht kompiliert werden.' }
}
function Invoke-Szenario([string]$dir, [string]$name) {
    $appExe = Join-Path $dir 'app.exe'
    $h = Join-Path $dir 'harness.exe'
    $out = & $h $appExe $name $dir 2>&1
    if ($LASTEXITCODE -eq 0) { Write-Host "PASS $name ($([string]::Join(' ', $out)))" }
    else { $script:fehler++; Write-Host "FAIL $name ($([string]::Join(' ', $out)))" }
}

try {
    $fakeCs = @'
using System;
class FakeFfprobe {
  static int Main(string[] args) {
    string all = string.Join(" ", args);
    string dir = AppDomain.CurrentDomain.BaseDirectory;
    string mode = "cleanpts";
    try { mode = System.IO.File.ReadAllText(System.IO.Path.Combine(dir,"mode.txt")).Trim(); } catch { }
    if (all.Contains("start_slow.mkv") || all.Contains("manual_slow.mkv")) {
      while (!System.IO.File.Exists(System.IO.Path.Combine(dir,"release.txt"))) System.Threading.Thread.Sleep(25);
    }
    if (all.Contains("packet=stream_index,pts")) {
      for (int i=0;i<30;i++) Console.WriteLine("stream_index=0|pts=" + (i*42));
      for (int i=0;i<570;i++) Console.WriteLine("stream_index=1|pts=N/A");
      Console.WriteLine("index=0|codec_name=h264|codec_type=video|width=160|height=120|r_frame_rate=24/1|avg_frame_rate=24/1|time_base=1/1000|duration=2|bit_rate=1000|disposition:default=1|disposition:forced=0|disposition:attached_pic=0|tag:handler_name=VideoHandler");
      Console.WriteLine("index=1|codec_name=aac|codec_type=audio|duration=2|bit_rate=64000|tag:handler_name=SoundHandler");
      Console.WriteLine("duration=2.000000");
      return 0;
    }
    if (all.Contains("-select_streams") && all.Contains("packet=pts")) {
      if (mode == "failpts") { Console.Error.WriteLine("simulierter PTS-Nachanalyse-Fehler"); return 1; }
      int n = mode == "unchecked" ? 12 : 300;
      for (int i=0;i<n;i++) Console.WriteLine((i*42).ToString());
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
    Copy-Item -LiteralPath $Exe -Destination (Join-Path $fakeDir 'app.exe')
    Compile-Harness $fakeDir
    Invoke-Szenario $fakeDir 'unchecked_cleanup'
    Invoke-Szenario $fakeDir 'unreachable_keep'
    Invoke-Szenario $fakeDir 'failed_then_success_settings'

    Copy-Item -LiteralPath $Exe -Destination (Join-Path $realDir 'app.exe')
    Compile-Harness $realDir
    & $ffmpeg -y -v error -f lavfi -i 'testsrc=size=160x120:rate=24' -f lavfi -i 'sine=frequency=440' -t 1 -c:v mpeg4 -c:a aac -shortest (Join-Path $realDir 'start.mkv')
    Copy-Item -LiteralPath (Join-Path $realDir 'start.mkv') -Destination (Join-Path $realDir 'manual.mkv')
    Invoke-Szenario $realDir 'autostart_manual'
    Invoke-Szenario $realDir 'autostart_failed_manual'

    # Synchronisierte Reihenfolge: manueller Import endet VOR dem Autostart; mit vorhandenem Ziel.
    Copy-Item -LiteralPath (Join-Path $realDir 'start.mkv') -Destination (Join-Path $fakeDir 'start_slow.mkv')
    Copy-Item -LiteralPath (Join-Path $realDir 'start.mkv') -Destination (Join-Path $fakeDir 'fast.mkv')
    Copy-Item -LiteralPath (Join-Path $realDir 'start.mkv') -Destination (Join-Path $fakeDir 'mitziel.mkv')
    Set-Content -LiteralPath (Join-Path $fakeDir 'mitziel.mp4') -Value 'ALT-ZIEL' -Encoding ASCII
    Invoke-Szenario $fakeDir 'autostart_manual_before'

    # Laufzugehoerigkeit waehrend eines laufenden Auftrags: fake ffmpeg haelt den Lauf aktiv.
    $runDir = Join-Path $root 'run'
    New-Item -ItemType Directory -Path $runDir -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $fakeDir 'ffprobe.exe') -Destination (Join-Path $runDir 'ffprobe.exe')
    Copy-Item -LiteralPath $Exe -Destination (Join-Path $runDir 'app.exe')
    $ffCs = @'
using System;
using System.Threading;
class FakeFfmpeg { static int Main(string[] args) { Thread.Sleep(2500); return 1; } }
'@
    $ffSrc = Join-Path $runDir 'ffmpeg.cs'
    Set-Content -LiteralPath $ffSrc -Value $ffCs -Encoding ASCII
    & $csc /nologo /target:exe "/out:$runDir\ffmpeg.exe" $ffSrc
    if ($LASTEXITCODE -ne 0) { throw 'Fake-ffmpeg konnte nicht kompiliert werden.' }
    foreach ($n in 'start.mkv','manual_slow.mkv','lang.mkv','fast.mkv') {
        Copy-Item -LiteralPath (Join-Path $realDir 'start.mkv') -Destination (Join-Path $runDir $n)
    }
    Compile-Harness $runDir
    Invoke-Szenario $runDir 'autostart_manual_during'
    Invoke-Szenario $runDir 'manual_during_run_enqueued'

    # Quellgueltigkeit: Kontrolle unveraendert, eine Quelle geaendert, eine nicht erreichbar.
    foreach ($n in 'control_ok.mkv','changed.mkv','gone.mkv') {
        Copy-Item -LiteralPath (Join-Path $realDir 'start.mkv') -Destination (Join-Path $realDir $n)
    }
    Invoke-Szenario $realDir 'source_validity'
}
finally {
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fehler -gt 0) { throw "$fehler Same-Instance-Test(s) fehlgeschlagen." }
Write-Host 'Alle Same-Instance-Regressionstests erfolgreich.'
