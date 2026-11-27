# mkv2mp4 — Projektregeln

**Sprache:** Deutsch (Code, Pfade, Kommandos bleiben im Original).

## Was das Programm tut

MKV-Dateien verlustfrei in MP4 umpacken (Remux, `-c copy`). **Kein Neukodieren** — Bitrate,
Auflösung und Bildrate müssen unverändert bleiben. Grund: Ruckler beim Spulen in Kodi.

## Aufbau

| Datei | Zweck |
|---|---|
| `src/WpfMain.cs` | gesamtes Programm: XAML-Zeichenkette, Job-Steuerung, ffmpeg-Aufrufe, Prüfung |
| `src/app.manifest` | DPI-Awareness (PerMonitorV2) |
| `src/VersionInfo.cs` | wird bei jedem Build erzeugt |
| `build.ps1` | kompiliert mit `csc.exe` aus dem .NET Framework |
| `version.txt` | Version im Format `x.xx` |
| `dist/` | EXE; nur die jeweils aktuelle Version wird versioniert |

## Build und Release

```powershell
# 1. Version anheben (version.txt, z. B. 3.03)
pwsh -NoProfile -File .\build.ps1
# Ergebnis: dist\mkv2mp4_v<version>.exe
```

**Nach jeder Version:** committen, pushen, Release anlegen:

```powershell
gh release create v<version> --title "v<version> — <Kurzbeschreibung>" --notes "<Changelog>" --target main
```

## Harte Regeln

- **Nie neu kodieren.** Wenn ein Codec nicht in MP4 passt (DTS, PGS-Untertitel), Fehler melden
  statt umzuwandeln.
- **Quelldateien nicht anfassen** (nicht ändern, nicht löschen).
- **Vorhandene MP4 nicht überschreiben** — als „Vorhanden" anzeigen und überspringen.
- **Keine sensiblen Daten ins Repo:** keine IP-Adressen, Benutzernamen, lokalen Pfade, Tokens.
  Vor jedem Push prüfen.
- **Keine Testläufe auf Produktivdaten.** Testdateien mit ffmpeg in einem Temp-Ordner erzeugen.
- Oberfläche bleibt reaktionsfähig: ffmpeg läuft in Tasks, UI-Updates über den Dispatcher.

## Umgebung

- Windows 10/11 (.NET Framework 4.8 ist vorhanden).
- `ffmpeg` und `ffprobe` im PATH oder neben der EXE.

## Dokumentation

- `README.md` — Benutzung und Build.
- `AGENT_STATUS.md` — laufender Stand, Belege, offene Punkte.
- `HANDOVER.md` — Übergabe für ein neues Chat-Fenster.
