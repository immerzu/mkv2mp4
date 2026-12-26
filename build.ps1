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
#>
[CmdletBinding()]
param(
    [string]$Version,
    [switch]$Test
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

$dist = if ($Test) { Join-Path $root 'dist\test' } else { Join-Path $root 'dist' }
$ausgabe = Join-Path $root '1Ausgabe'
$name = if ($Test) { "mkv2mp4_v$Version`_test.exe" } else { "mkv2mp4_v$Version.exe" }
$out = Join-Path $dist $name
$releaseOut = if ($Test) { $null } else { Join-Path $ausgabe $name }

# Kollisionspruefung VOR jeder Build-Aenderung (Quellcode, VersionInfo, Verzeichnisse).
$ziele = @($out)
if ($releaseOut) { $ziele += $releaseOut }
foreach ($ziel in $ziele) {
    if (Test-Path -LiteralPath $ziel) {
        throw "Version $Version ist bereits vorhanden: $ziel. Vorhandene EXEs werden nicht ueberschrieben; bitte version.txt anheben."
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

    # Endgueltigen Namen atomar belegen; existiert er inzwischen, schlaegt Move fehl.
    [IO.File]::Move($tmp, $out)

    if ($releaseOut) {
        $tmpRelease = $releaseOut + '.' + [Guid]::NewGuid().ToString('N') + '.tmp'
        try {
            [IO.File]::Copy($out, $tmpRelease, $false)
            [IO.File]::Move($tmpRelease, $releaseOut)
        }
        catch {
            try { if (Test-Path -LiteralPath $tmpRelease) { Remove-Item -LiteralPath $tmpRelease -Force } } catch { }
            try { if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Force } } catch { }
            throw "Ablage in 1Ausgabe fehlgeschlagen: $($_.Exception.Message)"
        }
    }
}
catch {
    try { if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Force } } catch { }
    throw
}

# mp4fpsmod (Zeitstempel-Korrektur, 23,9-Hz-Bug) neben die EXE legen.
$fpsmod = Join-Path $root 'tools\mp4fpsmod.exe'
if (-not (Test-Path -LiteralPath $fpsmod)) { throw 'tools\mp4fpsmod.exe fehlt (mp4fpsmod 0.29 x64).' }
Copy-Item -LiteralPath $fpsmod -Destination (Join-Path $dist 'mp4fpsmod.exe') -Force
if (-not $Test) { Copy-Item -LiteralPath $fpsmod -Destination (Join-Path $ausgabe 'mp4fpsmod.exe') -Force }

$fertig = if ($releaseOut) { $releaseOut } else { $out }
$fi = Get-Item -LiteralPath $fertig
if ($fi.Name -ne $name) { throw "Dateiname '$($fi.Name)' passt nicht zu '$name'." }
$hash = (Get-FileHash -LiteralPath $fi.FullName -Algorithm SHA256).Hash

"Fertig: " + $fi.FullName
if ($releaseOut) { "Ausgabe: " + $releaseOut }
"Groesse: " + [Math]::Round($fi.Length / 1KB, 1) + " KB"
"Dateiversion: " + $fi.VersionInfo.FileVersion
"SHA-256: " + $hash
