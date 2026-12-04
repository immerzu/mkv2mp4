# mkv2mp4 — Arbeitscheckliste FIX-036

Ausgangscommit `d44af62d2e57f6ffae3b587b6cb2faae414572ef` · Programmstand `f0066762…` · Version 3.50 · 2026-12-04

## A01 — Dateisicherheit und Abbruch

| Punkt | Status | Beleg |
|---|---|---|
| Temporäre Ausgabe eindeutig einem Vorgang zuordnen | erledigt | `Arbeite` hält den Pfad in der lokalen Variablen `temp` (PID + GUID); `StarteFfmpeg` bekommt ihn als Parameter. |
| Bereinigung auch nach Änderung der Lauf-ID | erledigt | `TempLoeschen(temp)` läuft nach Abbruch unabhängig von `_laufId`; zusätzlich löscht `Abbrechen` `j.Temp`. |
| Abgebrochene Tasks verändern keine Dateien des neuen Laufs | erledigt | Kein Zugriff mehr über `j.Temp` im Task; jede Temp gehört genau einem Task. |
| Prozessstart nach Abbruch verhindern | erledigt | Prüfung `if (_abbrechen || lauf != _laufId)` vor `StarteFfmpeg`. |
| UT-Extraktion gegen konkurrierende Erstellung absichern | erledigt | Eigene Temp-Datei je Extraktion; keine direkte Ausgabe auf den Zielnamen. |
| UT in Temp schreiben, ohne Überschreiben bereitstellen | erledigt | `UntertitelBereitstellen` mit `File.Move` (überschreibt nie) und fortlaufender Nummerierung. |
| Bei Fehlern nur eigene Temp löschen | erledigt | `finally { TempLoeschen(temp); }`; fremde Zieldateien werden nicht angefasst. |
| Fehlgeschlagene Bereinigung protokollieren | erledigt | `TempLoeschen` schreibt eine Warnung mit Pfad und Fehlertext. |

**Nachweise:** Abbruch während Remux (302,7-MB-MKV, 150 ms): 0 `.mkv2mp4-part`, vorhandene MP4 SHA-256-identisch (`B17CF87B…`). UT-Extraktion: vorhandene `komplett.deu.srt` blieb „ALT“, neue `.2/.3/eng`, 0 Temp-Reste. Analyse-/Prüfungsphase codegeprüft (gleicher Pfad, lokale Temp).

## A02 — Warteschlange und Verarbeitungssicherheit

| Punkt | Status | Beleg |
|---|---|---|
| Doppelte Einreihung/gleichzeitige Verarbeitung verhindern | erledigt | `Einreihen()` prüft Status und `_warteschlange.Contains`; `StarteNaechsten` überspringt aktive/fertige Jobs. |
| Alle Einreihungs- und Startwege absichern | erledigt | `Starten`, `SpurenWaehlen`, `HinzugefuegtUebernehmen`, `StarteNaechsten`. |
| Spurauswahl während laufender Verarbeitung | erledigt | Laufende/geprüfte Jobs erhalten einen Hinweis und keinen Dialog. |
| Direktstart während des Einlesens verhindern | erledigt | `SpurenWaehlen` prüft `_einleseLaeuft` und bricht mit Hinweis ab. |
| Keine verschachtelten Forced-Dialoge | erledigt | `StarteNaechsten` kehrt bei `_forcedFrageOffen` zurück. |
| Nach der Abfrage alle Slots weiterverwenden | erledigt | Nach dem Dialog startet die Schleife den Job; weitere Aufrufe füllen die Slots. |
| Keine wartenden Aufträge verlieren | erledigt | Duplikatschutz entfernt nur Doppel, keine Einträge. |
| Fehlerzählung/Abschlussstatistik konsistent | erledigt | Doppelstart verhindert; 12er-Stapel: 12 fertig, 0 Fehler, 12 MP4. |
| Nachzügler weiterhin korrekt | erledigt | `HinzugefuegtUebernehmen` nutzt `Einreihen`; FIX-035-Nachzüglerpfad unverändert. |

**Nachweis:** Im Audit reproduzierter Fall (12er-Stapel, Spurauswahl auf wartender Zeile während des Laufs) → **12 × 1 Start**, keine Doppelkonvertierung, keine Fehler.

## A03 — Medienintegrität und Erfolgsmeldungen

