# mkv2mp4 — Auditcheckliste AUDIT-002

Ausgangscommit `f00667625144b488c0ca9089b34e7ed863509e93` · Version 3.49 · 2026-12-04
Prüfart: risikoorientiertes Vollaudit (Quellcode, isolierter Build, gezielte Praxistests, Online-Recherche)
Statuszeichen: **bestanden** · **Befund** · **teilweise** · **nicht prüfbar** · **nicht anwendbar**

## A01 — Quellcode und Architektur

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A01.1 | Gesamten aktiven Quellcode untersuchen | bestanden | `src/WpfMain.cs` (4.972 Zeilen, 237.682 B) vollständig gelesen; `build.ps1`, `tools/make-icon.ps1`, `app.manifest`; `legacy/*` getrennt erfasst (nicht im Build). |
| A01.2 | Fehlerhafte, widersprüchliche, ungenutzte, duplizierte Implementierungen | Befund | Toter Code `Aufraeumen(Job)` (AUD2-010); doppelte Einreihung über `SpurenWaehlen` (AUD2-002). jscpd: 0 Klone. |
| A01.3 | Zuständigkeiten, Wartbarkeit, Dateigrößen | Befund | Eine Datei enthält UI, Jobsteuerung, ffmpeg-Aufrufe, Prüfung, Dialoge und Protokoll (4.972 Zeilen). Funktional konsistent, aber hohe Kopplung (AUD2-014, P4). |
| A01.4 | Duplikations-Audit | bestanden | `jscpd --min-lines 4 --min-tokens 60 --format csharp,powershell`: **0 Klone**. |

## A02 — Remuxing und Medienintegrität

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A02.1 | FFmpeg-/FFprobe-Aufrufe, Mapping, Codec-Kompatibilität | bestanden | `-c copy` für Video/Ton; gezielte `mov_text`-Konvertierung nur für Forced-Text; `-map` je ausgewählter Spur; `-disposition` je Typ. |
| A02.2 | Mehrere Video-, Audio-, Untertitelspuren | bestanden | Praxistest: Video + 2 Audio (deu/eng) + 3 UT (2 normal, 1 forced) + 2 Kapitel → MP4 mit Video, 2 Audio, 1 mov_text (forced), Kapitel-Track. |
| A02.3 | Bild/Ton/Sprache/Zeitstempel/Kapitel/Metadaten | bestanden | Codec, 640×360, yuv420p, 25 fps, 44,1 kHz/1 Kanal unverändert; Titel „Audit Test“ und 2 Kapitel übernommen; MP4-Zeitstempel = MKV-Zeitstempel. |
| A02.4 | Fehlerhafte, ungewöhnliche, falsch benannte Container | Befund | Auf 200 KB gekürzte MKV wird als MP4 mit 1,08 s statt 40 s erzeugt und als „Fertig“ gemeldet; Prüfbefund nur im Log (AUD2-003). |
| A02.5 | Audio-Schnellprüfung / Paketprüfung auf Fehlklassifizierungen | Befund | Paketprüfung vergleicht den Quell-Codec (`subrip`) mit dem konvertierten Ziel-Codec (`mov_text`) und meldet eine Abweichung (AUD2-006). Audio-Prüfung selbst ohne Fehlklassifizierung beobachtet. |
| A02.6 | Unvollständige Ausgaben / irreführende Erfolgsmeldungen | Befund | Gleiche Ursache wie A02.4: Fertig-Status ohne sichtbaren Hinweis bei erkannter Dauerabweichung (AUD2-003). |

