# mkv2mp4 — Bericht FIX-040 (Hintergrundtasks vollständig absichern)

Datum: 2026-12-04 · Version 3.54 · Ausgangscommit `278a8a8c10a1d584458cb2f9d354ec4ea15ca025`

## A01 — Vollständige Task-Isolation

**Ursache:** Die Absicherung bestand aus mehreren isolierten Lauf-ID-Abfragen. FFprobe-Starts in
`Probe`/`Helfer.Run`, `DauerErmitteln`, `ZaehlePakete` und die Analyse vor der ersten Prüfung waren
nicht an einen gemeinsamen Lauf-Lebenszyklus gebunden. `Abbrechen` wartete synchron und setzte die
UI zurück, bevor die Tasks ihre Bereinigung abgeschlossen hatten; ein Neustart war dadurch möglich.

**Korrektur — einheitlicher `LaufKontext` (Z. 892):**
- Jeder Lauf besitzt einen Kontext mit Prozessliste, Abbruchflag und Task-Zähler. `Starten`
  (Z. 2360) und der Spurauswahl-Direktstart erzeugen ihn; `TaskAnmelden`/`TaskAbmelden` in
  `Arbeite` (Z. 2554/2726) verfolgen das Task-Ende.
- **Alle** Prozessstarts laufen über `kontext.Starten`: `Helfer.Run` (Z. 802), `Probe` (Z. 3612),
  `DauerErmitteln`/`SpurDauer`, `StarteFfmpeg` (Z. 3483), `ExtrahiereUntertitel` (Z. 2830) und
  `ZaehlePakete` (Z. 4107). Nach `Abbrechen` liefert `Starten` `null` — es wird kein Prozess mehr
  gestartet.
- `Abbrechen` (Z. 4433) setzt das Abbruchflag unter Lock, beendet die Prozesse und wartet
  **asynchron** auf `WartenAufEnde` (15 s). Erst `AbbruchAbschliessen` (Z. 4478) setzt die UI
  zurück und gibt den Neustart frei (`_laeuft=false`).
- `OnClosing` (Z. 4715) schließt erst nach dieser Bereinigung (`_schliessenNachAbbruch`).
- `LaufAktuell` (Z. 2529) prüft Kontext und aktuellen Lauf; Status, Zähler, Fortschritt und
  Dateizugriffe laufen nur für den gültigen Kontext. Die Abschlussanzeige nutzt
  `Dispatcher.BeginInvoke` (kein Deadlock).

**Praktische Nachweise:**
| Test | Ergebnis |
|---|---|
| Abbruch während der Dauerermittlung (3-s-Testfenster) + Neustart | ein Start, MP4, **0 Temp**, 0 Fehler |
| Abbruch während der Paketprüfung (3-s-Testfenster) + Neustart | „Bereit.“, danach Fertig, **0 Temp**, **0 ffmpeg-Prozesse** |
| Abbruch unmittelbar vor dem ersten ffprobe-Start (`AUDIT_DELAY_PRE`) | **0 ffprobe-Prozesse**, danach Fertig, 0 Temp |
| Programmende während Remux (WM_CLOSE) | Prozess beendet, 0 Temp |
| Programmende während der Prüfung (Delay-Testfenster) | Prozess beendet, 0 Temp |
| Programmende während hängender Untertitelextraktion (Proxy) | Prozess beendet, 0 Temp, 0 ffmpeg-Prozesse, SRT unverändert |
| Geschützte Dateien | `gross.mp4` SHA-256-identisch; `komplett.deu.srt` unverändert |

## A02 — Überschreibfreigabe (unverändert erhalten)

Die in FIX-039 eingeführte Laufbindung (`UeberschreibLauf`, `Bereitstellen(j, temp, lauf)`) bleibt
unverändert. Nachweise mit 3.54:
- Überschreiben → Abbruch → Spurauswahl-Direktstart: **keine Übernahme**, `gross.mp4`
  SHA-256-identisch, 0 Temp.
- Reguläres Überschreiben (Ziel vorher durch andere MP4 ersetzt): ersetzt, 302,7 MB, neuer Hash.
- Beschädigte Ausgabe + vorhandene MP4: unverändert, Fehler.

## Regression und Build

| | |
|---|---|
| Regression | Multi-Spur/Kapitel/Forced ohne Codec-Warnung; beschädigte Quelle mit Prüfwarnung; Forced-SRT `forced=1`; 12er-Stapel 12×1, 0 Fehler |
| Performance | Remux/Prüfung ~0,4 s; keine zusätzlichen Wartezeiten im Normallauf; Bereinigung nur im Abbruchfall |
| Build | `build.ps1`, 3.54.0.0; ältere EXEs 3.46–3.53 unverändert |
| EXE | `1Ausgabe\mkv2mp4_v3.54.exe` · 737.280 B |
| SHA-256 | `F0E531054A782F51325104B1A9E17247A2CB22C94694692183E18FE57DB1FDF9` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: **0 Klone** |

## Verbleibende Einschränkungen

- Die kritischen Zeitfenster werden über Testhaken (`AUDIT_DELAY`, `AUDIT_DELAY_PRE`) im Testbuild
  erzeugt; der Release-Code enthält die Absicherung ohne Verzögerung.
- Kodi-Wiedergabe und Netzwerkdateien bleiben offene praktische Prüfungen.
- Keine Änderung an Oberfläche, Abhängigkeiten oder Kodierung; kein Tag/Release.
