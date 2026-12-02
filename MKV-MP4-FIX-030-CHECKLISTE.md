# mkv2mp4 — Arbeitscheckliste FIX-030 (Auditbefunde)

Ausgangscommit `7e6b1914d10b03d46a6725c5d1bdc464ea7dcc84` · Version 3.43 → 3.44 · 2026-12-02

| # | Befund | Status | Ergebnis / Nachweis |
|---|---|---|---|
| FIX-01 | AUD-001 P0 Überschreiben | **behoben** | Ausgabe in `j.Ziel + ".<pid>.mkv2mp4-part"`, `-f mp4`; Prüfung auf der temp; `Bereitstellen` ersetzt atomar (`File.Replace`, Fallback Move + Rollback); bei Fehler bleibt die alte MP4. Nachweise: Überschreiben OK (116 KB → 105 MB), Abbruch lokal (SHA gleich, 116.421 B), Schreibfehler (SHA gleich), neue Konvertierung (MP4 entsteht), Neu+Abbruch (keine MP4, keine temp), Netzwerk Z: (Abbruch SHA gleich, Überschreiben OK). |
| FIX-02 | AUD-002 Timeouts | **behoben (Code)** | `Helfer.Run` mit `WaitForExit(60000)` + Kill + Meldung; `ZaehlePakete` mit Gesamtlimit `30 s + 0,3 s/MB`, Kill und Protokolleintrag. Praktischer Hänge-Nachweis nicht erzeugt (kein hängendes Netzlaufwerk verfügbar) → teilweise. |
| FIX-03 | AUD-003 UI blockiert | **behoben** | `Einlesen` startet `Task.Run`; Suche + `ErzeugeJob` im Hintergrund, Übernahme im UI-Thread (`EinlesenUebernehmen`), `_einleseId` entwertet alte Läufe, Autostart über `_startNachEinlesen`. Nachweis: 150 Dateien, Protokoll-Klick während des Einlesens 7 ms, Zähler danach 150. |
| FIX-04 | AUD-004 Diagnosedateien | **behoben** | `Aufraeumen` löscht zusätzlich `ffmpeg_*.txt` über 20 Dateien (nur dieser Präfix). Nachweis: 44 → 20 nach einem Lauf. |
| FIX-05 | AUD-005 Feld | **behoben** | `Job.AudioFehler`/`AudioPruefungOffen` entfernt; keine Referenzen mehr. |
| FIX-06 | AUD-006 Doku | **behoben** | README DE/EN: 100 % je Datei, Gesamtbalken 0 % nach Lauf, Prüfung nicht blockierend. |
| FIX-07 | AUD-007 Status | **behoben** | Bei 0 offenen Jobs: `Texte.NichtsZuTun` in Laufschrift **und** rechter Statuszeile. Nachweis: 2 Dateien, beide vorhanden → 0 Zeilen, 0 %, Meldung. |
| FIX-08 | AUD-008 Audio-Prüfung | **behoben** | Mux-Test entfernt (seit v3.41 ohne Blockwirkung, Dekodierung ist die Prüfung): 3 statt 6 Prozesse je Datei. Zeit bleibt 110–125 ms (vorher 122–350 ms); Dekodierung, lokale Beschränkung, 5-s-Limit, Hinweisverhalten unverändert. |

## Auditkorrekturen

- Prüfstatistik: **45 Prüfpunkte**, davon 24 bestanden, 13 mit Befund, 7 teilweise, 1 nicht prüfbar.
- AUD-001 auf **P0** hochgestuft.
- AUD-008 präzisiert: 6 Prozesse je Datei (3 Mux + 3 Decode), gemessen 122–350 ms; nach FIX-08
  3 Prozesse, 110–125 ms.
- Befundzuordnungen in der Checkliste berichtigt (A03/A04/A07/A08).
- Bearbeitungsstatus aller acht Befunde im Bericht ergänzt.
