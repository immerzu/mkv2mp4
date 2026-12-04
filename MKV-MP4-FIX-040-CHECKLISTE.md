# mkv2mp4 — Arbeitscheckliste FIX-040

Ausgangscommit `278a8a8c10a1d584458cb2f9d354ec4ea15ca025` · Version 3.54 · 2026-12-04

## A01 — Hintergrundtasks vollständig absichern

| Punkt | Status | Beleg / Fundstelle |
|---|---|---|
| Verarbeitungsbezogene Tasks eindeutig erfassen und dem Lauf zuordnen | erledigt | `LaufKontext` (Z. 892); `Arbeite` meldet sich an/ab (Z. 2554/2726); `Task.Run(Arbeite(..., kontext))`. |
| Alle FFmpeg-/FFprobe-Starts gegen Abbruch absichern | erledigt | `LaufKontext.Starten` (Z. 892 ff.); `Helfer.Run` mit Kontext (Z. 802); `Probe`/`DauerErmitteln`/`SpurDauer`/`StarteFfmpeg`/`ExtrahiereUntertitel`/`ZaehlePakete` (Z. 3612, 3483, 2830, 4107). |
| Nach Abbruch keine weiteren Prozesse des Laufs | erledigt | `LaufKontext.Abbrechen` setzt das Abbruchflag unter Lock; `Starten` liefert danach `null` (kein Prozess). |
| Neustart erst nach abgeschlossener Bereinigung | erledigt | `Abbrechen` wartet asynchron (`WartenAufEnde`); `_laeuft` bleibt bis `AbbruchAbschliessen` (Z. 4478) true. |
| Programmende erst nach Bereinigung | erledigt | `OnClosing` (Z. 4715) setzt `_schliessenNachAbbruch`; `Close()` erst in `AbbruchAbschliessen`. |
| Veraltete Statusmeldungen/Zähler/Dateizugriffe verhindern | erledigt | `LaufAktuell` (Z. 2529) prüft Kontext + `_laufKontext`; `MeldeFortschritt`, `finally`, `Bereitstellen` gebunden. |
| Wartezeiten asynchron | erledigt | Prozess-/Task-Warten im Hintergrund-Task; UI bleibt bedienbar. |
| Keine Dispatcher-Deadlocks / langen Sperren | erledigt | `Dispatcher.BeginInvoke` für die Abschlussanzeige; der Lauf-Lock wird nicht um Netzwerk-I/O gehalten. |

**Nachweise:**
- **Dauerermittlung:** Testbuild (3 s nach der Ermittlung), Abbruch + Neustart → ein Start, MP4, 0 Temp.
- **Paketprüfung:** Testbuild (3-s-Prüfungsfenster), Abbruch + Neustart → „Bereit.“, danach Fertig, 0 Temp, 0 ffmpeg-Prozesse.
- **Unmittelbar vor ffprobe:** Testbuild (`AUDIT_DELAY_PRE`, 3 s vor der Analyse), Abbruch + Neustart → **0 ffprobe-Prozesse**, danach Fertig, 0 Temp.
- **Programmende:** WM_CLOSE während Remux, während Prüfungsfenster und während hängender Untertitelextraktion (Proxy) → Prozess beendet, 0 Temp, 0 ffmpeg-Prozesse.
- **Geschützte Dateien:** `gross.mp4` SHA-256-identisch; `komplett.deu.srt` unverändert.

## A02 — Überschreibfreigabe unverändert erhalten

| Punkt | Status | Beleg |
|---|---|---|
| Freigabe an Lauf und Zieldatei gebunden | erledigt | `UeberschreibLauf`/`Bereitstellen(j, temp, lauf)` (FIX-039) unverändert. |
| Keine Übernahme früherer Freigaben | erledigt | Überschreiben → Abbruch → Spurauswahl: `gross.mp4` SHA-identisch, Fehler. |
| Reguläres Überschreiben | erledigt | Ziel vorher durch andere MP4 ersetzt, „Ja“ → 302,7 MB, neuer Hash. |
| Schutz beschädigter Ausgaben | erledigt | vorhandene `kaputt.mp4` + Prüfabweichung → unverändert. |

## Abschluss

- [x] Sämtliche Prozessstart-/Task-Endpfade im endgültigen Quellcode kontrolliert.
- [x] Gezielte Regressionstests: Multi-Spur/Kapitel/Forced, beschädigte Quelle, Forced-SRT, 12er-Stapel (12×1).
- [x] Duplikations-Audit: **0 Klone**.
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Version 3.54 gebaut (737.280 B, 3.54.0.0).
- [x] Nummerierte EXE in `1Ausgabe\`; 3.46–3.53 unverändert.
- [x] Commit und Push auf `main` (Abschlussbericht).
- [x] HEAD = origin/main (nach dem Push geprüft).
