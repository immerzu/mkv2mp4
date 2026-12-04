# mkv2mp4 — Arbeitscheckliste FIX-037

Ausgangscommit `cbc4cbe5fecfaaa3f5f8e88676c933bb7aa90ff3` · Version 3.51 · 2026-12-04

## A01 — Abbruch- und Task-Sicherheit

| Punkt | Status | Beleg |
|---|---|---|
| Lauf-ID bei der Auftragsübergabe erfassen und übergeben | erledigt | `StarteNaechsten` liest `int lauf = _laufId` und ruft `Arbeite(aktuell, lauf)`; `Arbeite` liest die ID nicht mehr selbst. |
| Veraltete Tasks keinem neuen Lauf zuordnen | erledigt | Alle Status-/Zähleränderungen im `finally` nur bei `lauf == _laufId`; die ID stammt aus der Übergabe. |
| Prozessstarts nach Abbruch verhindern | erledigt | Prüfung `if (_abbrechen \|\| lauf != _laufId)` direkt nach dem Temp-Setzen, vor `StarteFfmpeg`. |
| Task-eigene Temp bei Ausnahmen/geänderter ID bereinigen | erledigt | `TempLoeschen(temp)` im `finally` von `Arbeite`, unabhängig von `_laufId`; ebenso im catch-Pfad. |
| Bereinigung unabhängig von `j.Temp` | erledigt | Lokale Variable `temp` (PID+GUID); `j.Temp` ist nur noch Anzeige-/Abbruchhilfe. |
| Alte Tasks verändern keine Zustände/Dateien/Zähler | erledigt | Nur die eigene Temp wird gelöscht; `j.Status`, `_anzahl*`, `_jobs.Remove` nur bei aktueller Lauf-ID. |
| Programmende schließt Bereinigung ab | erledigt | `Abbrechen` beendet Prozesse, löscht Temp der aktiven Jobs; WM_CLOSE-Test: Prozess endet, 0 Temp. |

**Nachweis:** `gross.mkv` (302,7 MB): Start, Abbruch nach 100 ms, sofortiger Neustart → „Abgebrochen … unvollständige Ausgabe entfernt“, danach ein Start, MP4 302,7 MB, 0 Temp, Quelle SHA-256 unverändert. Vorhandene MP4 + Abbruch: MP4 SHA-256 identisch, 0 Temp. WM_CLOSE während des Laufs: Prozess beendet, 0 Temp.

## A02 — Veraltete Integritätswarnungen

| Punkt | Status | Beleg |
|---|---|---|
| `PruefWarnung` vor jedem Vorgang zurücksetzen | erledigt | `Arbeite` setzt `j.PruefWarnung = null` nach dem Temp-Setzen; `Starten` setzt sie im Reset-Block. |
| Alle Startwege | erledigt | Jeder Start läuft über `Arbeite`; der Stapel-/Spurauswahl-/Nachzüglerpfad ist damit abgedeckt. |
| Nur aktuelle Prüfergebnisse anzeigen/zählen | erledigt | `_anzahlMitWarnung` wird im `finally` nur bei Fertig und nicht-leerer Warnung erhöht; Reset verhindert Altlasten. |
| Schutz vorhandener MP4 erhalten | erledigt | Überschreibschutz bleibt; zusätzlich erhalten Fehler-Jobs mit vorhandener MP4 die Freigabe für einen erneuten Lauf. |

**Nachweis:** `warn.mkv` (gekürzt) + vorhandene `warn.mp4`: 1. Lauf Prüfabweichung → Fehler, MP4 unverändert. Quelle durch `komplett.mkv` ersetzt, 2. Start → erfolgreich (7,27 MB), Log ohne „Dauer weicht“/„Pruefwarnung“. Ohne den Zusatzfix scheiterte der 2. Lauf an „Zieldatei zwischenzeitlich erstellt“.

## A03 — Prozessüberwachung

| Punkt | Status | Beleg |
|---|---|---|
| Wartezeiten bei Prozessende/Auswertung | erledigt | `StarteFfmpeg`: `WaitForExit(5000)` + `fehlerTask.Wait(2000)`; `ExtrahiereUntertitel`: gleiches Muster. |
| Abbruch/Timeout bei blockierten Kanälen | erledigt | `ProzessBaumBeenden` bei Timeout; Watchdog beendet den Prozess, die Leseschleife endet. |
| Inaktivitäts-Watchdog erhalten | erledigt | Remux-Watchdog unverändert (10 min ohne Fortschritt). |
| UT-Extraktion nicht allein wegen Gesamtlaufzeit | erledigt | Extraktion nutzt `-progress pipe:1` und einen Inaktivitäts-Watchdog (10 min) statt eines 15-min-Gesamtlimits. |
| Keine pauschale Verkürzung | erledigt | Limits 10 min (Release); Testbuild nur mit `/define:AUDIT_FAST` (5 s). |

**Nachweise:** UT-Hänger (Testbuild 5 s, Proxy mit hängendem `-f srt`): Remux 0,2 s, jede Extraktion nach 5 s „Keine Fortschrittsmeldung seit 5 s“, keine UT-Datei, vorhandene `komplett.deu.srt` unverändert. Remux-Hänger: Fehler, keine MP4, 0 Temp, keine Prozesse.

## A04 — Auditdokumentation

| Punkt | Status | Beleg |
|---|---|---|
| Priorisierung von Agent A übernehmen | erledigt | `MKV-MP4-AUDIT-002.md`, Abschnitt 13: AUD2-007 = P0-Risiko; 002/003/005 = P1; 001/004/006/011/013/015 = P2; 008/009/010 = P3; 012/014 = P4. |
| Ursprüngliche Einstufung und Behebungsstand getrennt | erledigt | Tabelle mit „Ursprünglich / Review / Behebungsstand“; P0-Risiko ausdrücklich als potenzieller Schaden, nicht als reproduzierter Datenverlust. |

## Abschlusscheckliste

- [x] Vier Arbeitsbereiche vollständig bearbeitet.
- [x] Korrekturen im endgültigen Quellcode überprüft.
- [x] Gezielte Regressionstests durchgeführt.
- [x] Reguläres Remuxing und Forced-Text weiterhin funktionsfähig (`forced=1`).
- [x] Auditdokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Duplikations-Audit: `jscpd` meldet **0 Klone**.
- [x] Version 3.51 gebaut (733.696 B, 3.51.0.0).
- [x] Nummerierte EXE in `1Ausgabe\` (`mkv2mp4_v3.51.exe`).
- [x] Ältere EXEs unverändert (3.46–3.50).
- [x] Commit und Push auf `main` (Abschlussbericht).
- [x] HEAD = origin/main (nach dem Push geprüft).
