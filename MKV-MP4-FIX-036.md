# mkv2mp4 — Bericht FIX-036 (AUDIT-002-Behebung)

Datum: 2026-12-04 · Version 3.50 · Ausgangscommit `d44af62d2e57f6ffae3b587b6cb2faae414572ef`
Programmstand davor: `f00667625144b488c0ca9089b34e7ed863509e93` (v3.49)

## 1. Umfang

Behebung der 14 Befunde aus AUDIT-002 sowie des zusätzlichen Forced-Restbefunds (AUD2-015).
Keine Neustrukturierung, keine neuen Abhängigkeiten, kein Release/Tag. Alle Änderungen sind auf
`src/WpfMain.cs` und die Projekt-Dokumentation begrenzt.

## 2. Ergebnis je Befund

### AUD2-001 — P2 — Temp-Rest nach Abbruch: **behoben**
**Fundstelle:** `Arbeite` Z. 2422–2424, 2430, 2464, 2503; `TempLoeschen` Z. 2761–2779; `StarteFfmpeg` Z. 3246.
**Korrektur:** Die temporäre Ausgabe wird in der lokalen Variablen `temp` gehalten (PID + GUID) und an `StarteFfmpeg(j, temp, …)` übergeben. Bei `_abbrechen || lauf != _laufId` wird genau diese Temp gelöscht, unabhängig von der inzwischen erhöhten `_laufId`. `Abbrechen()` löscht zusätzlich `j.Temp`.
**Nachweis:** 302,7-MB-MKV, Überschreiben bestätigt, Abbruch nach 150 ms: 0 `.mkv2mp4-part`, vorhandene MP4 SHA-256-identisch (`B17CF87B…`). Schließen während des Laufs: 0 Temp-Reste.
**Einschränkung:** Abbruch während Analyse/Prüfung ist codegeprüft (derselbe lokale Temp-Pfad), nicht separat ausgelöst.

### AUD2-002 — P2 — Doppelte Einreihung/Doppelstart: **behoben**
**Fundstelle:** `Einreihen` Z. 2348–2357; `StarteNaechsten` Z. 2360–2384; `SpurenWaehlen` Z. 4005–4040; `HinzugefuegtUebernehmen` Z. 1587; `Starten` Z. 2305.
**Korrektur:** `Einreihen()` prüft Status (`Aktiv`/`Pruefung`/`Fertig`) und `_warteschlange.Contains`. `StarteNaechsten` überspringt aktive/fertige Jobs beim Dequeue. Alle Einreihungswege nutzen die Methode.
**Nachweis:** Im Audit reproduzierter 12er-Stapel mit Spurauswahl auf einer wartenden Zeile während des Laufs: **12 × 1 Start**, 12 MP4, 0 Fehler, 0 Temp-Reste (vorher: d12 doppelt, Fehler, „0 Fehler“).

### AUD2-003 — P2 — Beschädigte Quelle als „Fertig“: **behoben**
**Fundstelle:** `Arbeite` Z. 2448–2472; `PruefePakete` Z. 3718–3730, 3750–3756; `HinweisAuswahl` Z. 3963–3974; `_anzahlMitWarnung` Z. 2547; `AbschlussLinks` Z. 326.
**Korrektur:** `Job.PruefWarnung` wird bei jedem Prüfbefund gesetzt und über Job-Hinweis, Statuszeile, LOG und Abschlussmeldung („N Datei(en) mit Pruefwarnung“) sichtbar. Ist eine MP4 vorhanden und der Benutzer hat Überschreiben bestätigt, wird bei Prüfbefund **nicht** ersetzt: Temp wird gelöscht, Status Fehler, alte MP4 bleibt.
**Nachweis:** `kaputt.mkv` (40,023 s → 1,08 s): Fertig-Hinweis „Dauer weicht ab“, Lauf „1 mit Pruefwarnung“. Vorhandene `kaputt.mp4` (200.990 B) + Überschreiben: MP4 unverändert, Fehler „vorhandene MP4 bleibt erhalten“. Grundsatz „Prüfung blockiert nicht“ bleibt für neue Ziele erhalten.

### AUD2-004 — P2 — Zweiter Forced-Dialog: **behoben**
**Fundstelle:** `StarteNaechsten` Z. 2360–2363; `ForcedPruefen` Z. 4033–4100.
**Korrektur:** `if (_forcedFrageOffen) return;` am Beginn von `StarteNaechsten`; der Abschluss-Guard bleibt.
**Nachweis:** Code; parallele Forced-Fälle im PGS-Test ohne verschachtelte Dialoge. Ein paralleler Reproduktionslauf war nicht erforderlich.

