# mkv2mp4 — Arbeitscheckliste FIX-042

Ausgangscommit `ae430075c51af1c68ff74b6b4d24ee699f652bcb` · Version 3.56 · 2026-12-04

## Befund

| Punkt | Status | Beleg |
|---|---|---|
| Fehlermeldung reproduziert | erledigt | Lauf v3.55: `sample rate not set`, Exitcode -22, Zieldatei gelöscht. |
| Quelle analysiert | erledigt | `ffprobe`: `format_name=mpegts`; h264 1784x1080; AAC ohne Abtastrate/Kanäle bei Voreinstellungs-Analyse. |
| Fehlende Parameter belegt | erledigt | Mit `-analyzeduration 30M -probesize 20M`: `sample_rate=48000`, `channels=2`. |
| Schadhafte Pakete belegt | erledigt | `Error parsing ADTS frame header!`, `max resync size reached`, Exitcode -1094995529. |
| Toleranz belegt | erledigt | Mit `-fflags +discardcorrupt` läuft der Remux bis zum Ende. |
| Zeitstempelsprünge belegt | erledigt | 92 Sprünge, Summe ~485 s; Quelle 6096 s, MP4 6446,7 s; Audio und Video springen gemeinsam. |

## Änderung

| Punkt | Status | Beleg |
|---|---|---|
| Nur `StarteFfmpeg` geändert | erledigt | Eingabeoptionen `-analyzeduration 30M -probesize 20M -fflags +discardcorrupt` vor `-i`. |
| Kein Neukodieren | erledigt | Weiterhin `-c copy`; keine Filter/Encoder. |
| Keine weiteren Änderungen | erledigt | Diff enthält nur diese Argumente und den Kommentar. |

## Nachweis

| Punkt | Status | Ergebnis |
|---|---|---|
| Echter Lauf auf der gemeldeten Datei | erledigt | Umwandlung 26,7 s; `Fertig: 1`, `Fehler: 0`. |
| Zieldatei prüfbar | erledigt | 2.904.768.504 B; h264 1784x1080 + AAC 48 kHz stereo; Zeitstempel übernommen. |
| Dekodierproben | erledigt | 5 s / 470 s / 478 s / 6000 s / 6430 s: Exit 0, nur Konzealungswarnungen an Schadstellen. |
| Quelle unangetastet | erledigt | Größe und Zeitstempel unverändert; 0 Temp-Reste. |
| Prüfung meldet Abweichung | erledigt | `Dauer weicht ab: 6096 ↔ 6446,666333` als Prüfwarnung, MP4 bleibt erhalten. |
| Regression | erledigt | `fix036a`: Multi-Spur/Forced, beschädigte Quelle, Forced-SRT, 12er-Stapel 12×1. |

## Abschluss

- [x] Ursache belegt und kleinster Eingriff umgesetzt.
- [x] Nachweis auf der gemeldeten Datei und Regression.
- [x] Duplikations-Audit: 0 Klone.
- [x] Version 3.56 gebaut (`737.792 B`, 3.56.0.0); ältere EXEs 3.46–3.55 unverändert.
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Commit und Push auf `main`; kein Tag/Release (keine Freigabe).
