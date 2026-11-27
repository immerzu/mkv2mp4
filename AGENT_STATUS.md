# AGENT_STATUS — mkv2mp4

**Stand:** 2026-11-27. **Harness:** OpenCode.

## Ziel

MKV-Dateien verlustfrei in MP4 umpacken (Remux, `-c copy`), damit Kodi beim Spulen nicht ruckelt.
Kein Neukodieren: Bitrate, Auflösung und Bildrate bleiben unverändert.

## Stand

- WPF-Oberfläche (`src/WpfMain.cs`), DPI-unabhängig, Fenster 820×380 logisch.
- Quelle/Ziel getrennt, Unterordner, 1–3 parallele Prozesse, Pause, Abbruch.
- Fortschritt je Datei aus `ffmpeg -progress`, Gesamtfortschritt aus allen Dateien.
- Prüfung je Datei: Videopaketzahl gleich, Dauer ±0,5 s.
- Build: `build.ps1` → `dist\mkv2mp4_v<version>.exe`.

## Belege

- Echter Lauf (1920×1080, 24 fps, 47 min): 72.468 → 72.468 Videopakete,
  Audio nach ADTS-Normalisierung MD5-identisch, 973.276.000 → 951.088.912 B.
- Testlauf GUI mit zwei Testdateien: 2 umgewandelt, 0 Fehler, Pakete 480/360 gleich.
- Fenster bei 175 % Skalierung: 820×380 logisch = 1435×665 physisch, scharf.

## Repo

- https://github.com/immerzu/mkv2mp4 (Branch main), Release v3.02.
- Vor dem Push geprüft: keine IP-, Benutzer- oder lokalen Pfadangaben in den Dateien.

## Offen

- Lauf über die echten Serienordner (Nutzer).
- Untertitel werden nicht übernommen (MP4 kann kein PGS).
- Pause hält nur den Nachschub an; laufende Dateien laufen weiter.
