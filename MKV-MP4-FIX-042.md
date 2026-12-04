# mkv2mp4 — Bericht FIX-042 (beschädigte TS-Quelle mit AAC-Kopf und Zeitstempelsprüngen)

Datum: 2026-12-04 · Version 3.56 · Ausgangscommit `ae430075c51af1c68ff74b6b4d24ee699f652bcb` (v3.55)

## Symptom

Gemeldete Datei `Augen der Angst.mkv` (2,9 GB) lässt sich im Player abspielen, brach in Version 3.55
aber mit folgendem Fehler ab:

```
FEHLER  Fehler bei 'Augen der Angst.mkv': Audiospur ohne gueltige Parameter
        (Abtastrate/Kanaele fehlen) - MP4 nicht erstellbar.
        Exitcode: -22 (0xFFFFFFEA)
        ffmpeg: [mp4] sample rate not set
        ffmpeg: [out#0/mp4] Could not write header (incorrect codec parameters ?)
```

Die Datei trägt zwar die Endung `.mkv`, ist aber eine MPEG-TS-Quelle
(`ffprobe`: `format_name=mpegts`) mit h264 (1784x1080, 24 fps) und AAC (Deutsch).

## Ursache (belegt)

1. **AAC-Parameter fehlen bei der Voreinstellungs-Analyse.** Die ersten Audiopakete sind nur
   31 bzw. 13 Byte klein (ADTS-Rahmen mit Encoder-Kennung `Lavc…`); mit den ffmpeg-Voreinstellungen
   (Analyse 5 s, Probe 5 MB) meldet `ffprobe` `sample_rate=0` und `channels=0`, der MP4-Kopf
   scheitert mit `sample rate not set`.
   Mit `-analyzeduration 30M -probesize 20M` liefert `ffprobe` `sample_rate=48000`, `channels=2`,
   `channel_layout=stereo`; derselbe Remux gelingt.
2. **Beschädigte TS-/AAC-Pakete brechen den Muxer ab.** Ohne Toleranz endet der Lauf mitten in der
   Datei mit `Error parsing ADTS frame header!`, `max resync size reached, could not find sync byte`
   und Exitcode `-1094995529` (`AVERROR_INVALIDDATA`).
   Mit `-fflags +discardcorrupt` läuft derselbe Remux bis zum Ende durch.
3. **Zeitstempelsprünge in der Quelle.** Audio und Video springen an denselben Stellen (92 Sprünge,
   Summe rund 485 s). Die Formatdauer der Quelle ist 6096 s, die tatsächliche MP4-Timeline
   6446,7 s. Beide Spuren springen gemeinsam, die Synchronität bleibt erhalten.

## Änderung

In `StarteFfmpeg` (Eingabeoptionen vor `-i`):

```
-analyzeduration 30M -probesize 20M -fflags +discardcorrupt
```

- Kein Neukodieren; nur längere Analyse und Toleranz beim Demuxen.
- Keine weiteren Codeänderungen.

## Nachweis

| Prüfung | Ergebnis |
|---|---|
| Vorher (v3.55) | Fehler `sample rate not set`, Zieldatei gelöscht |
| Nachher (v3.56, echter Lauf) | Umwandlung 26,7 s; `Fertig: 1`, `Fehler: 0` |
| Prüfung | Warnung `Dauer weicht ab: 6096 ↔ 6446,666333 - MP4 bleibt erhalten (Remux war erfolgreich)` |
| Zieldatei | 2.904.768.504 B neben der Quelle, Zeitstempel der Quelle übernommen |
| Spuren der Zieldatei | h264 1784x1080; AAC 48000 Hz, 2 Kanäle |
| Dekodierproben 5 s / 470 s / 478 s / 6000 s / 6430 s | Exit 0 (nur Decoder-Konzealungswarnungen an Schadstellen) |
| Quelle | unverändert (Größe und Zeitstempel identisch), 0 Temp-Reste |
| Regression `fix036a` | Multi-Spur/Forced ohne Codec-Warnung; beschädigte Quelle mit Prüfwarnung; Forced-SRT `forced=1`; 12er-Stapel 12×1, 0 Fehler |

## Grenzen

- Die Quelle wird nicht repariert: beschädigte Pakete entfallen, die Zeitstempelsprünge bleiben.
  Die dadurch abweichende Dauer wird als Prüfwarnung ausgewiesen. Ab v3.57 (FIX-043) gilt eine
  längere Zieldauer nicht mehr als Abweichung.
- Ein Neukodieren (und damit eine geglättete Zeitachse) ist per Projektregel ausgeschlossen.
- Geprüft mit dieser einen Datei; andere beschädigte Quellen können anders reagieren.

## Build

| | |
|---|---|
| Version | 3.56.0.0 |
| EXE | `1Ausgabe\mkv2mp4_v3.56.exe` · 737.792 B |
| SHA-256 | `5FA6F57967A7668D3F0D200A30752AD5F4A45BDDCC0E7DE28289B522FD60AD97` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: 0 Klone |
| Release | nicht angelegt (keine Freigabe) |
