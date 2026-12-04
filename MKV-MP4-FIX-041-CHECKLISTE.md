# mkv2mp4 — Arbeitscheckliste FIX-041

Ausgangscommit `946b8c72ba80fada87bac30de8d3edebcc84123d` · Version 3.55 · 2026-12-04

## A01 — Task-Registrierung

| Punkt | Status | Beleg / Fundstelle |
|---|---|---|
| Task vor `Task.Run` verbindlich registrieren | erledigt | `StarteNaechsten` Z. 2529: `kontext.TaskAnmelden()` vor `Task.Run`; `TaskAbmelden` bei Übergabefehler Z. 2536. |
| Noch nicht gestartete Tasks beim Abbruch berücksichtigen | erledigt | Der Kontext zählt den Task vor dem Start; `WartenAufEnde` wartet auf ihn (S1: Status nach 1 s „Abbruch läuft“, Start-Klick ohne Wirkung). |
| Registrierung/Abmeldung genau einmal | erledigt | Anmeldung nur in `StarteNaechsten`; Abmeldung im `finally` von `Arbeite` (Z. 2772) oder im Übergabe-catch. |
| Fehler bei Übergabe/vorzeitige Returns/Ausnahmen | erledigt | Anmeldung vor `Task.Run`; `Arbeite` umschließt auch die frühe Prüfung mit `try/finally`; catch meldet bei Startfehler ab. |

## A02 — Reihenfolge der Bereinigung

| Punkt | Status | Beleg |
|---|---|---|
| Task erst nach Prozess-/Temp-Bereinigung abmelden | erledigt | `finally` Z. 2619/2772: erst `TempLoeschen(temp)`, dann `Dispatcher.BeginInvoke`, zuletzt `TaskAbmelden`. |
| Keine vorzeitige Signalisierung | erledigt | `AbbruchWarten` prüft `IstBeendet`; `AbbruchAbschliessen` schließt nur bei beendetem Kontext ab. |
| Fehlgeschlagene Bereinigungen melden | erledigt | `TempLoeschen` protokolliert Fehler mit Pfad und Meldung. |
| Keine Dispatcher-Deadlocks | erledigt | `BeginInvoke` statt `Invoke` für UI-Arbeit im Task-Ende; keine UI-Datei-I/O im Abbruch. |

## A03 — Abbruchabschluss und Programmende

| Punkt | Status | Beleg |
|---|---|---|
| Abgelaufenes Wartezeitlimit nicht als Erfolg | erledigt | `AbbruchWarten` Z. 4495: 5-s-Intervalle, danach erneut warten; kein `fertig=false` mehr. |
| Neustart/Programmende erst nach Bereinigung | erledigt | `_laeuft` bleibt bis `AbbruchAbschliessen` (Z. 4514) true; `Close()` erst dort. |
| Verzögerte Bereinigung: Status + asynchron weiterwarten | erledigt | Status `Texte.BereinigungLaeuft` in der Warteschleife; UI bleibt bedienbar. |
| Mehrfaches Abbrechen: ein Abschluss | erledigt | `_abbruchLaeuft`-Guard in `Abbrechen` (Z. 4456); S2: drei Klicks, ein Abschluss. |
| Regulärer Abschluss während Abbruch verhindern | erledigt | `Abschluss` Z. 4568: `if (_abbruchLaeuft \|\| _abbrechen) return;`. |
| Oberfläche reaktionsfähig | erledigt | Warten im Hintergrund-Task; kein `TempLoeschen` mehr im UI-Thread. |

## A04 — Gezielte Nachweise

| Punkt | Status | Ergebnis |
|---|---|---|
| Abbruch vor dem tatsächlichen Start eines eingeplanten Tasks | erledigt | Testbuild `AUDIT_DELAY_PRE` (3 s vor Analyse): Status nach 1 s „Abbruch läuft“, Start-Klick ohne Wirkung, nach 5 s „Bereit“, danach Fertig. |
| Verzögerte Temp-Bereinigung: Neustart gesperrt | erledigt | Testbuild `AUDIT_DELAY` (Temp-Datei + 20 s): Start-Klick während der Bereinigung ohne neuen Lauf; Status bleibt Abbruch/Bereinigung; danach Fertig. |
| Wartezeitlimit überschritten: kein vorzeitiger Neustart/Programmende | teilweise | Code wartet ohne Erfolgs-Limit (`IstBeendet`); der künstliche 20-s-Haken war im Testlauf nicht durchgängig als Fenster wirksam. Kein belastbarer Nachweis der alten 15-s-Grenze. |
| Mehrfaches Abbrechen: genau ein Abschluss | erledigt | S2: drei Abbrechen-Klicks, ein Abschluss, 0 Temp. |
| Regulärer Stapellauf | erledigt | 12 Dateien: 12×1 Start, 12 MP4, 0 Fehler. |
| Geschützte Dateien unverändert | erledigt | `gross.mp4` SHA-256-identisch; `komplett.deu.srt` unverändert. |

## Abschluss

- [x] Alle drei Fehlerursachen behoben (Registrierung vor Start, Bereinigungsreihenfolge, kein Erfolgs-Limit).
- [x] Endgültigen Quellcode kontrolliert (`SELFTEST` 0; Testhaken nur im Testbuild).
- [x] Gezielte Regressionstests: Multi-Spur/Kapitel/Forced, beschädigte Quelle, Forced-SRT, 12er-Stapel.
- [x] Duplikations-Audit: **0 Klone**.
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Version 3.55 gebaut (737.280 B, 3.55.0.0); ältere EXEs 3.46–3.54 unverändert.
- [x] EXE in `1Ausgabe\`; Commit und Push auf `main` (Abschlussbericht); HEAD = origin/main.