### AUD2-005 — P2 — Direktstart während des Einlesens: **behoben**
**Fundstelle:** `SpurenWaehlen` Z. 3995–4010.
**Korrektur:** Bei `_einleseLaeuft` bricht die Spurauswahl mit „Einlesen laeuft“ ab; laufende Jobs (`Aktiv`/`Pruefung`) erhalten „Datei wird bereits verarbeitet“.
**Nachweis:** Code; Einlese-/Startpfad im 20-Datei-Test unverändert schnell und bedienbar.

### AUD2-006 — P3 — Codec-Warnung nach Konvertierung: **behoben**
**Fundstelle:** `PruefePakete` Z. 3720–3730 (Dauer nur Video/Ton), Z. 3750–3756 (erwarteter Codec `mov_text`).
**Korrektur:** Für `s.Konvertieren` wird `mov_text` erwartet; die Dauerprüfung ignoriert Untertitelspuren (auch längere).
**Nachweis:** `komplett.mkv` und `forced1.mkv`: keine „Spur-Codec weicht ab“-Zeile; Paketprüfung lief („Fertig … Pruefung 0.1 s“).

### AUD2-007 — P3 — UT-Extraktion TOCTOU: **behoben**
**Fundstelle:** `ExtrahiereUntertitel` Z. 2633–2702; `UntertitelBereitstellen` Z. 2704–2730.
**Korrektur:** Ausgabe in eine eigene Temp-Datei; Bereitstellung per `File.Move` ohne Überschreiben, fortlaufende Nummerierung bei zwischenzeitlich belegtem Namen; Fehler löschen nur die eigene Temp.
**Nachweis:** Vorhandene `komplett.deu.srt` („ALT“) blieb unverändert; neue `komplett.deu.2.srt`, `komplett.deu.3.srt`, `komplett.eng.srt`; Inhalt und Zeiten korrekt; 0 Temp-Reste.

### AUD2-008 — P3 — Zwei Klicks beim Schließen: **behoben**
**Fundstelle:** `OnClosing` Z. 4412–4426.
**Korrektur:** Nach `Abbrechen()` wird `Close()` per Dispatcher ausgelöst; der zweite `OnClosing`-Durchlauf sieht `_laeuft == false`.
**Nachweis:** WM_CLOSE während eines Laufs: Prozess beendet, 0 Temp-Reste.

### AUD2-009 — P3 — Doku-Widersprüche: **behoben**
**Fundstelle:** `README.md`, `AGENTS.md`, `AGENT_STATUS.md`, `HANDOVER.md`, Auditdokumente.
**Korrektur:** README DE/EN/RU (normale vs. Forced-Untertitel), AGENTS (Release nur mit Freigabe), HANDOVER/AGENT_STATUS auf v3.50, lokale Pfade anonymisiert (`%LOCALAPPDATA%`, `%TEMP%`), A03.4/A07.2 berichtigt, „MKV ohne Videospur“.
**Nachweis:** Repo-Suche nach dem lokalen Benutzerpfad = 0 Treffer; letztes Release bleibt v3.43 (kein Tag/Release in FIX-036).

### AUD2-010 — P3 — Toter `Aufraeumen(Job)`: **behoben**
**Korrektur:** Methode entfernt; `Aufraeumen(string,string)` für Logs bleibt.
**Nachweis:** Keine Referenz im Quellcode.

### AUD2-011 — P3 — Unbegrenzte Wartezeiten: **behoben**
**Fundstelle:** `StarteFfmpeg` Z. 3271–3305 (Inaktivitäts-Watchdog), Konstanten Z. 2887–2894; `ExtrahiereUntertitel` Z. 2654–2662 (15-min-Limit, stderr asynchron).
**Korrektur:** Remux: Watchdog beendet den eigenen Prozessbaum, wenn 10 min keine Fortschrittszeile kam; Untertitel: 15-min-Gesamtlimit. Legitime lange Läufe mit Fortschritt werden nicht abgebrochen.
**Nachweis:** Testbuild `/define:AUDIT_FAST` (5 s) mit hängender `ffmpeg.exe`-Attrappe: nach 5 s „Keine Fortschrittsmeldung seit 5 s – Prozess beendet“, Fehlerstatus, keine MP4, 0 Temp-Reste. Release-Limit 10 min/15 min, kein Testhaken im Release.
**Einschränkung:** Untertitel-Timeout nicht separat praktisch ausgelöst (gleiches `WaitForExit`-Muster, codegeprüft).

