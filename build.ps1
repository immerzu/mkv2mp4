#Requires -Version 7
<#
    build.ps1 - kompiliert die portable EXE dist\mkv2mp4_v<version>.exe (WPF)
    Version kommt aus version.txt (Format x.xx) oder -Version.
#>
[CmdletBinding()]
param([string]$Version)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe nicht gefunden: $csc" }

if (-not $Version) {
    $vf = Join-Path $root 'version.txt'
    if (-not (Test-Path $vf)) { throw 'version.txt fehlt (Inhalt z.B. 1.00).' }
    $Version = (Get-Content -LiteralPath $vf -Raw).Trim()
}
if ($Version -notmatch '^\d+\.\d{2}$') { throw "Version muss die Form x.xx haben, nicht '$Version'." }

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

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$ausgabe = Join-Path $root '1Ausgabe'
New-Item -ItemType Directory -Path $ausgabe -Force | Out-Null
$out = Join-Path $dist ("mkv2mp4_v" + $Version + ".exe")

$ico = Join-Path $root 'src\app.ico'
if (-not (Test-Path $ico)) { throw "Icon fehlt: $ico (erzeugen mit tools\make-icon.ps1)" }

& $csc /nologo /target:winexe /optimize+ /codepage:65001 `
    "/out:$out" `
    "/win32icon:$ico" `
    "/win32manifest:$(Join-Path $root 'src\app.manifest')" `
    "/resource:$(Join-Path $root 'src\logo.png'),Mkv2Mp4.logo.png" `
    /reference:System.dll /reference:System.Core.dll /reference:System.Xaml.dll `
    "/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" "/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" "/reference:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" `
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
    (Join-Path $root 'src\WpfMain.cs') (Join-Path $root 'src\VersionInfo.cs')

if ($LASTEXITCODE -ne 0 -or -not (Test-Path $out)) { throw 'Kompilierung fehlgeschlagen.' }

# Jede Version landet zusätzlich im Ausgabeordner (Release-Ablage)
$fi = Get-Item $out
$kopie = Join-Path $ausgabe $fi.Name
Copy-Item -LiteralPath $out -Destination $kopie -Force

"Fertig: " + $fi.FullName
"Ausgabe: " + $kopie
"Groesse: " + [Math]::Round($fi.Length / 1KB, 1) + " KB"
"Dateiversion: " + $fi.VersionInfo.FileVersion
