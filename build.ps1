#Requires -Version 7
<#
    build.ps1 - kompiliert die portable EXE dist\mkv2mp4_v<version>.exe (WPF)
    Version kommt aus version.txt (Format x.xx) oder -Version.

    Schutzregeln:
    - Existiert die vorgesehene EXE bereits in dist oder 1Ausgabe, wird vor jeder
      Aenderung abgebrochen. Vorhandene nummerierte EXEs werden nie ueberschrieben.
    - -Test baut nur nach dist\test\..._test.exe, nie in die Release-Ablage 1Ausgabe.
    - Kompiliert wird zunaechst in eine temporaere Datei; erst nach Erfolg wird sie
      atomar an ihren Platz verschoben. Fehlgeschlagene Builds hinterlassen keine
      halbe EXE und beruehren vorhandene EXEs nicht.

    Portable Auslieferung (nur Release, nicht -Test):
    - Erzeugt zusaetzlich 1Ausgabe\mkv2mp4_v<version>_portable.zip. Inhalt: Ordner
      mkv2mp4_v<version>\ mit mkv2mp4_v<version>.exe, ffmpeg.exe, ffprobe.exe,
      mp4fpsmod.exe, LIESMICH.txt und LIZENZEN\ (Lizenztexte, Quellcodehinweise).
    - Pflichtkomponenten werden VOR jeder Aenderung geprueft: erwartete SHA-256 der drei
      Hilfsprogramme und vollstaendige Lizenz-/Hinweisdateien. Fehlt etwas oder weicht eine
      Pruefsumme ab, bricht der Build ab, bevor EXE oder ZIP entstehen.
    - Die ZIP wird aus einem Staging-Ordner gebaut und vor dem Veroeffentlichen gegen das
      Staging validiert (jede Datei vorhanden, gleiche Groesse). EXE, EXE-Kopie und ZIP
      werden erst danach atomar an ihren Platz verschoben; bei einem Fehler werden die in
      diesem Lauf neu angelegten Ziele wieder entfernt. Vorhandene ZIPs werden nie
      ueberschrieben.
