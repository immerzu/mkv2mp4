# mkv2mp4 — Arbeitscheckliste FIX-038

Ausgangscommit `e520cb1cd9f31640101de35bbdf686bc3581fc59` · Version 3.52 · 2026-12-04

## A01 — Abbruch und Task-Isolation

| Punkt | Status | Beleg / Fundstelle |
|---|---|---|
| Gültigkeit vor der ersten Analyse und vor Job-Daten prüfen | erledigt | `Arbeite` Z. 2435: `if (_abbrechen \|\| lauf != _laufId) return;` **vor** `SpurDauer`/`DauerErmitteln`/`j.Dauer`. |
| Veraltete Tasks starten keine Prozesse / ändern keine Job-Daten | erledigt | Früher Return; `j.Dauer`, `j.Temp`, `j.PruefWarnung`, Zähler erst danach. |
| Prozessstart und Registrierung gegen Abbruch absichern | erledigt | `StarteFfmpeg` Z. 3342 und `ExtrahiereUntertitel` Z. 2694: Prüfung + `Process.Start` + `_prozesse.Add` im selben `_prozessLock`; `Abbrechen` killt unter demselben Lock. |
| Task-eigene Temp weiterhin bereinigen | erledigt | `TempLoeschen(temp)` im `finally` (unverändert, lokal gebunden). |
| Programmende: Bereinigungen abgeschlossen | erledigt | `Abbrechen` beendet Prozesse und löscht Temp; `OnClosing` schließt danach; WM_CLOSE-Test (FIX-037) bleibt gültig. |

**Nachweis (verzögerter Task-Start):** Testbuild `/define:AUDIT_DELAY` (3-s-Verzögerung am Anfang von `Arbeite`): Start, Abbruch nach 200 ms, Neustart nach 500 ms. Ergebnis: genau **ein** „Konvertierung gestartet“ (neuer Lauf), MP4 erzeugt, 0 Temp-Reste, 0 Fehler. Der verzögerte alte Task startet weder Analyse noch Prozess.

## A02 — Überschreibfreigabe

| Punkt | Status | Beleg / Fundstelle |
|---|---|---|
| Freigabe nur für die konkreten Zieldateien der Abfrage | erledigt | `HashSet<Job> abgefragt` Z. 2276; Freigabe nur bei `abgefragt.Contains(j)`. |
| Dateimerkmale vor der Abfrage erfassen | erledigt | Sammlung Z. 2209–2222: Größe/mtime werden **vor** dem Dialog gelesen. |
| Neue/veränderte Dateien ohne erneute Freigabe nicht ersetzen | erledigt | Nach der Abfrage: nicht abgefragt → Warnung + überspringen (Z. 2302); Merkmale abweichend → Warnung + überspringen (Z. 2317). `Bereitstellen` prüft die vor der Abfrage erfassten Merkmale erneut. |
| Alle Startwege inkl. Spurauswahl | erledigt | Freigabe nur aus `Starten`; Spurauswahl ohne Freigabe → `Bereitstellen` verweigert. |
| Fehler-Jobs mit vorhandener MP4 | erledigt | Sammlung umfasst alle Jobs mit vorhandener MP4 (Status unabhängig); FIX-037-Korrektur bleibt. |
| Schutz vor mangelhafter MP4 | erledigt | Prüfbefund + Überschreibschutz (FIX-036/037) unverändert. |

**Nachweise:**
1. **Neu entstandene MP4:** ovB.mp4 während der offenen Abfrage erzeugt → nach „Ja“ **SHA-256 unverändert**, Job nicht gestartet, 0 Temp.
2. **Veränderte Zieldatei:** ovA.mp4 während der offenen Abfrage überschrieben → nach „Ja“ **SHA-256 unverändert** (keine Freigabe für die geänderte Datei).
3. **Reguläres Überschreiben:** ovA.mp4 unverändert, „Ja“ → MP4 ersetzt (7,27 MB, neuer Hash), Status Fertig.

## Abschlusscheckliste

- [x] Beide Ursachen behoben.
- [x] Endgültigen Quellcode kontrolliert (keine `SELFTEST`-Reste; `AUDIT_DELAY` nur im Testbuild).
- [x] Gezielte praktische Nachweise erbracht.
- [x] Reguläres Remuxing weiterhin funktionsfähig (Multi-Spur, Kapitel, Forced, 12er-Stapel).
- [x] Duplikations-Audit: **0 Klone**.
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Version 3.52 gebaut (734.208 B, 3.52.0.0).
- [x] Nummerierte EXE in `1Ausgabe\` (`mkv2mp4_v3.52.exe`); 3.46–3.51 unverändert.
- [x] Commit und Push auf `main` (Abschlussbericht).
- [x] HEAD = origin/main (nach dem Push geprüft).
