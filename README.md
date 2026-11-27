# mkv2mp4

Packt MKV-Dateien verlustfrei in MP4 um (Remux, **keine** Neukodierung) — gedacht gegen
Ruckler beim Spulen in Kodi.

## Funktionen

- Quell- und Zielordner, inklusive Netzwerk- und UNC-Pfaden.
- Automatisches Einlesen nach der Ordnerauswahl, „Neu einlesen“ auf Knopfdruck.
- Unterordner einbeziehen (Struktur bleibt im Ziel erhalten).
- 1 bis 3 parallele Konvertierungen; weitere Dateien rücken automatisch nach.
- Fortschritt je Datei (echter Stand aus ffmpeg) und als Gesamtbalken.
- Status je Datei: wartet, aktiv, fertig, vorhanden, Fehler.
- Untertitelspuren werden nicht übernommen (MP4 kann kein PGS); die Datei wird trotzdem umgepackt
  und als „Fertig (ohne UT)" gekennzeichnet, mit Anzahl in der Statuszeile.
- Pause stoppt den Nachschub; laufende Dateien werden zu Ende geführt.
- Abbruch beendet laufende Prozesse und entfernt angefangene Zieldateien. „Start" setzt danach
  alle offenen Dateien fort — ohne erneutes Einlesen.
- Nach jeder Datei Prüfung: gleiche Videopaketzahl, Dauer ±0,5 s.

## Verhalten

- Die Quelldateien werden **nicht** verändert oder gelöscht.
- Vorhandene MP4-Dateien werden **nicht** überschrieben, sondern als „Vorhanden“ angezeigt.
- Codecs, die MP4 nicht aufnehmen kann (z. B. DTS, PGS-Untertitel), führen zum Fehler statt zu
  einer Neukodierung.

## Oberfläche

WPF, DPI-unabhängig (scharf bei 100 %, 125 %, 150 %, 175 %), Fenster frei skalierbar.

## Voraussetzungen

- Windows 10/11 (enthält .NET Framework 4.8).
- `ffmpeg` und `ffprobe` im PATH oder neben der EXE.

## Build

```powershell
pwsh -NoProfile -File .\build.ps1 -Version 3.01
```

Ergebnis: `dist\mkv2mp4_v3.01.exe` (eine Datei, keine Installation).

Die Version steht in `version.txt` (Format `x.xx`).

## Aufbau

| Datei | Zweck |
|---|---|
| `src/WpfMain.cs` | Programm (WPF-Oberfläche, Job-Steuerung, ffmpeg-Aufrufe) |
| `src/app.manifest` | DPI-Awareness (PerMonitorV2) |
| `src/VersionInfo.cs` | wird beim Build erzeugt |
| `build.ps1` | kompiliert mit dem .NET-Framework-csc |
| `legacy/` | frühere PowerShell-Fassung (nicht mehr verwendet) |