| Punkt | Status | Beleg |
|---|---|---|
| MOV_TEXT bei der Codec-Prüfung berücksichtigen | erledigt | `PruefePakete` erwartet für `s.Konvertieren` `mov_text`. |
| Forced-Konvertierung beendet die Paketprüfung nicht | erledigt | Prüfung läuft bis zum Paketvergleich; Forced-SRT ohne Warnung. |
| Erwartete Codec-Änderung vs. Spurverlust | erledigt | Erwartung wird angepasst; echte Abweichungen bleiben Befund. |
| Dauerprüfung bei abgewählten/unterschiedlich langen UT | erledigt | Dauer nur aus ausgewählten Video-/Tonspuren. |
| Abweichungen sichtbar und eindeutig | erledigt | `Job.PruefWarnung` → Job-Hinweis, Statuszeile, LOG, Abschlussmeldung. |
| Erfolg/Warnung/Fehler unterscheiden | erledigt | Fertig mit Hinweis; Fehler bei Überschreibschutz. |
| Warnung bis Abschluss und im LOG | erledigt | `HinweisAuswahl` + Fertig-Zeile + Warnzeile. |
| Anzahl mit Integritätswarnungen | erledigt | `_anzahlMitWarnung` → „N Datei(en) mit Pruefwarnung“ (Status + LOG). |

**Nachweise:** `komplett.mkv` ohne Codec-Warnung; `forced1.mkv` `forced=1` ohne Warnung; `kaputt.mkv` → „Dauer weicht ab: 40,023 → 1,08“, Fertig-Hinweis, „1 mit Pruefwarnung“; vorhandene `kaputt.mp4` + Überschreiben → **alte MP4 unverändert**, Status Fehler.

## A04 — Forced Subtitles (Restbefund)

| Punkt | Status | Beleg |
|---|---|---|
| Sicherheitsprüfung auf alle inkompatiblen Formate mit Forced | erledigt | `!s.Kompatibel && (s.Forced \|\| s.ForcedVerdacht \|\| IstBildUntertitel)`. |
| Verdachtsfälle außerhalb der Bildformate | erledigt | Gleiche Bedingung; Dialog nennt „Verdacht laut Spurtitel“. |
| Nie ohne ausdrückliche Entscheidung weglassen | erledigt | Zentrale Abfrage `ForcedPruefen` für alle betroffenen Spuren. |
| Konservative PGS-/VobSub-Behandlung | erledigt | Bildspuren ohne Flag lösen weiterhin die Abfrage aus (FIX-035-Tests wiederholt). |
| Keine zusätzlichen Netzwerk-Durchläufe | erledigt | Keine neue Analyse; nur die vorhandene Spurprüfung. |
| Warnungen/Freigaben dokumentiert | erledigt | LOG + Job-Hinweis + Abschlussmeldung. |

**Einschränkung:** Ein praktischer Test mit einem fremden Text-Codec war nicht möglich (Matroska-Muxer nimmt z. B. `sami` nicht an). Die Erweiterung ist codegeprüft; PGS mit/ohne Flag wurde erneut praktisch geprüft.

## A05 — Prozessstabilität und Programmende

| Punkt | Status | Beleg |
|---|---|---|
| Wartezeiten bei Remux/Extraktion absichern | erledigt | Inaktivitäts-Watchdog 10 min (Remux), 15-min-Limit (Extraktion). |
| Fortschritts-/Inaktivitätsüberwachung statt kurzer Gesamtlaufzeit | erledigt | Watchdog prüft letzte `-progress`-Zeile (alle 0,5 s). |
| Legitime lange Läufe nicht abbrechen | erledigt | 10 min ohne jede Fortschrittszeile; große Dateien melden weiter Fortschritt. |
| Prozessausgaben/Beendigung zuverlässig | erledigt | stderr asynchron; Watchdog beendet Prozessbaum; Timeout-Grund im LOG. |
| Nur eigene Prozesse beenden | erledigt | Watchdog nutzt die Referenz auf den eigenen Prozess (`ProzessBaumBeenden`). |
| Schließen ohne zweiten Vorgang | erledigt | `Close()` nach `Abbrechen()` per Dispatcher; WM_CLOSE-Test: Prozess endet, 0 Temp-Reste. |
| Bereits bereitgestellte Dateien erhalten | erledigt | `Abbrechen` setzt Status „Vorhanden“, MP4 bleibt; S5/S6 bestätigt. |

**Nachweis Hänger:** Testbuild mit `/define:AUDIT_FAST` (5-s-Limit) + hängende `ffmpeg.exe`-Attrappe: nach 5 s „Keine Fortschrittsmeldung seit 5 s – Prozess beendet“, Fehlerstatus, keine MP4, 0 Temp-Reste. Release-Limit bleibt 10 min / 15 min (kein Testhaken im Release).