## A03 — Forced Subtitles

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A03.1 | Änderungen FEATURE-033 / FIX-034/035 prüfen | bestanden | Forced-Erkennung, Konvertierung, Dispositionen, zentrale Freigabe und Hinweise im Code geprüft; v3.49-Tests bleiben gültig (Code unverändert). |
| A03.2 | Forced-/Default, Titelverdacht, interne Forced-Einblendungen | teilweise | Track-Flag und Titelverdacht werden erkannt; einzelne Forced-Events in PGS/VobSub ohne Flag sind ohne OCR/Dekodierung nicht erkennbar und lösen die konservative Abfrage aus (dokumentiert, kein Programmierfehler). |
| A03.3 | Text-Konvertierung: Inhalt und Zeiten | bestanden | `mov_text`, `forced=1`, Text und Zeiten (00:00:01–00:00:03) erhalten; ASS-Formatierung entfällt konstruktionsbedingt. |
| A03.4 | Bildbasierte und unbekannte inkompatible Forced-Formate | Befund | Bildbasierte Spuren lösten die Abfrage aus; **nicht bildbasierte inkompatible Forced-Formate** (z. B. fremde Text-Codecs) wurden ohne Abfrage ausgelassen (AUD2-015, in FIX-036 behoben). |
| A03.5 | Sicherheitsabfragen, Freigaben, Überspringen, Warnungen | bestanden | Freigabe je Lauf; Warnhinweis bleibt bis Abschluss; Übersprungene zählen nicht als fertig; Protokoll nennt die ausgelassenen Spuren. |
| A03.6 | Alle Startwege inkl. Spurauswahl, Drag & Drop, Nachzügler | teilweise | Stapelstart, Spurauswahl und nachträgliches Hinzufügen praktisch geprüft; Drag & Drop nutzt denselben `DateienHinzufuegen`-Pfad, nicht erneut praktisch geprüft. |
| A03.7 | Mehrere betroffene Dateien, offene modale Dialoge | Befund | Während einer offenen Forced-Abfrage kann ein parallel endender Job `StarteNaechsten` erneut aufrufen und einen zweiten modalen Dialog öffnen (AUD2-004). |
| A03.8 | Kodi-Kompatibilität praktisch | nicht prüfbar | Keine Kodi-Testumgebung. Kodi-Wiki belegt: Forced-Flag wird seit v13 respektiert; bei mehreren Forced-Spuren wird die Standardsprache gewählt. |

## A04 — Dateisicherheit und Datenintegrität

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A04.1 | Schreib-, Lösch-, Verschiebe-, Ersetzungsvorgänge | Befund | Temporäre Ausgabe + atomarer Ersatz sind korrekt; nach Abbruch kann jedoch eine `.mkv2mp4-part`-Datei liegen bleiben (AUD2-001). |
| A04.2 | Schutz ursprünglicher MKV und vorhandener MP4 | bestanden | Quell-Hashes vor/nach den Tests unverändert; vorhandene 605-MB-MP4 blieb bei Abbruch byte-identisch (gleicher SHA-256). |
| A04.3 | Überschreibfreigaben, temporäre Dateien, Sicherungen, Rollback | bestanden | `Bereitstellen` prüft Größe/mtime der Freigabe, nutzt `File.Replace` + Sicherung, Fallback mit Wiederherstellung; Fehler lassen die alte MP4 stehen. |
| A04.4 | Abbruch, Schreibfehler, Netzabbruch, konkurrierende Zugriffe | teilweise | Abbruch praktisch geprüft; Schreibfehler/Netzabbruch nicht reproduziert; konkurrierende Instanzen nur per Code (Restrisiko). |
| A04.5 | Separate Untertiteldateien gegen Überschreiben/Löschen | Befund | Vorhandene Datei `komplett.deu.srt` blieb erhalten, neue Dateien wurden `.2`/`.3` nummeriert; Restrisiko TOCTOU durch `-y` und Löschen im Fehlerfall (AUD2-007). |
| A04.6 | Portabilitätsvorgaben | bestanden | Audit-EXE in `%TEMP%` schrieb Logs nach `<EXE>\log`; Quellen/Ziele bleiben benutzerseitig; keine AppData/Registry-Nutzung im geprüften Pfad. |

## A05 — Prozess- und Auftragssteuerung

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A05.1 | FFmpeg/FFprobe auf Hänger, unbegrenzte Wartezeiten, Beendigung | Befund | `StarteFfmpeg` und `ExtrahiereUntertitel` warten ohne Zeitlimit; Abbruch beendet die Prozesse, ohne Abbruch bleibt ein Hänger möglich (AUD2-011, Restrisiko). |
| A05.2 | Hintergrundverarbeitung, Dispatcher, gemeinsame Zustände | Befund | Doppelstart desselben Jobs über zwei Wege; Fehler des zweiten Laufs wird nicht gezählt (AUD2-002). |
| A05.3 | Warteschlange: doppelte, verlorene, unzulässige Aufträge | Befund | `SpurenWaehlen` reiht einen bereits wartenden Job erneut ein (AUD2-002). |
| A05.4 | Parallelverarbeitung, Pause, Abbruch, Neustart, Programmende | Befund | Pause/Abbruch/Neustart funktionieren; Temp-Rest nach Abbruch (AUD2-001); Schließen während eines Laufs verlangt einen zweiten Klick (AUD2-008). |
| A05.5 | Verhalten bei modalen Dialogen und laufendem Einlesen | Befund | Zweiter Forced-Dialog möglich (AUD2-004); Direktstart über die Spurauswahl während des Einlesens möglich (AUD2-005). |

