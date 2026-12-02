# mkv2mp4 — Auditbericht AUDIT-001

Datum: 2026-12-02 · Version 3.43 · Ausgangscommit `2856f19f0755eac98e6ad0f15f493af853a5ba41`
Prüfer: Agent · Prüfart: Quellcode-, Dokumentations- und praktische Prüfung (risikoorientiert)

## 1. Umfang und Methode

| | |
|---|---|
| Untersucht | `src/WpfMain.cs` (4.107 Zeilen, 278 Methoden), `src/VersionInfo.cs` (generiert), `src/app.manifest` (24), `build.ps1` (57), `tools/make-icon.ps1` (96) |
| Ausgeschlossen | `legacy/*` (1.426 Zeilen, WinForms/PowerShell) — nicht Teil von `build.ps1` |
| Dokumentation | `AGENTS.md`, `README.md`, `AGENT_STATUS.md`, `HANDOVER.md`, `RELEASE_NOTES.md` |
| Praktisch | UI-Automation auf separatem Windows-Desktop, isolierte Testdaten in `%TEMP%`, Netzwerkdateien auf `Z:\VU_avi` (nur lesend) |
| Nicht verändert | Quellcode, Version, EXE, Nutzerdateien; keine Commits außer der Auditdokumentation |

## 2. Ergebnisse im Überblick

Alle zehn Bereiche bearbeitet (45 Prüfpunkte: 24 bestanden, 13 mit Befund, 7 teilweise, 1 nicht prüfbar). 8 eigenständige Befunde: **1 × P0**, **4 × P2**, **3 × P3**.
**1 × P0** (AUD-001: Datenverlust beim Überschreiben) — in v3.44/v3.45 behoben; kein akutes Sicherheitsrisiko.

## 3. Befundregister

### MKV-AUD-001 — P0 (hochgestuft) — Datenverlust beim Überschreiben (bestätigt, in v3.44 behoben)
**Datei/Methode:** `src/WpfMain.cs` — `StarteFfmpeg` (Z. 2874–2879, `-y` schreibt direkt auf
`j.Ziel`), `Aufraeumen(Job)` (Z. 2421, `File.Delete(j.Ziel)`), Aufruf im `catch` der
Konvertierung (Z. 2130 ff.).
**Ursache:** Bei bestätigtem Überschreiben schreibt ffmpeg direkt in die vorhandene MP4. Bricht
der Lauf ab (Abbruch, Fehler, Prozessende), löscht `Aufraeumen` das Ziel — die vorher gültige
MP4 ist damit endgültig verloren.
**Nachweis:** Vorhandene MP4 (116.421 B) + 100-MB-MKV, Start mit `-ueberschreiben`, Abbruch nach
250 ms → MP4 **nicht mehr vorhanden** (Skript `aud04.ps1` im Testordner, s. Abschnitt 10).
**Auswirkung:** Datenverlust bei Abbruch eines Überschreibvorgangs. **Behoben in v3.44** (temporäre Ausgabe, atomarer Ersatz, Nachweise in FIX-030).
**Korrektur:** In temporäre Datei im Zielordner schreiben (`<ziel>.part`), nach erfolgreicher
Prüfung atomar ersetzen (`File.Replace`/`Move`); bei Abbruch nur die `.part` entfernen.

### MKV-AUD-002 — P2 — ffprobe-Aufrufe ohne Timeout (bestätigt)
**Datei/Methode:** `Helfer.Run` (Z. 726, `WaitForExit()` ohne Grenze), genutzt von `Probe`
(Z. 2432), `DauerErmitteln`, `SpurDauer`, `DateiInfo`/`ZaehlePakete`.
**Ursache:** Ein hängendes Netzlaufwerk oder ein blockierter ffprobe-Prozess hält den Aufruf
unbegrenzt; es gibt keinen Abbruchpfad.
**Auswirkung:** Einlesen/Prüfung können dauerhaft hängen (UI blockiert, siehe MKV-AUD-003).
**Korrektur:** `WaitForExit(Timeout)` + `Kill`, Fehlertext in die Diagnose; Timeout an die
Dateigröße/Netzwerkart koppeln.