## A06 — Protokollierung und Codebereinigung

| Punkt | Status | Beleg |
|---|---|---|
| `Aufraeumen(Job)` entfernen | erledigt | Methode entfernt; keine Referenz mehr. |
| `Helfer.Q` korrekt maskieren | erledigt | Backslashes vor Quotes/am Ende verdoppelt. |
| Protokoll gegen gleichzeitig hinzukommende Einträge | erledigt | `GespeichertBis` wird um die tatsächlich geschriebenen Zeilen erhöht. |
| Nur tatsächlich gespeicherte Einträge gelten als gespeichert | erledigt | `Math.Min(Puffer.Count, GespeichertBis + index)`. |
| Rotation/fehlgeschlagene Schreibvorgänge | erledigt | Bei Fehler bleibt `GespeichertBis` unverändert; Grenzen 5 MB/20 + 20 Diagnosedateien. |
| Bestehende Begrenzungen erhalten | erledigt | `MaxBytes`/`MaxDateien` unverändert; `ffmpeg_*.txt` weiter 20. |

## A07 — Dokumentation und Auditkorrekturen

| Punkt | Status | Beleg |
|---|---|---|
| README/AGENTS/AGENT_STATUS/HANDOVER auf Stand | erledigt | v3.50, Forced, Prüf-Warnung, Release-Regel, HANDOVER-Stand. |
| Fortschrittsphasen/Abschluss-Reset eindeutig | erledigt | README beschreibt 0–50/50–70/70–100 und Reset; Code unverändert. |
| Release-Regeln an Freigaben anpassen | erledigt | `AGENTS.md`: Release nur auf ausdrückliche Freigabe. |
| Keine Veröffentlichung aus veralteten Regeln | erledigt | Kein Tag/Release in FIX-036. |
| Lokale Pfade anonymisieren | erledigt | `<Benutzerprofil>\AppData\Local\…` → `%LOCALAPPDATA%…`/`%TEMP%…` in AUDIT-001/002; Repo-Suche 0 Treffer. |
| Keine Git-Historie umschreiben | erledigt | Nur neue Commits. |
| Auditklassifizierung korrigieren | erledigt | A03.4 → Befund, A07.2 → teilweise; Statistik 27/17/10/1. |
| A03.4/A07.2 berichtigen | erledigt | Checkliste und Bericht angepasst. |
| „tonlose MKV“ richtigstellen | erledigt | „MKV ohne Videospur“ in Auditbericht. |
| AUD2-014 als Wartbarkeitsaufgabe | erledigt | P4 dokumentiert, kein Umbau. |

## A08 — Abschlussprüfung

| Punkt | Status | Beleg |
|---|---|---|
| Korrekturen am endgültigen Quellcode | erledigt | Kontroll-grep: keine `Aufraeumen(Job)`, `AUDIT_FAST` nur im Testbuild, `SELFTEST=0`. |
| Betroffene Funktionen praktisch | erledigt | S1–S6 + Hänger-Test. |
| Regression Remux/Tonspuren/Forced | erledigt | `komplett.mkv`, `forced1.mkv`, PGS-Tests. |
| Dateisicherheit/Portabilität | erledigt | MP4/UT-Hashes, Logs unter EXE, 0 Temp-Reste. |
| Keine neuen Netzwerk-Durchläufe | erledigt | Nur lokale Testdaten. |
| Performance kurz | erledigt | Multi-Spur 0,2 s Remux/0,2 s Prüfung; 12er-Stapel 1 s. |
| Duplikations-Audit | erledigt | `jscpd` (min-lines 4, tokens 60): **0 Klone**. |
| Auditbericht um Behebungsstand | erledigt | `MKV-MP4-AUDIT-002.md`, Abschnitt 12 + `MKV-MP4-FIX-036.md`. |
| Version 3.50 bauen | erledigt | `build.ps1`, 733.184 B, 3.50.0.0. |
| EXE in `1Ausgabe\` | erledigt | `mkv2mp4_v3.50.exe`; 3.46–3.49 unverändert. |
| Ältere EXE unverändert | erledigt | Zeitstempel/Größen 3.46–3.49 unverändert. |
| Commit und Push | erledigt | siehe Abschlussbericht. |
| HEAD = origin/main | erledigt | siehe Abschlussbericht. |
