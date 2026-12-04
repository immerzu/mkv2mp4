# mkv2mp4 — Auditbericht AUDIT-002

Datum: 2026-12-04 · Version 3.49 · Ausgangscommit `f00667625144b488c0ca9089b34e7ed863509e93`
Prüfer: Agent · Prüfart: risikoorientiertes Vollaudit (Quellcode, isolierter Build, gezielte Praxistests, Online-Recherche)
Checkliste: `MKV-MP4-AUDIT-002-CHECKLISTE.md` (55 Prüfpunkte)

## 1. Umfang und Methode

| | |
|---|---|
| Untersucht | `src/WpfMain.cs` (4.972 Zeilen, 237.682 B), `src/VersionInfo.cs`, `src/app.manifest`, `build.ps1`, `tools/make-icon.ps1` |
| Nicht Teil des Builds | `legacy/*` (WinForms/PowerShell, 1.639 Zeilen) — getrennt erfasst, nicht auditiert |
| Dokumentation | `AGENTS.md`, `README.md` (DE/EN/RU), `AGENT_STATUS.md`, `HANDOVER.md`, `RELEASE_NOTES.md`, Checklisten 030–035 |
| Praktisch | UI-Automation auf separatem Windows-Desktop, isolierte Testdaten in `%TEMP%\audit002`, synthetische MKV/MP4/PGS |
| Nicht verändert | Programmcode, Version, `1Ausgabe`-EXE, Nutzerdateien; nur Auditdokumentation und `AGENT_STATUS.md` |
| Kontrollbuild | `csc` direkt nach `%TEMP%\audit002\mkv2mp4_audit002.exe` (730.112 B, 3.49.0.0); `build.ps1` bewusst nicht ausgeführt (würde `1Ausgabe` überschreiben) |

## 2. Ergebnis im Überblick

**55 Prüfpunkte: 27 bestanden, 17 mit Befund, 10 teilweise, 1 nicht prüfbar, 0 nicht anwendbar.**
**15 eigenständige Befunde: 6 × P2, 6 × P3, 3 × P4. Kein P0, kein P1.** (Korrektur nach dem Review
von Agent A: A03.4 ist ein Befund, A07.2 nur teilweise geprüft; AUD2-015 ergänzt.)

Die Kernfunktion (verlustfreies Remux, Temp+atomarer Ersatz, Forced-Behandlung, asynchrones Einlesen, Log-Rotation) ist tragfähig. Die P2-Befunde betreffen Randabläufe: Aufräumen nach Abbruch, doppelte Einreihung, irreführende Fertig-Meldung bei beschädigter Quelle sowie zwei Dialog-/Einlese-Rennen.

## 3. Befundregister

### AUD2-001 — P2 — `.mkv2mp4-part` bleibt nach Abbruch liegen
**Fundstelle:** `Arbeite` Z. 2373–2382 (Löschung nur bei `lauf == _laufId`), `Abbrechen` Z. 4008–4014 (Temp nur bei Status `Aktiv`/`Pruefung`), `TempLoeschen` Z. 2638.
**Ursache:** `Abbrechen()` erhöht `_laufId`, bevor der Task nach `StarteFfmpeg` seine Temp löscht. Die Bedingung `lauf == _laufId` ist dann falsch; `Abbrechen()` selbst löscht nur, wenn `j.Temp` zu diesem Zeitpunkt schon gesetzt war. Das Zeitfenster zwischen Task-Start und `j.Temp`-Zuweisung bleibt unbereinigt.
**Auswirkung:** Nach einem Abbruch kann die vollständige temporäre Ausgabe (im Test 605,3 MB) im Zielordner bleiben. Kein Datenverlust, aber Speichermüll und Verstoß gegen die Portable-Aufräumregel.
**Nachweis:** `gross.mp4.32856.6e1c7619.mkv2mp4-part`, 634.717.385 B, nach Abbruch 150 ms nach Start; alte `gross.mp4` blieb byte-identisch.
**Korrektur:** Beim Abbruch die Temp des Jobs unabhängig von `_laufId` löschen (sie gehört eindeutig zum Job), z. B. `TempLoeschen(j)` vor dem `return`; zusätzlich nach dem Task-Ende erneut aufräumen.