## A06 — Oberfläche und Bedienung

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A06.1 | Sämtliche Bedienfunktionen | bestanden | Start, Pause, Fortsetzen, Abbruch, Spurdialog, Überschreiben, Datei-/Ordnerauswahl, Protokoll, Kontextmenü im Code geprüft; Kernwege praktisch. |
| A06.2 | Mehrfachauswahl, rekursives Einlesen, Drag & Drop, Entf | teilweise | Rekursion/Junctions/Entf im Code geprüft; Entf und Drag & Drop nicht erneut praktisch ausgelöst. |
| A06.3 | Einzel-/Gesamtfortschritt, Zähler, Restzeit, Status | bestanden | Lauf mit 12 Dateien: Fortschritt, Fertig-Zähler und Abschluss korrekt; Code seit AUDIT-001 unverändert. |
| A06.4 | Fehler-, Warn- und Abschlussmeldungen eindeutig | Befund | Unvollständige Quelle → „Fertig“ ohne sichtbaren Hinweis (AUD2-003); Doppelstart erzeugt Log-Fehler bei „0 Fehler“ (AUD2-002). |
| A06.5 | Deutsch/Englisch und DPI | teilweise | DE/EN im Betrieb; `PerMonitorV2` im Manifest; 175-%-Messung aus AUDIT-001, nicht neu erhoben. |
| A06.6 | Reaktionsfähigkeit bei großen Stapeln | bestanden | Einlesen 20 Dateien lokal 1,6 s (asynchron); 605-MB-Remux 0,7 s + Prüfung 0,7 s; keine Blockade beobachtet. |

## A07 — Performance und Ressourcenverbrauch

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A07.1 | Start, Einlesen, Audio-Prüfung, Remux, Paketprüfung messen | bestanden | Start bis Fenster 536 ms; 20 Dateien einlesen 1,6 s; 605 MB remux 0,7 s, Prüfung 0,7 s; Audio-Prüfung 40-s-Datei ~130 ms. |
| A07.2 | CPU-, RAM-, Datenträgerbelastung | teilweise | RAM gemessen (111,7 MB WorkingSet, 104,3 MB privat); CPU und Datenträger nicht separat gemessen. |
| A07.3 | Netzwerkzugriffe, unnötige vollständige Durchläufe | teilweise | Keine Netzwerkdateien verfügbar; Code: Audio-Prüfung überspringt Netzwerk/Reparse-Points, Paketprüfung liest Quelle und Ziel vollständig (notwendig für Paketzahlen). |
| A07.4 | Lokale und Netzwerkdateien getrennt | teilweise | Nur lokal gemessen; Netzwerkverhalten aus AUDIT-001 (198 Dateien/38 s) und Code. |
| A07.5 | Verschlechterungen gegenüber früheren Messungen | bestanden | Keine Verschlechterung erkennbar; Einlesen ist seit v3.45 asynchron (vorher UI-blockierend). |