### MKV-AUD-003 — P2 — Einlesen blockiert die Oberfläche (bestätigt)
**Datei/Methode:** `MainWindow` — `_btnNeu.Click` → `Einlesen(true)` (synchron im UI-Thread);
Z. 1540 ff. (Einlese-Schleife inkl. `ErzeugeJob`/`Analysiere` je Datei).
**Nachweis:** 198 Dateien auf `Z:`; Log zeigt Einlesen von 07:19:27 bis 07:20:05 (~38 s), in
dieser Zeit reagiert das Fenster nicht auf Eingaben.
**Auswirkung:** Bei großen Stapeln/Netzwerk wirkt das Programm „eingefroren".
**Korrektur:** Einlesen in `Task.Run`, Fortschritt („x von y") über `Dispatcher`, Abbruch über
`CancellationToken`.

### MKV-AUD-004 — P2 — Diagnosedateien ohne Aufbewahrungsgrenze (bestätigt)
**Datei/Methode:** `Protokoll.Aufraeumen` (Z. 4242) löscht nur `mkv2mp4_*.log`;
`Protokoll.SpeichereFfmpegAusgabe` (Z. ~3860) legt `ffmpeg_*.txt` ohne Rotation ab.
**Nachweis:** 18 Dateien in `1Ausgabe\log`, keine Löschlogik.
**Auswirkung:** Unbegrenztes Wachstum des `log\`-Ordners (Portable-Regel: begrenzte Ablage).
**Korrektur:** Dieselbe Grenze (z. B. 20 Dateien / 5 MB) auf `ffmpeg_*.txt` anwenden.

### MKV-AUD-005 — P3 — Totes Feld (bestätigt)
**Datei/Methode:** `Job.AudioFehler` (Z. 528) wird seit v3.41 weder gesetzt noch gelesen.
**Korrektur:** Feld entfernen oder für den Tooltip-Hinweis wieder nutzen.

### MKV-AUD-006 — P3 — README beschreibt überholten Fortschritt (bestätigt)
**Datei:** `README.md` Z. 75–76 (EN 230): „70–100 % Zielprüfung … 100 % und ‚Fertig' im selben
Schritt". Seit v3.41 blockiert die Prüfung nicht mehr, seit v3.42 steht der Balken nach dem Lauf
auf 0 %.
**Korrektur:** Abschnitt an das aktuelle Verhalten anpassen.

### MKV-AUD-007 — P3 — Status „Bereit" statt „Nichts zu tun" (bestätigt)
**Datei/Methode:** `Starten` (Z. 2030 ff.) entfernt vorhandene MP4 sofort (v3.43); bleiben keine
Jobs übrig, wird kein Lauf gestartet, die Statuszeile bleibt „Bereit".
**Nachweis:** 3 Dateien, alle „Vorhanden" → nach Start 0 Zeilen, Status „Bereit", 0 %.
**Korrektur:** Nach dem Entfernen bei `_jobs.Count == 0` `Texte.NichtsZuTun` setzen.

### MKV-AUD-008 — P2 — Audio-Prüfung startet bis zu 6 Prozesse je Datei (bestätigt, Last nicht gemessen)
**Datei/Methode:** `PruefeAudio` (Z. 2620 ff.) ruft je Stichprobe `AudioStichprobe(mux)` und
`AudioStichprobe(decode)` auf → 3 Mux- + 3 Decode-Prozesse je Datei (bei 198 Dateien ≈ 1.188
Prozessstarts, 2 parallel).
**Auswirkung:** Prozess- und IO-Last bei großen Stapeln; Zeitlimit 5 s greift, die Zahl der Starts
bleibt aber hoch.
**Korrektur:** Decode-Stichprobe nur bei Bedarf (z. B. wenn der Mux-Test auffällig war) oder beide
Prüfungen in einem ffmpeg-Lauf mit `-f null` und `-bsf` kombinieren.

## 4. Bestätigte Stärken

- **Kein Neukodieren:** ausschließlich `-c copy`; Spur-/Codec-Prüfung vor dem Lauf.
- **Fehlerdiagnose (FIX-028):** stderr wird ausgewertet, Exitcode dez/hex/AVERROR, Originalmeldungen,
  vollständige Ausgabe als Datei; Tooltip und Laufschrift.
- **Prüfungen blockieren nicht** (Nutzerentscheidung v3.41): der Remux entscheidet.
- **Keine Shell:** `UseShellExecute=false`, `-nostdin`, Pfad-Quoting (`Helfer.Q`).
- **Portable:** `ProgrammOrdner()` = EXE-Verzeichnis, Logs in `log\`, keine AppData/Registry.
- **Prozesshygiene:** eigene Prozesslisten, `finally`-Freigabe, Abbruch beendet eigene Prozesse.
- **UI-Zustände:** 0 % nach Lauf, übersprungene Zeilen verschwinden sofort (v3.43), Fortschritt
  monoton.

## 5. Performance (gemessen)

| Vorgang | Wert |
|---|---|
| Programmstart | ~0,3 s (Log 11:26:17 → erste Datei 11:26:42 bei 198 Dateien) |
| Einlesen 198 Dateien (`Z:`) | ~38 s (UI blockiert, MKV-AUD-003) |
| Lauf 198 Dateien | 174 s (2 umgewandelt, 2 Fehler, 194 übersprungen) |
| Audio-Prüfung 60-s-MKV | 122–350 ms |
| Audio-Prüfung 4K/127 MB | 289 ms (3 Stichproben) |
| Remux 1,4 GB lokal | 8 s |
| Integritätsprüfung 1,4 GB | 3,7 s |
| Speicher | 229 MB WorkingSet bei 198 Dateien |

## 6. Duplikations-Audit

`jscpd 5.4.3`, min-lines 4, min-tokens 60, C#/PowerShell: **0 Klone**.

## 7. Online-Recherche (Abruf 2026-12-02)

| Quelle | Erkenntnis | Relevanz |
|---|---|---|
| https://ffmpeg.org/security.html | Umfangreiche CVE-Historie je Release; 9.1 ist aktuell, ältere Builds patchen nicht automatisch | Bestätigt: verwendetes ffmpeg/ffprobe **9.1-full_build (gyan.dev)**; externe Aktualisierung nötig |
| https://cheatsheetseries.owasp.org/cheatsheets/Secure_Code_Review_Cheat_Sheet.html | Methodik: Eingaben, Prozessaufrufe, Fehlerbehandlung, Ressourcen | Prüfraster für A04/A05/A08 |
| https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.processstartinfo.redirectstandarderror | stderr-Pipe muss parallel gelesen werden, sonst Deadlock | Bestätigt korrekte Umsetzung in `StarteFfmpeg` (ReadToEndAsync) und die Timeout-Lücke in `Helfer.Run` |
| https://learn.microsoft.com/en-us/windows/win32/fileio/reparse-points | Reparse-Points können auf Netzwerkziele zeigen | Bestätigt die vorsorgliche Übersprung-Regel der Audio-Prüfung |

## 8. Nicht durchführbare Prüfungen

- Externer USB-Datenträger (kein Gerät verfügbar).
- Voller Datenträger und Netzabbruch während einer Konvertierung (nicht ohne Eingriff in die
  Umgebung reproduzierbar).
- HDR-Metadaten (kein HDR-Material).
- Skalierung 125 %/150 % (nur 100 %/175 % beobachtet).
- Parallele Programm-Instanzen / Race Conditions (nicht praktisch geprüft).
- Automatisierte Unit-Tests: im Projekt nicht vorhanden.

## 9. Empfohlene Reihenfolge späterer Korrekturen

1. **MKV-AUD-001** (P1) — Überschreiben über temporäre Datei, atomarer Ersatz.
2. **MKV-AUD-002** (P2) — Timeouts für ffprobe-Aufrufe.
3. **MKV-AUD-003** (P2) — Einlesen asynchron, Oberfläche bedienbar.
4. **MKV-AUD-008** (P2) — Prozesszahl der Audio-Prüfung reduzieren.
5. **MKV-AUD-004** (P2) — Aufbewahrung für `ffmpeg_*.txt`.
6. **MKV-AUD-006/007/005** (P3) — Doku, Statusmeldung, totes Feld.

## 10. Nachweise

- `C:\Users\lolo\AppData\Local\mkv2mp4-audit\aud04.ps1` — Überschreiben + Abbruch (MP4-Verlust). Die Skripte liegen bewusst außerhalb des Repos (keine lokalen Pfade im Repo).
- `C:\Users\lolo\AppData\Local\mkv2mp4-audit\` — UI-Testskripte (a29, v340, a39, a43, fix028*).
- Logs: `1Ausgabe\log\mkv2mp4_2026-12-02_07-23-04.log` (198 Dateien, 2 Fehler),
  `…_11-27-03.log` (Regression v3.43).