### AUD2-002 — P2 — Doppelte Einreihung über die Spurauswahl; Fehler wird nicht gezählt
**Fundstelle:** `SpurenWaehlen` Z. 3855–3858 (`_warteschlange.Enqueue(j)` ohne Duplikatprüfung), `StarteNaechsten` Z. 2318–2324, `Zaehlen` Z. 1904, `Arbeite.finally` Z. 2480 (`_jobs.Remove(j)`).
**Ursache:** Wird während eines laufenden (nicht pausierten) Laufs die Spurauswahl für einen bereits wartenden Job bestätigt, wird derselbe Job ein zweites Mal eingereiht. Zwei Tasks bearbeiten denselben `Job`; der zweite scheitert beim Bereitstellen („Zieldatei wurde zwischenzeitlich erstellt“). Der Fehler wird nicht als Fehler gezählt, weil der Job nach dem ersten Abschluss aus `_jobs` entfernt wurde.
**Auswirkung:** Doppelte Konvertierung derselben Datei, zusätzlicher ffmpeg-Lauf, Fehlermeldung im Log, während die Oberfläche „12 von 12 fertig, 0 Fehler“ meldet. Kein Datenverlust.
**Nachweis:** 12-Datei-Stapel, während des Laufs letzte wartende Zeile → Spuren → OK: `d12.mkv` zweimal „Konvertierung gestartet“, zweiter Lauf mit Fehler; Abschluss „12 von 12 Datei(en) fertig“, `LblFehler=0`.
**Korrektur:** Vor dem Einreihen `if (_warteschlange.Contains(j)) return;` (oder Statusprüfung); zusätzlich `BtnSpuren` während eines Laufs für wartende Jobs sperren.

### AUD2-003 — P2 — Beschädigte Quelle wird als „Fertig“ gemeldet
**Fundstelle:** `PruefePakete` Z. 3544–3644, `Arbeite` Z. 2394–2401.
**Ursache:** Die Paketprüfung erkennt die Dauerabweichung (40,023 s → 1,08 s), protokolliert sie aber nur als Warnung. Der Job erhält keinen `Hinweis`, die Statuszelle zeigt „Fertig“.
**Auswirkung:** Eine unvollständige MP4 wird als Erfolg angezeigt; der Benutzer bemerkt den Verlust nur im Protokoll. Bewusste Designentscheidung „Prüfung blockiert nicht“ wird respektiert, die Sichtbarkeit ist jedoch unzureichend.
**Nachweis:** Auf 200 KB gekürzte MKV → MP4 mit 1,08 s; Log: „Dauer weicht ab: 40,023 → 1,08 – MP4 bleibt erhalten“; Status „Fertig“.
**Korrektur:** Prüfbefund zusätzlich als `j.Hinweis`/Tooltip setzen (z. B. „Prüfung: Dauer weicht ab“) und in der Statuszelle als Warnung kennzeichnen; Blockade bleibt aus.

### AUD2-004 — P2 — Zweiter modaler Forced-Dialog während offener Abfrage
**Fundstelle:** `StarteNaechsten` Z. 2318–2324, `ForcedPruefen` Z. 3885–3947, `Arbeite.finally` Z. 2483 (`StarteNaechsten`).
**Ursache:** `_forcedFrageOffen` schützt nur `Abschluss()`, nicht `StarteNaechsten`. Endet während der offenen Abfrage ein paralleler Job, ruft `Arbeite.finally` `StarteNaechsten` erneut auf; `_forcedFreigabe` ist noch `null`, sodass ein zweiter Dialog geöffnet wird.
**Auswirkung:** Zwei verschachtelte modale Abfragen, doppelte Frage, verwirrende Bedienung. Kein Datenverlust.
**Nachweis:** Codebefund (nicht praktisch reproduziert); `ShowDialog` pumpt Dispatcher-Nachrichten, `StarteNaechsten` ist über `Arbeite.finally` erreichbar.
**Korrektur:** In `StarteNaechsten` zu Beginn `if (_forcedFrageOffen) return;` ergänzen.