## A08 — Sicherheit, Abhängigkeiten und Protokollierung

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A08.1 | Externe Programme, Argumentübergabe, Pfadbehandlung | bestanden | `UseShellExecute=false`, kein Shell, `-nostdin`, Pfade in Anführungszeichen; Härtungsrest bei Backslash-vor-Quote (AUD2-012, P4). |
| A08.2 | Verwendete FFmpeg-/FFprobe-Version und Sicherheitslage | bestanden | ffmpeg/ffprobe **9.1-full_build (gyan.dev)**; ffmpeg.org/security.html führt für 9.0 gepatchte CVEs, 9.1 ist aktueller Stand (Abruf 2026-12-04). |
| A08.3 | Fehlerprotokollierung, Begrenzung der LOG-/Diagnosedateien | bestanden | 5 MB je Datei, 20 Dateien, Fortsetzungsdateien; `ffmpeg_*.txt` zusätzlich auf 20 begrenzt. |
| A08.4 | Unbeabsichtigte Speicherung sensibler Informationen | bestanden | Logs enthalten lokale Quell-/Zielpfade (gewollt, nur lokal); keine Tokens/Zugangsdaten; Repo frei von lokalen Pfaden. |
| A08.5 | Mehrere gleichzeitig gestartete Instanzen | teilweise | Logs werden eindeutig benannt (`SchreibeEindeutig`); konkurrierende MP4-Erzeugung ist nicht gesperrt (zweiter Lauf scheitert kontrolliert). |

## A09 — Build, Regressionen und Projektstand

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A09.1 | Isolierter Kontrollbuild | bestanden | `csc` direkt nach `%TEMP%\audit002\mkv2mp4_audit002.exe` (730.112 B, 3.49.0.0); `1Ausgabe` unberührt. |
| A09.2 | Gezielte Regressionstests mit synthetischen Dateien | bestanden | Multi-Spur, Kapitel, Metadaten, Forced, UT-Extraktion, Abbruch/Überschreiben, Fehlerfälle; Details im Bericht. |
| A09.3 | Alle acht Befunde aus AUDIT-001 | bestanden | AUD-001, -002, -003, -004, -005, -007, -008 behoben; AUD-006 (README-Fortschritt) weiterhin offen (in AUD2-009). |
| A09.4 | Änderungen 3.43–3.49 auf Regressionen | bestanden | Diff geprüft (752 Zeilen `WpfMain.cs`); Forced- und Temp-Pfade getestet; keine Regression der Kernfunktionen gefunden. |
| A09.5 | Versionsnummern, Git, Release, EXE-Zuordnung | Befund | Version 3.49 in `version.txt`/EXE/Commit konsistent; letztes GitHub-Release ist **v3.43**, obwohl AGENTS.md ein Release je Version verlangt (AUD2-009, bewusst ausgesetzte Releases). |
| A09.6 | README, AGENTS.md, AGENT_STATUS, weitere Doku | Befund | AGENT_STATUS-Kopf (v3.14, Fenster 820×380, Prüfung ±0,5 s), HANDOVER (v3.12), README-EN („Subtitle tracks are not copied“) veraltet (AUD2-009). |

## A10 — Online-Recherche

| # | Prüfpunkt | Status | Ergebnis |
|---|---|---|---|
| A10.1 | Offizielle FFmpeg-Doku und technische Entwicklung | bestanden | ffmpeg.org/security.html (Abruf 2026-12-04): 9.0-CVE-Fixes, 9.1 aktuell; `-disposition`/`forced` unverändert. |
| A10.2 | MP4-/Matroska-Kompatibilität, Forced-Unterstützung | bestanden | Kodi-Wiki „Subtitles“ (Abruf 2026-12-04): Forced-Flag wird seit v13 respektiert, auch bei ausgeschalteten Untertiteln; Sprachauswahl bei mehreren Forced-Spuren. |
| A10.3 | Vergleichbare Remuxing-Anwendungen | teilweise | Nur Einschätzung: MKVToolNix schreibt Matroska, HandBrake transkodiert; ffmpeg bleibt der direkte verlustfreie Weg. Nicht vertieft (keine neuen Abhängigkeiten nötig). |
| A10.4 | Konkrete Verbesserungspotenziale | bestanden | Empfehlungen im Bericht (Temp-Bereinigung, Queue-Duplikat, Hinweis bei Prüfabweichung, Doku-Abgleich). |

## Statistik

| Status | Anzahl |
|---|---|
| bestanden | 27 |
| Befund | 17 |
| teilweise | 10 |
| nicht prüfbar | 1 |
| nicht anwendbar | 0 |
| **Summe** | **55** |

Befunde: **5 × P2, 6 × P3, 3 × P4**; kein P0/P1. Korrektur nach dem Review von Agent A:
A03.4 ist ein Befund (AUD2-015), A07.2 nur teilweise geprüft. Zusammenführung: AUD2-002 enthält
Doppelstart und ungezählten Fehler (eine Ursache).
