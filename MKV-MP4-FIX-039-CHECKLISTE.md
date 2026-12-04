# mkv2mp4 — Arbeitscheckliste FIX-039

Ausgangscommit `b211343dffd523aebf4cac08afc58c4b28d33396` · Version 3.53 · 2026-12-04

## A01 — Vollständige Task-Isolation

| Punkt | Status | Beleg / Fundstelle |
|---|---|---|
| Alle Änderungen gemeinsamer Job-Daten gegen Abbruch/Neustart absichern | erledigt | `_laufLock` (Z. 1076), `LaufAktuell` (Z. 2446); `j.Dauer`, `j.Temp`, `j.PruefWarnung`, `j.Prozent`, `j.Status`, `j.Hinweis` werden unter dem Lock nur bei gültigem Lauf gesetzt. |
| Veraltete Tasks starten keine Analyse/Prüfung/Konvertierung | erledigt | Prüfung am Anfang von `Arbeite`; `StarteFfmpeg`/`ExtrahiereUntertitel` prüfen unter `_prozessLock`; Bereitstellung unter `_laufLock`. |
| Ergebnisse alter Tasks gelangen nicht in den neuen Lauf | erledigt | Job-Daten nur unter Lock; `Bereitstellen` prüft `lauf`; `HatFreigabe` bindet die Freigabe an den Lauf. |
| Prozessregistrierung, Bereitstellung, Temp-Bereinigung | erledigt | Prozessstart+Registrierung unter `_prozessLock`; `Bereitstellen` unter `_laufLock`; task-eigene Temp im `finally`. |
| Programmende schließt Bereinigungen ab | erledigt | `Abbrechen` setzt `_abbrechen`/`_laufId` unter Lock, beendet Prozesse, löscht Temp; `OnClosing` schließt danach. |

**Nachweise:**
- **Dauerermittlung:** Testbuild `/define:AUDIT_DELAY` (3 s nach der Dauerermittlung): Start, Abbruch nach 400 ms, Neustart → ein Start, MP4, **0 Temp-Reste**, 0 Fehler.
- **Paketprüfung:** gleicher Testbuild (3 s sichtbares Prüfungsfenster): Start, Abbruch nach 4,5 s, Neustart → Abbruch „Bereit.“, danach Fertig, MP4, **0 Temp-Reste**, **0 ffmpeg-Prozesse**.
- **Geschützte Datei:** `gross.mp4` blieb in S3 SHA-256-identisch; `kaputt.mp4` blieb beim Überschreibschutz unverändert.

## A02 — Gültigkeit der Überschreibfreigabe

| Punkt | Status | Beleg / Fundstelle |
|---|---|---|
| Freigabe an Lauf und bestätigte Zieldatei binden | erledigt | `Job.UeberschreibLauf` (Z. 516), `HatFreigabe` (Z. 2452), `Bereitstellen(j, temp, lauf)` (Z. 2927). |
| Bei jedem neuen Lauf frühere Freigaben zurücksetzen | erledigt | `Starten` Z. 2298/2326; `SpurenWaehlen` Direktstart Z. 4215/4220; `Abbrechen` Z. 4385. |
| Stapelstart, Spurauswahl, Neustart, Fehler-Jobs | erledigt | Stapel setzt die Freigabe je Lauf; Direktstart setzt sie zurück; Fehler-Jobs mit MP4 bleiben in der Sammlung. |
| Nachträglich hinzugefügte Datei erbt keine Freigabe | erledigt | Neuer Job hat `Ueberschreiben=false`/`UeberschreibLauf=0`; `Bereitstellen` verweigert. |
| Ohne aktuelle Freigabe niemals ersetzen | erledigt | `Bereitstellen` prüft Lauf + Merkmale; sonst bleibt die MP4 unverändert. |
| Schutz zwischenzeitlich entstandener/veränderter Dateien | erledigt | Merkmale vor der Abfrage, Prüfung nach der Abfrage und in `Bereitstellen` (FIX-038). |

**Nachweise:**
1. **Freigabeübernahme:** Überschreiben bestätigt, Lauf abgebrochen, danach Spurauswahl-Direktstart → **keine Übernahme**, Status Fehler, `gross.mp4` SHA-256-identisch, 0 Temp.
2. **Reguläres Überschreiben:** Ziel vorher durch eine andere MP4 ersetzt, Dialog „Ja“ → MP4 ersetzt (302,7 MB, neuer Hash).
3. **Beschädigte Ausgabe:** vorhandene `kaputt.mp4` + Prüfabweichung + „Ja“ → MP4 **unverändert**, Fehler.

## A03 — Abschlussprüfung

- [x] Beide Fehlerursachen beseitigt (Lock-basierte Isolation, Laufbindung der Freigabe).
- [x] Endgültigen Quellcode kontrolliert (`SELFTEST` 0; `AUDIT_DELAY` nur im Testbuild).
- [x] Gezielte Regressionstests: Multi-Spur/Kapitel/Forced, beschädigte Quelle, Forced-SRT, 12er-Stapel (12×1).
- [x] Reguläres Remuxing funktionsfähig (0,2–0,4 s, gleiche Spuren/Dispositionen).
- [x] Keine Performanceverschlechterung (kurze Locks; Remux/Prüfung unverändert ~0,4 s).
- [x] Duplikations-Audit: **0 Klone**.
- [x] Auditdokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Version 3.53 gebaut (735.744 B, 3.53.0.0).
- [x] Nummerierte EXE in `1Ausgabe\` (`mkv2mp4_v3.53.exe`); 3.46–3.52 unverändert.
- [x] Commit und Push auf `main` (Abschlussbericht).
- [x] HEAD = origin/main (nach dem Push geprüft).