### AUD2-005 — P2 — Direktstart über die Spurauswahl während des Einlesens
**Fundstelle:** `SpurenWaehlen` Z. 3828–3877, `Einlesen` Z. 1681–1699, `EinlesenUebernehmen` Z. 1744–1750 (`_jobs.Clear()`).
**Ursache:** `Starten` prüft `_einleseLaeuft`, `SpurenWaehlen` nicht. Wird während des Einlesens die Spurauswahl für einen alten Eintrag bestätigt, startet der Direktstart; `EinlesenUebernehmen` leert anschließend die Liste.
**Auswirkung:** Der laufende Job verschwindet aus der Oberfläche, während er weiterarbeitet; Zähler und Protokoll werden zurückgesetzt. Kein Datenverlust (MP4 wird erzeugt), aber inkonsistenter Zustand.
**Nachweis:** Codebefund (nicht praktisch reproduziert); Pfad ist eindeutig.
**Korrektur:** In `SpurenWaehlen` bei `_einleseLaeuft` mit Hinweis abbrechen (wie `Starten`).

### AUD2-006 — P3 — Konvertierte Untertitel werden als Codec-Abweichung gemeldet
**Fundstelle:** `PruefePakete` Z. 3595–3606.
**Ursache:** `erwartetCodecs` enthält den Quell-Codec (`subrip`); die Zieldatei enthält `mov_text`. Die beabsichtigte Konvertierung wird als Abweichung gewertet.
**Auswirkung:** Falsche Warnung im Protokoll bei jeder Forced-Konvertierung; keine Auswirkung auf die Datei.
**Nachweis:** Log: „Spur-Codec weicht ab: subrip → mov_text – MP4 bleibt erhalten“ bei `komplett.mkv` und `forced1.mkv`.
**Korrektur:** Für `s.Konvertieren` den erwarteten Codec `mov_text` einsetzen.

### AUD2-007 — P3 — Untertitel-Extraktion: TOCTOU zwischen Namenswahl und `-y`/Löschen
**Fundstelle:** `UntertitelZiel` Z. 2505–2520, `ExtrahiereUntertitel` Z. 2560–2609 (`-y` Z. 2565, Löschen Z. 2579, 2589, 2598).
**Ursache:** Der Zielname wird geprüft (nummeriert, vorhandene Dateien werden nicht gewählt), danach schreibt ffmpeg mit `-y`. Entsteht die Datei zwischen Prüfung und Schreiben, wird sie überschrieben; im Fehler-/Abbruchfall wird sie gelöscht.
**Auswirkung:** Enges Race-Fenster; praktisch selten, aber ein möglicher Verlust einer fremden SRT/ASS/SUP.
**Nachweis:** Praxistest: vorhandene `komplett.deu.srt` blieb unverändert, neue Dateien `komplett.deu.2.srt`, `komplett.deu.3.srt`, `komplett.eng.srt`; Inhalt und Zeiten korrekt. TOCTOU nur per Code.
**Korrektur:** `-n` statt `-y` und in eine job-eigene Temp-Datei schreiben, danach atomar umbenennen; Löschen nur der eigenen Temp.

### AUD2-008 — P3 — Schließen während eines Laufs erfordert zwei Klicks
**Fundstelle:** `OnClosing` Z. 4238–4248.
**Ursache:** Bei `_laeuft` wird `e.Cancel = true` gesetzt und `Abbrechen()` aufgerufen; das Fenster wird nicht erneut geschlossen.
**Auswirkung:** Der Benutzer muss nach dem Abbruch nochmals schließen; kein Datenverlust.
**Nachweis:** Codebefund; Verhalten aus früheren Tests bekannt.
**Korrektur:** Nach erfolgreichem Abbruch `Close()` erneut auslösen (Flag) oder den Schließen-Vorgang nach dem Abbruch fortsetzen.

### AUD2-009 — P3 — Veraltete/ widerprüchliche Projektdokumentation
**Fundstelle:** `AGENT_STATUS.md` Kopf (Z. 3–20: „Stand 2026-11-27, v3.14“, Fenster 820×380, Prüfung ±0,5 s), `HANDOVER.md` (v3.12/v3.07), `README.md` EN Z. 100 („Subtitle tracks are not copied“), `AGENTS.md` (Release je Version) vs. letztes Release v3.43.
**Ursache:** Dokumentation wurde bei den Versionen 3.44–3.49 nur punktuell nachgezogen.
**Auswirkung:** Irreführende Angaben für Nutzer und Nachfolger; kein Laufzeitfehler.
**Nachweis:** `gh release list` (letztes Release v3.43), Dateiinhalte.
**Korrektur:** `AGENT_STATUS.md`-Kopf und HANDOVER aktualisieren; README-EN-Satz präzisieren; Release-Regel in `AGENTS.md` an die bewusst ausgesetzten Releases anpassen oder Releases nachziehen (nicht Teil dieses Audits).