#>
[CmdletBinding()]
param(
    [string]$Version,
    [switch]$Test,
    # Optionaler Ordner mit ffmpeg.exe/ffprobe.exe/mp4fpsmod.exe in den erwarteten Versionen.
    [string]$ToolsDir
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe nicht gefunden: $csc" }

# Version bestimmen und mit version.txt abgleichen.
$vf = Join-Path $root 'version.txt'
if (-not (Test-Path $vf)) { throw 'version.txt fehlt (Inhalt z.B. 1.00).' }
$versionDatei = (Get-Content -LiteralPath $vf -Raw).Trim()
if (-not $Version) {
    $Version = $versionDatei
}
if ($Version -notmatch '^\d+\.\d{2}$') { throw "Version muss die Form x.xx haben, nicht '$Version'." }
if ($Version -ne $versionDatei) {
    throw "Version '$Version' stimmt nicht mit version.txt ('$versionDatei') ueberein. Bitte version.txt anpassen."
}

# Erwartete, fest gepruefte Hilfsprogramme der portablen Auslieferung.
# FFmpeg 9.1-full_build-www.gyan.dev (GPLv3) und mp4fpsmod 0.29 x64.
$erwartet = [ordered]@{
    'ffmpeg.exe'    = '3AB4A9C404504EBFF6662D6A48661DB952F88EE7FB7D5949A711CAD7A763B2CF'
    'ffprobe.exe'   = 'FF181A5B52664AAE7A9F673C3A718440706B33511E8A3E38064FF4F21F1A7BED'
    'mp4fpsmod.exe' = '1B7707FE196429D228A177B6EC2BB6385D6E36FF5D4896D7C696E50A53D02B53'
}
$lizenzPflicht = @(
    'Lizenzen\QUELLCODE.txt',
    'Lizenzen\FFmpeg\QUELLCODE.txt',
    'Lizenzen\FFmpeg\LICENSE.md',
    'Lizenzen\FFmpeg\COPYING.GPLv3.txt',
    'Lizenzen\FFmpeg\COPYING.LGPLv3.txt',
    'Lizenzen\FFmpeg\COPYING.GPLv2.txt',
    'Lizenzen\FFmpeg\COPYING.LGPLv2.1.txt',
    'Lizenzen\FFmpeg\LICENSE-Gyan.txt',
    'Lizenzen\FFmpeg\README-9.1-full_build-gyan.txt',
    'tools\mp4fpsmod_COPYING.txt',
    'tools\mp4fpsmod_README.txt',
    'portable\LIESMICH.txt'
)

function Finde-PortablesTool {
    param([Parameter(Mandatory = $true)][string]$Dateiname)
    $gefunden = @()
    if ($ToolsDir) { $gefunden += (Join-Path $ToolsDir $Dateiname) }
    if ($Dateiname -eq 'mp4fpsmod.exe') { $gefunden += (Join-Path $root 'tools\mp4fpsmod.exe') }
    $gefunden += (Join-Path $root "tools\bin\$Dateiname")
    foreach ($befehl in @(Get-Command $Dateiname -ErrorAction SilentlyContinue)) {
        if ($befehl.Source) { $gefunden += $befehl.Source }
    }
    $gefunden = @($gefunden | Select-Object -Unique)
    foreach ($k in $gefunden) {
        if (-not (Test-Path -LiteralPath $k -PathType Leaf)) { continue }
        $hash = (Get-FileHash -LiteralPath $k -Algorithm SHA256).Hash
        if ($hash -ne $erwartet[$Dateiname]) { continue }
        return (Resolve-Path -LiteralPath $k).Path
    }
    throw "Portable Komponente '$Dateiname' fehlt oder hat eine unerwartete SHA-256. Erwartet: $($erwartet[$Dateiname]). Geprueften Build nach tools\bin\$Dateiname legen oder -ToolsDir angeben."
}

$dist = if ($Test) { Join-Path $root 'dist\test' } else { Join-Path $root 'dist' }
$ausgabe = Join-Path $root '1Ausgabe'
$name = if ($Test) { "mkv2mp4_v$Version`_test.exe" } else { "mkv2mp4_v$Version.exe" }
$out = Join-Path $dist $name
$releaseOut = if ($Test) { $null } else { Join-Path $ausgabe $name }
$portableOrdnerName = "mkv2mp4_v$Version"
$zipOut = if ($Test) { $null } else { Join-Path $ausgabe "mkv2mp4_v${Version}_portable.zip" }

# Kollisionspruefung VOR jeder Build-Aenderung (Quellcode, VersionInfo, Verzeichnisse).
$ziele = @($out)
if ($releaseOut) { $ziele += $releaseOut; $ziele += $zipOut }
foreach ($ziel in $ziele) {
    if (Test-Path -LiteralPath $ziel) {
        throw "Version $Version ist bereits vorhanden: $ziel. Vorhandene EXEs/ZIPs werden nicht ueberschrieben; bitte version.txt anheben."
    }
}

# Pflichtkomponenten VOR jeder Aenderung pruefen: keine unvollstaendige portable Auslieferung.
$mp4fpsmod = Finde-PortablesTool 'mp4fpsmod.exe'
$toolPfade = [ordered]@{}
if (-not $Test) {
    foreach ($n in $erwartet.Keys) { $toolPfade[$n] = Finde-PortablesTool $n }
    foreach ($rel in $lizenzPflicht) {
        $p = Join-Path $root $rel
        if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { throw "Pflichtdatei fuer die portable Auslieferung fehlt: $rel" }
        if ((Get-Item -LiteralPath $p).Length -le 0) { throw "Pflichtdatei fuer die portable Auslieferung ist leer: $rel" }
    }
}

$utf8bom = [Text.UTF8Encoding]::new($true)
foreach ($f in @('WpfMain.cs', 'VersionInfo.cs')) {
    $p = Join-Path $root ('src\' + $f)
    if (Test-Path $p) { [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p), $utf8bom) }
}

$ver4 = $Version + '.0.0'
$vi = @"
using System.Reflection;
[assembly: AssemblyVersion("$ver4")]
[assembly: AssemblyFileVersion("$ver4")]
[assembly: AssemblyProduct("mkv2mp4")]
[assembly: AssemblyTitle("mkv2mp4")]
[assembly: AssemblyDescription("MKV nach MP4 verlustfrei umpacken")]
"@
[IO.File]::WriteAllText((Join-Path $root 'src\VersionInfo.cs'), $vi, $utf8bom)

New-Item -ItemType Directory -Path $dist -Force | Out-Null
if (-not $Test) { New-Item -ItemType Directory -Path $ausgabe -Force | Out-Null }

$ico = Join-Path $root 'src\app.ico'
if (-not (Test-Path $ico)) { throw "Icon fehlt: $ico (erzeugen mit tools\make-icon.ps1)" }

# Erst in eine temporaere Datei kompilieren; vorhandene Ziele bleiben unberuehrt.
$tmp = Join-Path $dist ('.build-' + [Guid]::NewGuid().ToString('N') + '.exe')
$stageRoot = $null
$zipTmp = $null
$tmpRelease = $null
try {
    & $csc /nologo /target:winexe /optimize+ /codepage:65001 `
        "/out:$tmp" `
        "/win32icon:$ico" `
        "/win32manifest:$(Join-Path $root 'src\app.manifest')" `
        "/resource:$(Join-Path $root 'src\logo.png'),Mkv2Mp4.logo.png" `
        /reference:System.dll /reference:System.Core.dll /reference:System.Xaml.dll `
        "/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" "/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" "/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" `
        /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
        (Join-Path $root 'src\WpfMain.cs') (Join-Path $root 'src\VersionInfo.cs')

    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $tmp)) {
        throw 'Kompilierung fehlgeschlagen.'
    }

    $tmpFi = Get-Item -LiteralPath $tmp
    if ($tmpFi.Name -notlike '.build-*.exe') {
        throw "Unerwarteter Builddateiname: $($tmpFi.Name)"
    }
    $fileVersion = $tmpFi.VersionInfo.FileVersion
    if (-not $fileVersion.StartsWith($Version + '.')) {
        throw "Assembly-Version '$fileVersion' passt nicht zu version.txt '$Version'."
    }

    if (-not $Test) {
        # Portables Staging (auf demselben Laufwerk wie dist, wird nach Erfolg entfernt).
        $stageRoot = Join-Path $dist ('.portable-' + [Guid]::NewGuid().ToString('N'))
        $stageApp = Join-Path $stageRoot $portableOrdnerName
        New-Item -ItemType Directory -Path $stageApp -Force | Out-Null
        Copy-Item -LiteralPath $tmp -Destination (Join-Path $stageApp $name)
        foreach ($t in $toolPfade.GetEnumerator()) {
            Copy-Item -LiteralPath $t.Value -Destination (Join-Path $stageApp $t.Key)
        }
        $lizStage = Join-Path $stageApp 'LIZENZEN'
        New-Item -ItemType Directory -Path $lizStage -Force | Out-Null
        Copy-Item -Path (Join-Path (Join-Path $root 'Lizenzen') '*') -Destination $lizStage -Recurse -Force
        New-Item -ItemType Directory -Path (Join-Path $lizStage 'mp4fpsmod') -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $root 'tools\mp4fpsmod_COPYING.txt') -Destination (Join-Path $lizStage 'mp4fpsmod\COPYING.txt')
        Copy-Item -LiteralPath (Join-Path $root 'tools\mp4fpsmod_README.txt') -Destination (Join-Path $lizStage 'mp4fpsmod\README.txt')
        Copy-Item -LiteralPath (Join-Path $root 'portable\LIESMICH.txt') -Destination (Join-Path $stageApp 'LIESMICH.txt')

        # Staging validieren: nichts fehlt, nichts ist leer, Pruefsummen und Version stimmen.
        $stageExe = Join-Path $stageApp $name
        if ((Get-Item -LiteralPath $stageExe).VersionInfo.FileVersion -ne $ver4) {
            throw "Portable EXE im Staging hat nicht Version $ver4."
        }
        foreach ($t in $toolPfade.GetEnumerator()) {
            $p = Join-Path $stageApp $t.Key
            if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { throw "Portable Komponente fehlt im Staging: $($t.Key)" }
            $h = (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash
            if ($h -ne $erwartet[$t.Key]) { throw "Portable Komponente im Staging weicht ab: $($t.Key)" }
        }
        foreach ($rel in @('LIESMICH.txt', 'LIZENZEN\QUELLCODE.txt', 'LIZENZEN\FFmpeg\QUELLCODE.txt', 'LIZENZEN\FFmpeg\COPYING.GPLv3.txt', 'LIZENZEN\FFmpeg\COPYING.LGPLv3.txt', 'LIZENZEN\mp4fpsmod\COPYING.txt', 'LIZENZEN\mp4fpsmod\README.txt')) {
            $p = Join-Path $stageApp $rel
            if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { throw "Pflichtdatei fehlt im portablen Staging: $rel" }
        }
        $stageDateien = @(Get-ChildItem -LiteralPath $stageRoot -Recurse -File)
        foreach ($f in $stageDateien) {
            if ($f.Length -le 0) { throw "Leere Datei im portablen Staging: $($f.FullName)" }
        }

        # ZIP aus dem Staging bauen und vor dem Veroeffentlichen Eintrag fuer Eintrag pruefen.
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zipTmp = Join-Path $ausgabe ('.portable-' + [Guid]::NewGuid().ToString('N') + '.zip.tmp')
        [IO.Compression.ZipFile]::CreateFromDirectory($stageRoot, $zipTmp, [IO.Compression.CompressionLevel]::Optimal, $false)
        $zip = [IO.Compression.ZipFile]::OpenRead($zipTmp)
        try {
            $eintraege = @{}
            foreach ($e in $zip.Entries) {
                if ($e.Length -gt 0) { $eintraege[($e.FullName -replace '\\', '/')] = $e.Length }
            }
            foreach ($f in $stageDateien) {
                $rel = ($f.FullName.Substring($stageRoot.Length + 1)) -replace '\\', '/'
                if (-not $eintraege.ContainsKey($rel)) { throw "ZIP unvollstaendig: Eintrag fehlt: $rel" }
                if ($eintraege[$rel] -ne $f.Length) { throw "ZIP-Eintrag $rel hat eine andere Groesse als im Staging." }
            }
            if ($eintraege.Count -ne $stageDateien.Count) {
                throw "ZIP enthaelt $($eintraege.Count) Dateien, das Staging $($stageDateien.Count)."
            }
        }
        finally { $zip.Dispose() }
    }

    # Erst jetzt veroefentlichen: zuerst EXE, dann Release-Kopie und ZIP im selben Lauf.
    $angelegt = New-Object System.Collections.Generic.List[string]
    try {
        [IO.File]::Move($tmp, $out)
        $angelegt.Add($out)

        if ($releaseOut) {
            $tmpRelease = Join-Path $ausgabe ('.mkv2mp4-' + [Guid]::NewGuid().ToString('N') + '.exe.tmp')
            [IO.File]::Copy($out, $tmpRelease, $false)
            [IO.File]::Move($tmpRelease, $releaseOut)
            $tmpRelease = $null
            $angelegt.Add($releaseOut)

            [IO.File]::Move($zipTmp, $zipOut)
            $zipTmp = $null
            $angelegt.Add($zipOut)

            Copy-Item -LiteralPath $mp4fpsmod -Destination (Join-Path $dist 'mp4fpsmod.exe') -Force
            Copy-Item -LiteralPath $mp4fpsmod -Destination (Join-Path $ausgabe 'mp4fpsmod.exe') -Force
        }
        else {
            Copy-Item -LiteralPath $mp4fpsmod -Destination (Join-Path $dist 'mp4fpsmod.exe') -Force
        }
    }
    catch {
        foreach ($a in $angelegt) {
            try { if (Test-Path -LiteralPath $a) { Remove-Item -LiteralPath $a -Force } } catch { }
        }
        throw
    }
}
catch {
    try { if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force } } catch { }
    throw
}
finally {
    if ($stageRoot -and (Test-Path -LiteralPath $stageRoot)) { Remove-Item -LiteralPath $stageRoot -Recurse -Force -ErrorAction SilentlyContinue }
    if ($zipTmp -and (Test-Path -LiteralPath $zipTmp)) { Remove-Item -LiteralPath $zipTmp -Force -ErrorAction SilentlyContinue }
    if ($tmpRelease -and (Test-Path -LiteralPath $tmpRelease)) { Remove-Item -LiteralPath $tmpRelease -Force -ErrorAction SilentlyContinue }
}

$fertig = if ($releaseOut) { $releaseOut } else { $out }
$fi = Get-Item -LiteralPath $fertig
if ($fi.Name -ne $name) { throw "Dateiname '$($fi.Name)' passt nicht zu '$name'." }
$hash = (Get-FileHash -LiteralPath $fi.FullName -Algorithm SHA256).Hash

"Fertig: " + $fi.FullName
if ($releaseOut) { "Ausgabe: " + $releaseOut }
"Groesse: " + [Math]::Round($fi.Length / 1KB, 1) + " KB"
"Dateiversion: " + $fi.VersionInfo.FileVersion
"SHA-256: " + $hash
if ($releaseOut) {
    $zi = Get-Item -LiteralPath $zipOut
    "Portable ZIP: " + $zi.FullName
    "ZIP-Groesse: " + [Math]::Round($zi.Length / 1MB, 2) + " MB (" + $zi.Length + " Bytes)"
    "ZIP-SHA-256: " + (Get-FileHash -LiteralPath $zi.FullName -Algorithm SHA256).Hash
    "Enthaltene Dateien:"
    $zip = [IO.Compression.ZipFile]::OpenRead($zipOut)
    try {
        foreach ($e in @($zip.Entries | Where-Object { $_.Length -gt 0 } | Sort-Object FullName)) {
            "  " + ($e.FullName -replace '\\', '/') + " (" + $e.Length + " Bytes)"
        }
    }
    finally { $zip.Dispose() }
}
