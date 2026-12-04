# mkv2mp4 — Bericht FIX-037 (Restkorrekturen aus FIX-036)

Datum: 2026-12-04 · Version 3.51 · Ausgangscommit `cbc4cbe5fecfaaa3f5f8e88676c933bb7aa90ff3`

## A01 — Abbruch- und Task-Sicherheit

**Korrekturen:**
- `StarteNaechsten` liest `int lauf = _laufId` **vor** `Task.Run` und übergibt sie an
  `Arbeite(j, lauf)`; `Arbeite` liest die Lauf-ID nicht mehr selbst (kein Race zwischen
  Task-Start und Abbruch/Neustart).
- Alle Status-, Zähler- und Listenänderungen im `finally` bleiben an `lauf == _laufId` gebunden;
  ein alter Task kann den neuen Lauf nicht mehr „übernehmen“.
- Task-eigene Temp (`temp`, PID+GUID) wird im `finally` **immer** gelöscht, unabhängig von der
  Lauf-ID und von `j.Temp`; das gilt auch für Ausnahmen.
- Vor `StarteFfmpeg` wird `_abbrechen`/Lauf-ID erneut geprüft; nach Abbruch startet kein Prozess.
- `Abbrechen` beendet die Prozesse, löscht die Temp der aktiven Jobs; `OnClosing` schließt nach
  dem Abbruch ohne zweiten Klick.

**Nachweise:**
- `gross.mkv` (302,7 MB): Start, Abbruch nach 100 ms, sofortiger Neustart. Log: „Abgebrochen …
  unvollständige Ausgabe entfernt“, danach genau **ein** Start; MP4 302,7 MB, **0 Temp-Reste**,
  Quelle SHA-256 unverändert.
- Vorhandene MP4 + Abbruch (302,7 MB): MP4 SHA-256 identisch (`B17CF87B…`), 0 Temp-Reste.
- WM_CLOSE während des Laufs: Prozess beendet, 0 Temp-Reste.

## A02 — Veraltete Integritätswarnungen

**Korrekturen:**
- `Job.PruefWarnung` wird in `Arbeite` nach dem Temp-Setzen und in `Starten` im Reset-Block
  zurückgesetzt. Jeder Startweg läuft über `Arbeite`; nur das aktuelle Prüfergebnis wird
  angezeigt und über `_anzahlMitWarnung` gezählt.
- **Zusätzlicher Fund aus dem Test:** Ein Fehler-Job mit vorhandener MP4 erhielt keine
  Überschreibfreigabe (die Freigabe war an Status `Vorhanden` gebunden). Der erneute Lauf scheiterte
  an „Zieldatei zwischenzeitlich erstellt“. Behoben: Die Freigabe wird für **jedes** Ziel mit
  vorhandener MP4 gesetzt, wenn der Benutzer „überschreiben“ bestätigt; der Schutz über
  Größe/mtime bleibt.

**Nachweis:** `warn.mkv` (gekürzt, 40,023 s gemeldet) + vorhandene `warn.mp4` (1,08 s):
1. Lauf → Prüfabweichung, Fehler, MP4 unverändert. Quelle durch `komplett.mkv` ersetzt, 2. Start →
   erfolgreich (7,27 MB), **keine** „Dauer weicht“-/„Pruefwarnung“-Zeile im Log. Der Schutz
   vorhandener MP4 bei Abweichung bleibt (1. Lauf).

## A03 — Prozessüberwachung

**Korrekturen:**
- `StarteFfmpeg`: `WaitForExit(5000)` statt unbegrenzt; `fehlerTask.Wait(2000)` statt `.Result`;
  bei Timeout wird der eigene Prozessbaum beendet und der Hänger als Fehler gemeldet. Der
  Inaktivitäts-Watchdog (10 min ohne Fortschritt) bleibt.
- `ExtrahiereUntertitel`: nutzt jetzt `-progress pipe:1 -nostats` und einen **Inaktivitäts-Watchdog**
  (10 min) statt des bisherigen 15-min-Gesamtlimits; Prozessende/Auswertung ebenfalls mit
  5 s/2 s begrenzt. Legitime lange Extraktionen melden Fortschritt und werden nicht allein wegen
  der Laufzeit abgebrochen.
- Testbuild mit `/define:AUDIT_FAST` (5 s) für die Hänger-Tests; Release bleibt 10 min.

**Nachweise:**
- UT-Hänger (Proxy mit hängendem `-f srt`, Testbuild 5 s): Remux 0,2 s; jede Extraktion nach 5 s
  „Keine Fortschrittsmeldung seit 5 s“, keine UT-Datei, vorhandene `komplett.deu.srt` unverändert.
- Remux-Hänger (Sleep-Attrappe, Testbuild 5 s): Fehler nach dem Watchdog, keine MP4, 0 Temp-Reste,
  keine Prozesse.

## A04 — Auditdokumentation

`MKV-MP4-AUDIT-002.md`, Abschnitt 13, führt die Einstufung von Agent A getrennt von der
ursprünglichen Audit-Einstufung:

| ID | Ursprünglich | Review | Stand |
|---|---|---|---|
| AUD2-007 | P3 | **P0-Risiko** | in v3.50 behoben; **kein** reproduzierter Datenverlust |
| AUD2-002, 003, 005 | P2 | **P1** | in v3.50 behoben |
| AUD2-001, 004, 006, 011, 013, 015 | P2/P3/P4 | **P2** | in v3.50 behoben; 011 in v3.51 gehärtet |
| AUD2-008, 009, 010 | P3 | **P3** | in v3.50 behoben |
| AUD2-012, 014 | P4 | **P4** | 012 behoben, 014 dokumentiert |

## Build und Audit

| | |
|---|---|
| Build | `build.ps1`, 3.51.0.0; ältere EXEs 3.46–3.50 unverändert |
| EXE | `1Ausgabe\mkv2mp4_v3.51.exe` · 733.696 B |
| SHA-256 | `F0D139ED46F8059D949A6B047189F191D563BAD313052C363BA990FC48216646` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: **0 Klone** |
| Regression | Multi-Spur/Kapitel/Forced ohne Codec-Warnung; beschädigte Quelle mit sichtbarer Warnung; Forced-SRT `forced=1`; 12er-Stapel 12×1 Start |

## Verbleibende Einschränkungen

- Der UT-Inaktivitäts-Watchdog ist mit dem 5-s-Testbuild belegt, nicht mit dem 10-min-Release-Limit.
- Kodi-Wiedergabe und Netzwerkdateien bleiben offene praktische Prüfungen.
- `src/WpfMain.cs` bleibt eine Datei (AUD2-014, bewusst).