### AUD2-010 — P3 — Toter Code `Aufraeumen(Job)`
**Fundstelle:** `Aufraeumen(Job j)` Z. 2717–2735.
**Ursache:** Seit der Umstellung auf Temp + `Bereitstellen` (v3.44) gibt es keinen Aufrufer mehr.
**Auswirkung:** Verwirrendes Altverhalten (`File.Delete(j.Ziel)`) im Quellcode; keine Laufzeitwirkung.
**Nachweis:** Keine Referenz auf `Aufraeumen(j)`/`Aufraeumen(job)` im aktiven Code.
**Korrektur:** Methode entfernen.

### AUD2-011 — P3 — Unbegrenzte Wartezeiten in `StarteFfmpeg`/`ExtrahiereUntertitel`
**Fundstelle:** `StarteFfmpeg` Z. 3180 (`p.WaitForExit()`), `ExtrahiereUntertitel` Z. 2576 (`p.WaitForExit()`).
**Ursache:** Kein Zeitlimit; bei hängendem Prozess (Netzwerk/defekter Filter) blockiert der Task, bis der Benutzer abbricht. `Abbrechen` beendet die Prozesse, der Abbruchpfad ist vorhanden.
**Auswirkung:** Ohne Abbruch kann ein Job unbegrenzt hängen; kein Datenverlust. `Helfer.Run` (ffprobe) hat 60 s, `ZaehlePakete` einen Wächter.
**Nachweis:** Code; kein Hänger im Test reproduziert.
**Korrektur:** Kein hartes Zeitlimit für legitime lange Remuxes; stattdessen Fortschritts-Watchdog (keine `-progress`-Zeile seit N Minuten → Prozess beenden) oder Abbruchhinweis in der UI.

### AUD2-012 — P4 — `Helfer.Q` härtet Backslash-vor-Quote nicht
**Fundstelle:** `Helfer.Q` Z. 731–734.
**Ursache:** Nur `"` wird zu `\"`; ein Pfad, der auf `\` endet, würde die schließende Quote escapen.
**Auswirkung:** Praktisch nicht auslösbar, weil nur Dateipfade (nie mit `\` am Ende) übergeben werden.
**Nachweis:** Code.
**Korrektur:** Backslashes vor `"` verdoppeln (Windows-Kommandozeilenregel).

### AUD2-013 — P4 — Protokollspeicherung: `GespeichertBis` kann Zeilen überspringen
**Fundstelle:** `Protokoll.Speichern` Z. 4603–4643 (`GespeichertBis = Puffer.Count` außerhalb des Kopier-Locks).
**Ursache:** Während des Schreibens hinzugekommene Zeilen gelten als gespeichert, obwohl sie nicht in der kopierten Liste waren.
**Auswirkung:** Theoretischer Log-Verlust; im normalen Abschluss (keine parallelen Schreiber) nicht beobachtet.
**Nachweis:** Code.
**Korrektur:** Die Anzahl der tatsächlich geschriebenen Zeilen fortschreiben (nicht `Puffer.Count`).

### AUD2-014 — P4 — Eine Datei, 4.972 Zeilen: Wartbarkeit
**Fundstelle:** `src/WpfMain.cs`.
**Ursache:** UI, Jobmodell, Analyse, ffmpeg-Aufrufe, Prüfung, Dialoge und Protokoll in einer Datei.
**Auswirkung:** Änderungen erfordern viel Kontext; Risiko für Seiteneffekte. Kein akuter Fehler.
**Nachweis:** Dateigröße/Struktur.
**Korrektur:** Bei der nächsten größeren Änderung schrittweise trennen (z. B. `Medien`, `Ffmpeg`, `Protokoll`), ohne Neuentwurf.

## 4. Nachprüfung AUDIT-001 (alle acht Befunde)