### AUD2-012 — P4 — `Helfer.Q`: **behoben**
**Fundstelle:** `Helfer.Q` Z. 736–763.
**Korrektur:** Backslashes vor `"` und am Ende werden nach der Windows-Regel verdoppelt.
**Nachweis:** Code; alle Pfadaufrufe weiterhin in Quotes.

### AUD2-013 — P4 — Protokoll-`GespeichertBis`: **behoben**
**Fundstelle:** `Protokoll.Speichern` Z. 4822.
**Korrektur:** `GespeichertBis = Math.Min(Puffer.Count, GespeichertBis + index)`; bei Schreibfehler bleibt der Stand unverändert.
**Nachweis:** Code; Begrenzungen 5 MB/20 und 20 Diagnosedateien unverändert.

### AUD2-014 — P4 — Wartbarkeit: **dokumentiert**
`src/WpfMain.cs` bleibt eine Datei (4.9xx Zeilen). Kein Umbau ausschließlich wegen der Zeilenzahl (Auftragsgrenze). Aufgabe für eine spätere Änderung.

### AUD2-015 — P2 — Forced-Abfrage nur für Bildformate: **behoben**
**Fundstelle:** `Analysiere` Z. 1460–1478.
**Korrektur:** `!s.Kompatibel && (s.Forced || s.ForcedVerdacht || IstBildUntertitel(s.Codec))`; damit lösen auch fremde Text-Codecs mit Forced-Flag/Verdacht die Abfrage aus. Bildspuren ohne Flag bleiben konservativ.
**Nachweis:** Code; PGS mit/ohne Flag erneut praktisch geprüft (Abfrage, Nein/Ja, Freigabe je Lauf). Ein fremder Text-Codec war nicht erzeugbar (Matroska-Muxer lehnt `sami` ab), daher kein praktischer Einzeltest.

## 3. Praktische Nachweise (Version 3.50)

| Prüfung | Ergebnis |
|---|---|
| Multi-Spur + Kapitel + Forced | MP4: h264, 2× aac, mov_text forced, Kapitel-Track; **keine** Codec-Warnung; 0,2 s |
| Forced-SRT | `forced=1`, keine Warnung, Paketprüfung lief |
| Beschädigte Quelle | Prüfwarnung sichtbar, „1 mit Pruefwarnung“ |
| Vorhandene MP4 + Prüfabweichung | alte MP4 unverändert, Fehler mit Grund |
| 12er-Stapel + Spurauswahl während des Laufs | 12×1 Start, 12 MP4, 0 Fehler, 0 Temp |
| Überschreiben + Abbruch (302,7 MB) | 0 Temp-Reste, MP4 SHA unverändert |
| Schließen während des Laufs | Prozess endet, 0 Temp-Reste |
| UT-Extraktion | vorhandene Datei unverändert, neue nummeriert, 0 Temp |
| PGS ohne Flag | Abfrage „nicht abschliessend pruefbar“; Nein überspringt, Ja wandelt |
| PGS mit Flag | Abfrage „erzwungen (Track-Flag)“; Spurauswahl fragt erneut (Freigabe je Lauf) |
| Hänger-Test (Testbuild 5 s) | Fehler „Keine Fortschrittsmeldung seit 5 s“, keine MP4 |

## 4. Build, EXE, Audit

| | |
|---|---|
| Build | `build.ps1`, isoliert geprüft; ältere EXEs 3.46–3.49 unverändert |
| EXE | `1Ausgabe\mkv2mp4_v3.50.exe` · 733.184 B · 3.50.0.0 |
| SHA-256 | `4B4AB6A12BD34067FDAC854980C6B2FFA521EA25DD6D57F0D71ED35F4BBC49F6` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: **0 Klone** |
| Commit/Push | siehe Abschlussbericht (HEAD = origin/main) |

## 5. Verbleibende Einschränkungen

- Fremde inkompatible **Text**-Forced-Codecs sind in Matroska nicht erzeugbar; die Erweiterung ist
  codegeprüft, PGS praktisch.
- Untertitel-Timeout (15 min) nicht separat praktisch ausgelöst; der Remux-Watchdog ist belegt.
- Kodi-Wiedergabe weiterhin nicht praktisch geprüft (keine Testumgebung).
- Keine Netzwerkdateien/Netzabbruch getestet (unverändert).
- `src/WpfMain.cs` bleibt eine Datei (AUD2-014, bewusst).
