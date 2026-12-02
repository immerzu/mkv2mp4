# mkv2mp4 — Arbeitscheckliste FIX-032

Ausgangscommit `412e0c679f16426d610ae9de08da2bf00c70e330` · Version 3.46 · 2026-12-02

| # | Problem | Status | Nachweis |
|---|---|---|---|
| 1 | **AUD-003 Einlesesperre** | **behoben** | `_einleseLaeuft = true` in `Einlesen` (vor dem Task), `false` in `EinlesenUebernehmen` und im Fehler-Dispatcher; `Starten` prüft die Sperre. Praktisch: bei gefüllter Liste (150) neu eingelesen und währenddessen Start → **Aktiv 0/3, keine Konvertierung**; nach Abschluss Start → **3/3, „Konvertierung läuft"**. |
| 2 | **AUD-002 Paketprüfung** | **behoben** | `ZaehlePakete`: Wächter-Timer beendet den Prozessbaum (`ProzessBaumBeenden` mit `taskkill /F /T` vor `Kill`), `WaitForExit(5000)`, stderr-`Wait(2000)`, Exitcode ≠ 0 ⇒ `false`, Abbruch/Timeout ⇒ `false`. Praktisch: hängender Prozess ohne Ausgabe → **978 ms**, `ok=false`; Prozess mit Paket und Exitcode 3 → **ok=false, pakete=1** nach 18 ms. |
| 3 | **AUD-001 Überschreibfreigabe** | **behoben** | In der Start-Schleife werden `Ueberschreiben`, `ZielAltGroesse`, `ZielAltMtime` für jeden Job zurückgesetzt; nur die aktuelle Freigabe zählt. Schutz temporärer Dateien/Sicherungen unverändert. |
| 4 | **AUD-004 Diagnosegröße** | **behoben** | `SpeichereFfmpegAusgabe` begrenzt auf **5 MB UTF-8** (binäre Kürzung) mit Hinweis „… (Diagnose gekürzt: maximal 5 MB je Datei)"; Rotation 20 bleibt. Praktisch: 6-MB-Ausgabe → **5.242.880 B** (5 MB). |

## Regression
- Reguläres Remuxing: 100 %, MP4 erzeugt (Läufe in FIX-032-Tests).
- Audio-Schnellprüfung unverändert (110–190 ms/Datei).
- Keine Nutzerdateien verändert.

## Einschränkungen
- Der Reset der Überschreibfreigabe ist im Code belegt und durch den v3.45-Test „nachträglich erzeugte MP4 bleibt" praktisch abgesichert; ein zweiter Lauf mit derselben Datei entfernt die Zeile (kein Ersatz).