| Befund | Stand | Beleg |
|---|---|---|
| AUD-001 P0 Überschreiben/Abbruch | **behoben** | Temp + `Bereitstellen` (File.Replace/Sicherung); Praxistest: alte 605-MB-MP4 nach Abbruch byte-identisch. |
| AUD-002 ffprobe ohne Timeout | **behoben** | `Helfer.Run(..., 60000)`; `ZaehlePakete` mit Wächter. |
| AUD-003 Einlesen blockiert UI | **behoben** | `Einlesen` → `Task.Run`; 20 Dateien in 1,6 s, UI bedienbar. |
| AUD-004 ffmpeg_*.txt ohne Rotation | **behoben** | `Aufraeumen` begrenzt zusätzlich `ffmpeg_*.txt` auf 20. |
| AUD-005 totes Feld `AudioFehler` | **behoben** | Feld entfernt (nur Textbaustein `AudioBefund`). |
| AUD-006 README-Fortschritt veraltet | **offen** | README Z. 76/246 weiterhin „70–100 % Zielprüfung“ (in AUD2-009). |
| AUD-007 Status „Bereit“ statt „Nichts zu tun“ | **behoben** | `Starten` setzt `Texte.NichtsZuTun`/`NichtsZuTunVorhanden`. |
| AUD-008 6 Prozesse je Datei | **behoben** | Audio-Prüfung nutzt nur noch Decode-Stichproben (3 je Datei). |

## 5. Vorbefunde von Agent A

| ID | Ergebnis | Begründung |
|---|---|---|
| **V01** `ExtrahiereUntertitel` `-y` + Löschen | **bestätigt**, P3 | Namenswahl nummeriert korrekt (praktisch belegt); TOCTOU-Fenster und Löschen im Fehlerfall bleiben (AUD2-007). |
| **V02** erneuter `StarteNaechsten` während offener Forced-Abfrage | **bestätigt**, P2 | `_forcedFrageOffen` schützt nur `Abschluss`, nicht den Dialog selbst (AUD2-004). |
| **V03** Direktstart während Neueinlesen | **bestätigt**, P2 | `SpurenWaehlen` prüft `_einleseLaeuft` nicht (AUD2-005). |
| **V04** blockierende/unbegrenzte Wartezeiten | **bestätigt**, P3 | `StarteFfmpeg`/`ExtrahiereUntertitel` ohne Zeitlimit; Abbruch möglich, Restrisiko (AUD2-011). |

## 6. Praktische Prüfungen und Messungen

Testdaten: synthetische MKV mit Video/2 Audio/3 UT (2 normal, 1 forced), 2 Kapitel, Titel-Metadaten; 605-MB-MKV; defekte MKV und MKV ohne Videospur; vorhandene MP4; synthetische PGS (aus FIX-035).

| Prüfung | Ergebnis |
|---|---|
| Multi-Spur-Remux | MP4: h264 + 2× aac (deu/eng) + mov_text (forced, deu) + Kapitel-Track; Titel, Kapitel und Sprachen erhalten; 7,27 MB = Quellgröße |
| Qualität | 640×360, yuv420p, 25 fps, 44,1 kHz/1 Kanal unverändert; Ziel-Bitrate 1,325 Mbit/s (Quelle MKV ohne Angabe) |
| Zeitstempel | MP4-Erstellt/Geändert = MKV-Zeitstempel |
| UT-Extraktion | vorhandene `komplett.deu.srt` („ALT“) unverändert; neue `deu.2`, `deu.3`, `eng`; Inhalt und Zeiten korrekt |
| Überschreiben + Abbruch | alte 605-MB-MP4 byte-identisch erhalten; Temp-Rest 605,3 MB (AUD2-001) |
| Doppelte Einreihung | d12 zweimal konvertiert, zweiter Lauf Fehler, Oberfläche „12 von 12, 0 Fehler“ (AUD2-002) |
| Beschädigte Quelle | MP4 1,08 s statt 40 s, Status „Fertig“, Warnung nur im Log (AUD2-003) |
| MKV ohne Videospur | Fehler "keine Videospur", keine MP4, Quelle unverändert |
| Einlesen/Messung | Start bis Fenster 536 ms; 20 Dateien 1,6 s; RAM 111,7 MB WorkingSet / 104,3 MB privat |
| Remux/Prüfung 605 MB | 0,7 s Remux, 0,7 s Prüfung |
| Audio-Prüfung 40 s | ~130 ms (3 Stichproben) |

**Nicht reproduzierbar:** voller Datenträger, Netzabbruch während der Konvertierung, HDR-Material, Netzwerkordner (kein `Z:`-Bestand), Kodi-Wiedergabe (keine Testumgebung).

## 7. Build und Duplikations-Audit

| | |
|---|---|
| Kontrollbuild | `csc.exe` (Framework 4.8) direkt nach `%TEMP%\audit002\mkv2mp4_audit002.exe`; Exitcode 0; 730.112 B; Dateiversion 3.49.0.0; `1Ausgabe` unverändert |
| Duplikation | `jscpd` min-lines 4/min-tokens 60 (C#, PowerShell): **0 Klone** |
| Git | HEAD = origin/main = `f0066762…`; Arbeitsbaum vor dem Audit sauber |

## 8. Online-Recherche (Abruf 2026-12-04)

| Quelle | Erkenntnis | Relevanz |
|---|---|---|
| <https://ffmpeg.org/security.html> | 9.0-CVE-Fixes gelistet (u. a. CVE-2026-8461, -30997/98/99, -70629/31); 9.1 ist der aktuelle Stand | Verwendetes ffmpeg/ffprobe **9.1-full_build (gyan.dev)**; externe Aktualisierung bleibt Aufgabe des Nutzers |
| <https://kodi.wiki/view/Subtitles> | Forced-Flag wird seit Kodi 13 respektiert, auch bei ausgeschalteten Untertiteln; bei mehreren Forced-Spuren wird die Standardsprache gewählt | Bestätigt die MP4-`disposition:forced`-Strategie; Wiedergabe praktisch nicht geprüft |
| <https://ffmpeg.org/doxygen/trunk/pgssubdec_8c_source.html> | Forced-Bit `0x40` je Composition Object; `forced_subs_only` filtert nur die Palette | Grundlage der konservativen Forced-Abfrage (FIX-035) |
| ISO/IEC 14496-12 (MP4) | Track-Disposition im Container | `forced`/`default` werden korrekt geschrieben (frühere ffprobe-Nachweise) |

## 9. Nicht prüfbare Bereiche und Unsicherheiten

- Kodi-Wiedergabe (keine Testumgebung); die Wiki-Aussage ist eine Quelle, kein Praxistest.
- Netzwerkdateien/Netzabbruch und voller Datenträger (nicht ohne Eingriff reproduzierbar).
- HDR-Metadaten (kein Material).
- Parallele Programm-Instanzen (nur Codeanalyse; Restrisiko bei gleichzeitigem Schreiben derselben MP4).
- V02/V03 (AUD2-004/005) sind Codebefunde; die praktische Reproduktion wurde nicht erzwungen.
- CVE-Bewertung: Aggregat der Herstellerseite, keine eigene Schwachstellenanalyse.

## 10. Empfohlene Reihenfolge der Behebung

1. **AUD2-002** (P2) — Duplikatprüfung vor `Enqueue`; verhindert Doppelarbeit und falsche Fehlerzählung.
2. **AUD2-001** (P2) — Temp-Löschung nach Abbruch unabhängig von `_laufId`.
3. **AUD2-003** (P2) — Prüfbefund als sichtbaren Hinweis setzen (ohne Blockade).
4. **AUD2-004** (P2) — `StarteNaechsten` bei offener Forced-Abfrage sperren.
5. **AUD2-005** (P2) — `SpurenWaehlen` während des Einlesens sperren.
6. **AUD2-006/007/008** (P3) — Prüf-Erwartung bei Konvertierung, Extraktion über Temp+`-n`, Schließen nach Abbruch.
7. **AUD2-009/010/011** (P3) — Doku-Abgleich, toten Code entfernen, Watchdog für Remux.
8. **AUD2-012/013/014** (P4) — Härtungen und Wartbarkeit.

## 11. Nachweise
- Testskripte (außerhalb des Repos): `%LOCALAPPDATA%\mkv2mp4-audit\audit002.ps1`, `aud2ut.ps1`, `aud2dup.ps1`, `aud2dup2.ps1`.
- Testdaten: `%TEMP%\opencode\audit002\medien\` (synthetisch, nicht im Repo).
- Logs: `%TEMP%\audit002\log\mkv2mp4_2026-12-04_14-58-*.log`, `…_15-00-22.log`, `…_15-01-10.log`.
- Kontrollbuild: `%TEMP%\audit002\mkv2mp4_audit002.exe`.
- Der 605-MB-Temp-Rest wurde nach der Dokumentation entfernt (Nachweis: Dateiname, Größe und Zeitstempel oben).

## 12. Nachtrag FIX-036 (2026-12-04)

Behebungsstand nach Version 3.50 (Details in `MKV-MP4-FIX-036.md`):

| Befund | Status | Kurzbeleg |
|---|---|---|
| AUD2-001 Temp-Rest | behoben | Temp an den Task gebunden, Löschung unabhängig von `_laufId`; Abbruch-Test: 0 Reste |
| AUD2-002 Doppel-Queue | behoben | `Einreihen()` mit Duplikatschutz; 12er-Stapel: 12×1 Start, 0 Fehler |
| AUD2-003 Fertig trotz Prüfabweichung | behoben | Prüf-Warnung am Job und in der Abschlussmeldung; Überschreiben wird bei Befund verweigert |
| AUD2-004 doppelter Forced-Dialog | behoben | `StarteNaechsten` prüft `_forcedFrageOffen` |
| AUD2-005 Direktstart beim Einlesen | behoben | `SpurenWaehlen` prüft `_einleseLaeuft` |
| AUD2-006 Codec-Fehler bei Konvertierung | behoben | Prüfung erwartet `mov_text`; Dauer nur Video/Ton; keine Warnung bei Forced-SRT |
| AUD2-007 UT-Extraktion TOCTOU | behoben | eigene Temp + `File.Move` ohne Überschreiben; vorhandene Datei blieb unverändert |
| AUD2-008 zwei Klicks beim Schließen | behoben | `Close()` nach Abbruch; WM_CLOSE-Test: Prozess endet |
| AUD2-009 Doku-Widersprüche | behoben | README/AGENTS/HANDOVER/AGENT_STATUS aktualisiert, Pfade anonymisiert |
| AUD2-010 toter `Aufraeumen(Job)` | behoben | Methode entfernt |
| AUD2-011 unbegrenzte Wartezeit | behoben | Inaktivitäts-Watchdog 10 min / Untertitel 15 min; Hänger-Test (Testbuild 5 s) |
| AUD2-012 `Helfer.Q` | behoben | Backslashes vor Quotes verdoppelt |
| AUD2-013 Protokoll-Race | behoben | `GespeichertBis` nur um geschriebene Zeilen |
| AUD2-014 Wartbarkeit | dokumentiert | bewusst nicht umgebaut (keine Architekturänderung nur wegen Zeilenzahl) |

**AUD2-015 — P2 — Forced-Abfrage nur für Bildformate** (Restbefund aus der unabhängigen Prüfung):
Inkompatible **nicht bildbasierte** Forced-Formate lösten keine Abfrage aus. Behoben: Die Bedingung
umfasst jetzt jede inkompatible Spur mit Forced-Flag oder Verdacht; bildbasierte Spuren ohne Flag
bleiben konservativ. Nachweis: Code + unveränderte PGS-Abfragen; ein praktischer Test mit einem
fremden Text-Codec war nicht erzeugbar, weil der Matroska-Muxer z. B. `sami` nicht annimmt.

## 13. Risikoeinstufung (Review Agent A, 2026-12-04)

Die Einstufung aus dem Audit (Spalte „ursprünglich“) und die Bewertung von Agent A (Spalte
„Review“) werden getrennt geführt. „P0-Risiko“ bezeichnet die Bewertung des **potenziellen**
Schadens, nicht einen reproduzierten Datenverlust.

| ID | Ursprünglich | Review | Behebungsstand |
|---|---|---|---|
| AUD2-007 (UT-Extraktion, TOCTOU) | P3 | **P0-Risiko** | in v3.50 behoben (eigene Temp, `File.Move` ohne Überschreiben); kein Datenverlust reproduziert |
| AUD2-002 (Doppel-Queue) | P2 | **P1** | in v3.50 behoben |
| AUD2-003 (Prüfabweichung als Fertig) | P2 | **P1** | in v3.50 behoben |
| AUD2-005 (Direktstart beim Einlesen) | P2 | **P1** | in v3.50 behoben |
| AUD2-001 (Temp-Rest) | P2 | **P2** | in v3.50 behoben |
| AUD2-004 (doppelter Forced-Dialog) | P2 | **P2** | in v3.50 behoben |
| AUD2-006 (Codec-Warnung) | P3 | **P2** | in v3.50 behoben |
| AUD2-011 (Wartezeiten) | P3 | **P2** | in v3.50 behoben; FIX-037 härter Prozessende/Auswertung |
| AUD2-013 (Protokoll-Race) | P4 | **P2** | in v3.50 behoben |
| AUD2-015 (Forced-Rest) | P2 | **P2** | in v3.50 behoben |
| AUD2-008 (zwei Klicks) | P3 | **P3** | in v3.50 behoben |
| AUD2-009 (Doku) | P3 | **P3** | in v3.50 behoben |
| AUD2-010 (toter Code) | P3 | **P3** | in v3.50 behoben |
| AUD2-012 (`Helfer.Q`) | P4 | **P4** | in v3.50 behoben |
| AUD2-014 (Wartbarkeit) | P4 | **P4** | dokumentiert, kein Umbau |

**FIX-037 (v3.51):** Lauf-ID bei der Auftragsübergabe gebunden, task-eigene Temp im `finally`
bereinigt, `PruefWarnung` je Vorgang zurückgesetzt, Prozessende/stderr-Auswertung mit Limits,
Untertitel-Extraktion auf Fortschritts-/Inaktivitätsüberwachung umgestellt. Der P0-Risikofall
AUD2-007 wurde bereits in v3.50 behoben; die Dokumentation wurde nicht als Datenverlustnachweis
ausgegeben.
**FIX-038 (v3.52):** Task-Gültigkeit wird vor der ersten Analyse geprüft; Prozessstart und
Registrierung liegen im selben Lock wie der Abbruch. Die Überschreibfreigabe gilt nur für die vor
der Abfrage erfassten Zieldateien; während der Abfrage neu entstandene oder veränderte MP4s bleiben
ohne erneute Freigabe unverändert.
**FIX-039 (v3.53):** Laufwechsel und Änderungen gemeinsamer Job-Daten sind über `_laufLock`
serialisiert; Prozessstart bleibt unter `_prozessLock`, die Bereitstellung läuft unter `_laufLock`.
Die Überschreibfreigabe ist über `UeberschreibLauf` an den Lauf gebunden und wird bei jedem neuen
Lauf (auch Spurauswahl-Direktstart) zurückgesetzt.
**FIX-040 (v3.54):** Ein `LaufKontext` bündelt Prozesse, Abbruchflag und Tasks; alle FFmpeg-/
FFprobe-Starts laufen über den Kontext. Abbruch wartet asynchron auf das Task-Ende, Neustart und
Programmende erst nach der Bereinigung. Die Überschreibfreigabe (FIX-039) bleibt unverändert.
**FIX-041 (v3.55):** Task-Anmeldung vor `Task.Run`, Abmeldung erst nach Temp-/Prozess-Bereinigung;
`AbbruchWarten` wartet ohne Erfolgs-Limit bis `IstBeendet`; Mehrfachabbruch und regulärer Abschluss
während des Abbruchs sind gesperrt.

**FIX-042 (v3.56):** Beschädigte TS-Quellen mit später erkannten AAC-Parametern und schadhaften
Paketen: `StarteFfmpeg` analysiert länger (`-analyzeduration 30M -probesize 20M`) und verwirft
schadhafte Pakete (`-fflags +discardcorrupt`); weiterhin `-c copy`.

**FIX-043 (v3.57):** Die Dauerprüfung wertet nur eine kürzere Zieldauer als Verlust; eine längere
Zieldauer (Zeitstempelsprünge der Quelle) wird als INFO protokolliert. Paketprüfung bleibt.

**FIX-044 (v3.58):** Eine vorzeitig beendete Quellpaketzählung (ffprobe Exitcode 0 mit
`max resync size reached`) wird als unvollständige Prüfung erkannt und ausgewiesen; sie blockiert
das Ersetzen nicht. Nachgewiesene Abweichungen behalten den Überschreibschutz.

**FIX-045 (v3.59):** Die Zieldatei wird auch bei unvollständiger Quellpaketzählung vollständig
gezählt. Paketanzahlen werden nur bei zwei vollständigen Zählungen verglichen; eine fehlgeschlagene
Zielprüfung behält den Integritätsschutz, ein Benutzerabbruch bleibt ein Abbruch.