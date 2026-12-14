# mkv2mp4 — Auditbericht AUDIT-003

Datum: 2026-12-14 · Version 3.64.0.0 · Ausgangscommit `0bc45f8f1b945ae57725546387408d953f15f901`
Prüfer: Agent · Prüfart: Vollaudit (gesamter aktiver Code, isolierte Praxis tests, Online-Primärquellen)
Checkliste: `MKV-MP4-AUDIT-003-CHECKLISTE.md` (50 Prüfpunkte)

## 1. Umfang und Methode

| | |
|---|---|
| Untersucht | `src/WpfMain.cs` (6866 Zeilen, 327.157 B; 28 Typen, 259 Methodentreffer), `src/VersionInfo.cs` (6), `src/app.manifest` (24), `build.ps1` (131), `tools/make-icon.ps1` (108), `version.txt` |
| Dokumentation | `AGENTS.md`, `README.md` (DE/EN/RU), `HANDOVER.md`, `AGENT_STATUS.md`, `RELEASE_NOTES.md`, Checklisten/Audits 001–002 |
| Nicht Teil des Builds | `legacy/*` (historische WinForms/PowerShell-Fassung) — erfasst, nicht auditiert |
| Praktisch | Arbeitskopie der Release-EXE in `%TEMP%\opencode\audit003\bin`; synthetische Medien; UIA-Automation; ein Test-`ffprobe.exe` (20 s Schlaf) für den Prozesswaisen-Test |
| Nicht verändert | Produktivcode, Version, `src/VersionInfo.cs`, `version.txt`, sämtliche EXEs, Nutzerdateien; nur Auditdokumentation und `AGENT_STATUS.md` |
| Buildskript | nicht gebaut; Kollisionswächter praktisch geprüft (Release, `-Test`, falsche Version brechen vor jeder Änderung ab; Quellen/EXEs danach identisch) |

Alle 50 Prüfpunkte haben einen Status. Jeder Befund hat ID, Priorität, Codefundstelle, Ursache, Auswirkung und Nachweis.
Kein P0, kein P1.

## 2. Ergebnis im Überblick

**50 Prüfpunkte: 22 bestanden, 12 mit Befund, 14 teilweise geprüft, 2 nicht prüfbar, 0 nicht anwendbar.**

**17 eigenständige Befunde: 5 × P2, 7 × P3, 5 × P4.**

Kernfunktionen (verlustfreier Remux, Spurauswahl, externe Tonspuren, Forced-Konvertierung, UT-Extraktion, Temp+atomarer Ersatz, Quellenschutz, Pause/Abbruch) sind praktisch tragfähig. Die wichtigsten neuen Befunde betreffen einen Zähl-Race beim Laufabschluss (AUD3-001), die Dateiendungsprüfung beim Ordnerscan (AUD3-002), zwei UI-Blockaden (AUD3-010/011) und eine Prozesswaise beim Schließen während des Einlesens (AUD3-012). Die übrigen Befunde betreffen Statusmeldungen, i18n und Dokumentation.

## 3. Befundregister

### AUD3-001 — P2 — Vorzeitiger Laufabschluss bei parallelen Dateien: Zusammenfassung zählt zu wenige Dateien — **behoben in v3.65 (FIX-051)**
- **Fundstelle:** `src/WpfMain.cs` — `Arbeite` setzt `j.Status = JobStatus.Fertig` im Hintergrund-Task (3404), Zeitstempel/UT-Extraktion/Hinweis folgen erst danach (3406–3415); die UI-Buchführung (`_anzahlFertig++`, Entfernen aus `_jobs`, Slot frei) läuft im Dispatcher-Callback (3465–3488). `AktiveAnzahl()` (5452–5457) zählt nur `Aktiv`/`Pruefung`; `StarteNaechsten()` plant `Abschluss()` bei `AktiveAnzahl() == 0` (3197–3203); `Abschluss()` verwendet `_anzahlFertig` (5586–5618).
- **Ursache:** Lücke zwischen Statuswechsel auf `Fertig` (Hintergrund) und UI-Finalisierung. Ein bereits auf `Fertig` gesetztes, aber noch nicht finalisiertes Datei zählt nicht mehr als aktiv; ein anderer Callback kann den Abschluss planen, bevor alle Finalisierungen gebucht sind. Der Abschluss kann auch laufen, während ein `Fertig`-Job noch Zeitstempel/UT-Extraktion/Hinweis erledigt.
- **Nachweis:** Lauf `tests\extension` (3 Dateien, 3 parallel): 3 MP4 erzeugt, 3 Logzeilen „Fertig: …“, Abschlusszeile „Lauf beendet nach 0 s: **2 von 3** Datei(en) fertig“ (`bin\log\mkv2mp4_2026-12-14_16-14-58.log`). Andere Läufe (5×, 3×) zeigten 5/5 bzw. 3/3 — der Fehler ist zeitabhängig und reproduzierbar aufgetreten.
- **Auswirkung:** Falsche Zusammenfassung/Zähler im Protokoll und in der Statuszeile; im Extremfall Protokollspeicherung vor Abschluss der UT-Extraktion. Kein Datenverlust an der MP4.
- **Korrekturhinweis:** Abschluss erst zulassen, wenn keine Task-Finalisierung/Slot mehr offen ist (z. B. offene Finalisierungen zählen oder Statuswechsel und Buchführung im selben Dispatcher-Schritt; `_jobs.Remove`/`_anzahlFertig` als Abschlusskriterium nutzen).

### AUD3-002 — P2 — Ordnerscan erfasst auch `.mkvx`/`.mkv2` (Wildcard-Verhalten von `Directory.GetFiles`) — **behoben in v3.69 (FIX-055)**
- **Fundstelle:** `MainWindow.SucheMkv` 2457 (`Directory.GetFiles(aktuell, "*.mkv", TopDirectoryOnly)`), `EinleseArbeit` 2346 (`ErzeugeJob(f)` ohne erneute Endungsprüfung), `ErzeugeJob` 2029–2092; `DateienHinzufuegen` prüft dagegen streng auf `.mkv` (2111).
- **Ursache:** Unter .NET Framework 4.8 liefert das Muster `*.mkv` auf einem Volume mit 8.3-Namen auch Dateien, deren Endung mit `.mkv` beginnt. Praktisch geprüft: `[IO.Directory]::GetFiles(dir, '*.mkv')` in Windows PowerShell 5.1 lieferte `a.mkv`, `b.mkvx`, `d.MKV`; `c.mkv.bak` nicht. Der Ordnerscan nutzt das Ergebnis ungefiltert.
- **Nachweis:** `tests\extension` mit `a.mkv`, `b.mkvx`, `c.mkv2`, `d.mkv.bak` (alle MKV-Inhalt): Die App las 3 Dateien ein und erzeugte `a.mp4`, `b.mp4`, `c.mp4`; Log „Datei: b.mkvx … Ziel: b.mp4“, „Datei: c.mkv2 … Ziel: c.mp4“; `.mkv.bak` blieb unberücksichtigt.
- **Auswirkung:** Nicht als MKV vorgesehene Dateien werden analysiert und bei passendem Inhalt konvertiert (zusätzliche MP4s). Vorhandene MP4s werden nicht still überschrieben (Überschreibschutz greift). Kein Datenverlust beobachtet.
- **Korrekturhinweis:** Nach `GetFiles` exakt `Path.GetExtension(f)` auf `.mkv` (OrdinalIgnoreCase) filtern — zentral in `SucheMkv` und/oder `ErzeugeJob`.

### AUD3-003 — P3 — „Fertig (ohne UT)“ und „ohne Untertitelspur(en)“ trotz enthaltener/exportierter Untertitel — **behoben in v3.72 (FIX-058)**
- **Fundstelle:** `ErzeugeJob` 2086 und `Starten` 3059–3063 zählen jede Untertitelspur der Quelle in `j.Untertitel`; `Texte.Status` 555–557 zeigt bei `untertitel > 0` „Fertig (ohne UT)“; `Arbeite`-finally 3477 und `Texte.AbschlussLinks` 514–525 („ohne Untertitelspur(en)“); `HinweisAuswahl` 5254–5273 überspringt extrahierte Untertitel (5262).
- **Nachweis:** `multi.mkv` (2 SRT, davon 1 forced) → MP4 enthält `mov_text` mit `forced=1`; Protokoll endet dennoch mit „1 von 1 Datei(en) fertig, **1 ohne Untertitelspur(en)**“. `ui_extract`: SRT zusätzlich als `multi.deu.2.srt` exportiert, wieder Meldung „1 ohne Untertitelspur(en)“. Die Untertitelspur ist im MP4 nachweislich vorhanden (ffprobe).
- **Auswirkung:** Irreführende Statuszelle/Tooltip/Zusammenfassung; ein Nutzer hält enthaltene Untertitel für fehlend.
- **Korrekturhinweis:** Getrennt zählen, ob Untertitel in die MP4 übernommen oder exportiert wurden; „ohne UT“ nur bei tatsächlich nicht übernommenen/gescheiterten Untertiteln.

### AUD3-004 — P3 — Paralleleinstellung während eines Laufs wirkungslos; Anzeige „Aktiv: 3/1“ — **behoben in v3.72 (FIX-058)**
- **Fundstelle:** `CmbParallel` wird nach Initialisierung (1741–1742) nie gesperrt; `ParallelAnzahl()` 2779–2785 wird nur in `Starten` 3113 und `PauseUmschalten` 5447–5449 verwendet; `StarteNaechsten` 3145–3232 prüft die eingestellte Parallelität nicht. `StatistikAktualisieren` 2689 zeigt `z.Aktiv / ParallelAnzahl()`.
- **Nachweis:** UIA-Lauf mit 6 × 114,8 MB: Start mit 3, danach ComboBox auf „1“ (Auswahl gelesen: `1`). Messreihe: „Fertig: 0 | **Aktiv: 3/1** | Wartend: 3“ → „Fertig: 3 | **Aktiv: 3/1** | Wartend: 0“ → „Fertig: 6 | Aktiv: 0/1“.
- **Auswirkung:** Laufende und nachrückende Dateien halten die ursprüngliche Parallelität; Anzeige widerspricht der Einstellung; höhere CPU-/IO-Last als gewählt. Kein Datenverlust.
- **Korrekturhinweis:** Auswahlfeld während des Laufs sperren oder Scheduler bei jedem Start `AktiveAnzahl() >= ParallelAnzahl()` berücksichtigen.

### AUD3-005 — P3 — Verworfene Tonspuren erscheinen nicht im Job-Hinweis/Zusammenfassung — **behoben in v3.72 (FIX-058)**
- **Fundstelle:** `Texte.Verworfen` 534–544 kennt nur Untertitel, Video, Daten; `HinweisAuswahl` 5254–5273 wertet nur diese Typen aus; `ErzeugeJob`/`Log` warnen nur beim Einlesen („Spurauswahl: … nicht MP4-faehig“).
- **Nachweis:** `pcm.mkv` (h264 + `pcm_s16le`) mit `-alle`: MP4 enthält nur `h264` (Audio verworfen). Log: „Fertig: pcm.mkv …“ ohne Hinweis, „Lauf beendet nach 0 s: **1 von 1 Datei(en) fertig**“, keine Verwurf-Meldung. Gleiches gilt bei manueller Abwahl einer Audiospur im Spurdialog.
- **Auswirkung:** Nach Bestätigung/`-alle` fehlt die dauerhafte Rückmeldung, dass eine Tonspur nicht übernommen wurde; nur die Einlese-Warnung im Protokoll erinnert daran.
- **Korrekturhinweis:** Verworfene/inkompatible Tonspuren in `Verworfen`/`HinweisAuswahl` und ggf. Statuszelle aufnehmen.

### AUD3-006 — P3 — Erste Untertitelspur im MP4 wird zusätzlich `default=1` (Quelle `default=0`) — **dokumentiert in v3.73 (FIX-059), FFmpeg-Muxer-Einschränkung**
- **Fundstelle:** `Dispositionen` 4768–4787 setzt für die forced-Spur `forced`; mov-Muxer setzt beim ersten Untertitelstream dennoch `default=1`.
- **Nachweis:** `multi.mkv`: SRT-Vorlage `disposition:forced=1, default=0`; `multi.mp4`: `mov_text` mit `forced=1, **default=1**`. Minimaler Direktaufruf mit ffmpeg 9.1 (`-map 0:s:1 -c:s mov_text -disposition:s:0 forced`) und auch `-disposition:s:0 0` ergab ebenfalls `default=1` — Verhalten des FFmpeg-Muxers, nicht der App-Logik; die App überträgt die Default-Kennzeichnung aber nicht wie dokumentiert.
- **Auswirkung:** Player können die Forced-Untertitelspur automatisch aktivieren, obwohl sie in der Quelle nicht als Standard markiert war; Abweichung von „Standardkennzeichnung übertragen“.
- **Korrekturhinweis:** FFmpeg-Optionen/Muxer-Verhalten prüfen (z. B. `-default_mode`, Nachbearbeitung) oder Einschränkung dokumentieren und testsichern.

### AUD3-007 — P3 — Englische Oberfläche im Spurdialog und in Dateiinformationen nur teilweise englisch — **behoben in v3.73 (FIX-059)**
- **Fundstelle:** `Spur.KompatibilitaetText` 143–151 („Kompatibel“/„Inkompatibel: “), `Helfer.SpracheName` 970–986 („Deutsch“, „Englisch“ …), `Bezeichnung` 4679–4690 („Video/Audio/Untertitel/Anhang/Daten“), `Details` 4661 („Kanäle“), `IstKompatibel` 4385–4432 (deutsche Gründe), `DateiInfoZeigen` 5719–5747 („Datei:“, „Pfad:“, „Größe:“, „Laufzeit:“ …).
- **Nachweis:** `-sprache en`, `multi.mkv`, Spurdialog per UIA gelesen: Spalten/Bedienelemente englisch, Zeilen aber „Video 1 … | **Kompatibel**“, „**Untertitel 1** … | **Inkompatibel: Untertitel-Codec 'subrip' passt nicht in MP4**“; Sprachspalten „Deutsch“, „Englisch“.
- **Auswirkung:** Gemischte Sprache in der englischen Oberfläche; Verstoß gegen die DE/EN-Paar-Regel in `AGENTS.md`.
- **Korrekturhinweis:** Dynamische Texte (Spurname, Gründe, Typbezeichnungen, Dateiinfo-Labels) in `Texte` mit DE/EN-Paar überführen.

### AUD3-008 — P3 — Sensible Angaben in `AGENT_STATUS.md` — **behoben in v3.73 (FIX-059)**
- **Fundstelle:** `AGENT_STATUS.md` Zeilen 80 und 378 (private IPv4-Adresse und UNC-/NAS-Freigabename), Zeilen 157 und 607 (lokaler Laufwerkspfad auf einem externen Laufwerk); weitere ältere Belege mit Laufwerkspfaden in `MKV-MP4-AUDIT-001.md`, `MKV-MP4-FIX-034-CHECKLISTE.md`, `MKV-MP4-FIX-050-CHECKLISTE.md`.
- **Ursache:** Ältere Belegeinträge wurden nicht anonymisiert.
- **Auswirkung:** Verstoß gegen die harte Regel in `AGENTS.md` („Keine sensiblen Daten ins Repo: keine IP-Adressen, Benutzernamen, lokalen Pfade, Tokens“). Kein Laufzeitfehler.
- **Korrekturhinweis:** Belegstellen durch Platzhalter ersetzen (`<NAS-Quelle>`, `<lokaler Ordner>`); im Audit nicht behoben (Auftrag: keine Fehlerbehebung).

### AUD3-009 — P3 — `HANDOVER.md` inhaltlich veraltet und in DE/EN widersprüchlich — **behoben in v3.73 (FIX-059)**
- **Fundstelle:** `HANDOVER.md` Zeile 1 („v3.50 / FIX-036“), 12 („v3.43 veröffentlicht (v3.44–v3.50 vorbereitet …)“), 113 (EN: „v3.07 released“), 115 („target folder optional (then flat)“), 129–133 („Video packet count identical, duration within ±0.5 s; otherwise error“, „Subtitles: not copied“, „Extra video tracks: only the first one is kept“). Letzte Änderung: Commit `ebf1405` (2026-12-04, v3.50) — 10 Versionen alt.
- **Auswirkung:** Falsche Übergabeinformationen für neue Sitzungen (Prüfung als Fehler statt Warnung, Untertitel/Forced, Videospur-Übernahme, Zielordner, Architektur/Stand). AUD2-009 war als behoben geführt; der HANDOVER-Teil ist erneut/weiter offen.
- **Korrekturhinweis:** HANDOVER DE/EN auf v3.64 bringen oder als historisches Dokument kennzeichnen und auf `AGENT_STATUS.md`/README verweisen.

### AUD3-010 — P2 — Drag-and-drop-Einlesen führt die Ordnersuche synchron im UI-Thread aus — **behoben in v3.69 (FIX-055)**
- **Fundstelle:** `OnDrop` 1983–2020 (WPF-UI-Event): pro Ordner `SucheMkv` 2005 (BFS, `Directory.GetFiles/GetDirectories`, keine Tiefenbegrenzung, kein Abbruch), erst danach `DateienHinzufuegen` 2019 startet die Analyse asynchron.
- **Ursache:** Die bei AUD-003 behobene Asynchronität wurde nur für `Einlesen(bool)` eingeführt; der Drop-Pfad nutzt weiterhin die synchrone Suche auf dem UI-Thread.
- **Auswirkung:** Oberfläche friert beim Ziehen großer oder langsam erreichbarer Ordner (Netzwerk/verschachtelte Bäume) ein; kein Fortschritt/Abbruch. **Codebefund**, nicht mit Netzwerkordner praktisch gemessen (keine Testumgebung).
- **Korrekturhinweis:** Ordnersuche im Drop-Pfad in `Task.Run` mit `_einleseId`/Cancellation und Übernahme über Dispatcher ausführen.

### AUD3-011 — P2 — Synchrone `ffprobe`-Analysen im UI-Thread (Audiodateien hinzufügen, Dateiinformationen) — **behoben in v3.70 (FIX-056)**
- **Fundstelle:** `SpurDialog.AudiodateienHinzufuegen` 6058–6151: pro Datei `MainWindow.AnalysiereAudioDatei` 6111 → `Helfer.Run` mit 60-s-Timeout (4558) auf dem UI-Thread, nur Cursor „Wait“, kein Abbruch; `DateiInfoZeigen` 5695–5752: `Analysiere` 5703 und `DauerErmitteln` 5724 synchron auf dem UI-Thread (Timeout je 60 s).
- **Auswirkung:** Bei langsamen/Netzwerk- oder hängenden Dateien friert die Oberfläche bis zu 60 s je Datei (bzw. 120 s bei Dateiinfo), auch bei Mehrfachauswahl von Audiodateien. **Codebefund** (mit lokalen Dateien jeweils < 1 s, daher nicht als Blockade gemessen).
- **Korrekturhinweis:** Analyse in `Task.Run` auslagern, Abbruch/Effekt-Hinweis vorsehen; Ergebnisse über Dispatcher einsammeln.

### AUD3-012 — P2 — Schließen während des Einlesens lässt `ffprobe`-Prozesse verwaisen — **behoben in v3.67/v3.68 (FIX-053/FIX-054)**
- **Fundstelle:** `OnClosing` 5762–5790: `AudioPruefungBeenden()` wird gerufen, `Helfer.Prozesse` aber nur innerhalb `Abbrechen()` (5484–5488), das bei `_laeuft == false` nicht läuft. `Helfer.Run` registriert Prozesse ohne Laufkontext in `Helfer.Prozesse` (1028); `Analysiere`/`Probe` 4376–4378 laufen beim Einlesen mit `kontext == null` (2316, 2346); `AudioStichprobe` hat eigene Liste.
- **Nachweis:** Separate EXE-Kopie mit Test-`ffprobe.exe` (schläft 20 s) im selben Ordner; `-quelle tests\slowscan`: vor Schließen 1 `ffprobe` (PID 37260); `CloseMainWindow` → App beendet (`True`); 500 ms später lebte PID 37260 unverändert weiter; manuell beendet. (Testwerkzeug und Prozess danach entfernt.)
- **Auswirkung:** Verwaiste `ffprobe`-Prozesse lesen Quellen weiter bzw. können auf Netzwerkfreigaben lange hängen; der 60-s-Timeout im beendeten Elternprozess greift nicht mehr. Kein Datenverlust.
- **Korrekturhinweis:** In `OnClosing` `Helfer.Prozesse` (und Task-Kontext) in allen Pfaden beenden und auf Exit warten; Einlese-Task abbrechbar machen.

### AUD3-013 — P4 — Toter Code und unvollständige Prozessabmeldung — **behoben in v3.73 (FIX-059)**
- **Fundstelle/Funde:** `MainWindow._prozesse` (1630) und `_prozessLock` (1641) werden nie befüllt; in `ExtrahiereUntertitel`-finally (3667) wird `lock(_prozessLock){ _prozesse.Remove(p); }` aufgerufen statt `kontext.ProzessEntfernen(p)`. Der UT-ffmpeg bleibt dadurch in `LaufKontext._prozesse` bis Laufende registriert (bereits disposte Referenz; `Abbrechen()` fängt die Ausnahme in `catch { }`). Weitere tote/unbenutzte Elemente: `_fertigBytes` (1651; nur geschrieben 2224/3096/3476/5474, nie gelesen), CLI-Parameter `-ziel` (6838; Konstruktorparameter 1721 ungenutzt), `Protokoll.Fehler` (nie gelesen), `ProtokollZeile.AusZeile` 6405 (nie aufgerufen), `Texte.KeineDateiGewaehlt` 474 (seit FIX-050 unbenutzt), `Spur.Handler` 64/4477/4602/6016 (nur geschrieben/kopiert), `Job.Temp` 703/3303 + `TempLoeschen(Job)` 3732 (ungenutzt), Platzhalter `$BEREIT$` 1718 und `$INFOMKV$`/`$INFOHINT$`/`$EXP$`/`$EXPHINT$` ohne Vorkommen im XAML.
- **Auswirkung:** Keine Laufzeitfehler in den Tests; erschwert Wartung, geringer Ressourcen-/Hygiene-Rest bis Laufende.
- **Korrekturhinweis:** `kontext.ProzessEntfernen(p)` in `ExtrahiereUntertitel` nutzen; tote Felder/Methoden entfernen.

### AUD3-014 — P4 — `TempLoeschen` wiederholt nicht, obwohl der Kommentar es ankündigt — **behoben in v3.73 (FIX-059)**
- **Fundstelle:** Kommentar 3729–3731 („Windows gibt die Handles beendeter Prozesse kurz verzögert frei -> kurz erneut versuchen“), Implementierung 3739–3752 löscht genau einmal und protokolliert nur eine Warnung.
- **Nachweis:** Code; in allen praktischen Abbrüchen/Fehlern keine Reste beobachtet.
- **Auswirkung:** Bei Virenscanner/Indexer oder verzögerter Handle-Freigabe kann eine `.mkv2mp4-part` liegen bleiben (Speichermüll, kein Datenverlust); Hinweis nur im Protokoll.
- **Korrekturhinweis:** Implementierung an Kommentar angleichen (kurzer Retry) oder Kommentar korrigieren.

### AUD3-015 — P4 — Während des Einlesens hinzugefügte Dateien können durch die Scan-Übernahme verworfen werden — **behoben in v3.69 (FIX-055), Restpunkt in v3.70 (FIX-056)**
- **Fundstelle:** `DateienHinzufuegen` 2124 (`int id = _einleseId;`) teilt sich die ID mit `Einlesen` 2310–2316; `EinlesenUebernehmen` 2365–2366 leert `_jobs` und `_alleJobs`. Läuft `HinzugefuegtUebernehmen` (2135–2138) vor `EinlesenUebernehmen`, werden die hinzugefügten Einträge gelöscht.
- **Nachweis:** Code; nicht praktisch reproduziert (enges Zeitfenster).
- **Auswirkung:** Einträge verschwinden aus der Liste (Dateien unangetastet); inkonsistenter Zustand. Kein Datenverlust.
- **Korrekturhinweis:** Eigene Einlese-ID für Add-Läufe oder Zusammenführen statt Leeren; Drop/Dateiauswahl während `_einleseLaeuft` puffern.

### AUD3-016 — P4 — `-autostart` mit ungültigem Quellordner startet späteren manuellen Scan unerwartet — **behoben in v3.66 (FIX-052)**
- **Fundstelle:** `Loaded` 1850–1854 setzt `_startNachEinlesen = true` vor `Einlesen(false)`; `Einlesen` 2303–2308 kehrt bei ungültigem Ordner ohne Rücksetzen zurück; `EinleseUebernehmen` 2395–2399 startet dann bei irgendeinem späteren erfolgreichen Einlesen automatisch.
- **Nachweis:** Code.
- **Auswirkung:** Bei Aufruf mit `-autostart` und ungültigem Pfad beginnt ein später manuell ausgelöster Scan ohne „Start“-Klick zu konvertieren. Kein Datenverlust (Überschreibschutz/Fragen bleiben).
- **Korrekturhinweis:** Flag bei fehlgeschlagenem `Einlesen` zurücksetzen.

### AUD3-017 — P4 — Portable-/Schreibfehler-Randfälle ohne Hinweis — **behoben in v3.73 (FIX-059)**
- **Fundstelle:** `Helfer.LetzterOrdnerMerken` 922–930 verschluckt Schreibfehler leer (Regel `AGENTS.md`: fehlende Schreibrechte → verständlicher Hinweis); `Helfer.ProgrammOrdner` 902 fällt auf `Directory.GetCurrentDirectory()` zurück (Regel: keine Abhängigkeit vom Arbeitsverzeichnis; nur theoretischer Fallback, `BaseDirectory` ist regulär gesetzt); `Protokoll.SpeichereFfmpegAusgabe` 6592 gibt bei Fehler still `null` zurück.
- **Auswirkung:** Nutzer erfährt nicht, dass `lastdir.txt`/Diagnosedatei nicht gespeichert wurden; im Fallback theoretisch cwd-Abhängigkeit. Kein Datenverlust.
- **Korrekturhinweis:** Fehler in `lastdir`/Diagnosedatei ins Fensterprotokoll schreiben; `ProgrammOrdner`-Fallback ohne cwd (z. B. leerer Pfad mit Fehlerbehandlung).

## 4. Nachprüfung AUDIT-001 und AUDIT-002

### AUDIT-001 (8 Befunde)

| Befund | Stand 3.64 | Beleg |
|---|---|---|
| AUD-001 P0 Überschreiben/Abbruch | **behoben** | Temp + `File.Replace`/Fallback; praktisch: Abbruch während Überschreiben (Part-Datei erkannt) → alte MP4 SHA-256-identisch, 0 Reste |
| AUD-002 ffprobe ohne Timeout | **behoben** | `Helfer.Run` 60.000 ms (1007–1050), Paketwächter (`ZaehlePakete` 5138–5152); verbleibende Prozesswaise beim Schließen siehe AUD3-012 |
| AUD-003 Einlesen blockiert UI | **behoben (Kern), neue gleichartige Funde** | `Einlesen` → `Task.Run` 2299–2317; aber `OnDrop` synchron (AUD3-010) und Audio-/Dateiinfo-Analysen synchron (AUD3-011) |
| AUD-004 `ffmpeg_*.txt` ohne Rotation | **behoben** | `Protokoll.Aufraeumen` 6656–6678 begrenzt auf 20; nur Code geprüft, Grenze nicht praktisch erreicht |
| AUD-005 totes Feld `AudioFehler` | **behoben** | Feld nicht mehr vorhanden (`Select-String` ohne Treffer) |
| AUD-006 README-Fortschritt veraltet | **behoben** | README EN 97 / DE 302 „70–100 % Zielprüfung“ deckt sich mit `PruefePakete` 4980–5016 |
| AUD-007 Status „Bereit“ statt „Nichts zu tun“ | **behoben** | `Starten` 2985–2991 setzt `NichtsZuTun`/`NichtsZuTunVorhanden` |
| AUD-008 6 Prozesse je Datei | **behoben** | `PruefeAudio` 4013–4096 nutzt nur Dekodier-Stichproben (max. 3 je Datei); Log 3 Stichproben |

### AUDIT-002 (15 Befunde + V01–V04)

| Befund | Stand 3.64 | Beleg |
|---|---|---|
| AUD2-001 Temp-Rest nach Abbruch | **behoben** | Temp lokale Task-Variable + `finally` 3463; Abbruchtest: 0 Reste |
| AUD2-002 Doppelte Einreihung | **behoben** | `Einreihen` 3119–3127 mit Duplikatschutz; `WarteschlangeEntfernen` 3131–3143 |
| AUD2-003 Beschädigte Quelle „Fertig“ | **behoben** | Prüfwarnung als `PruefWarnung`/Hinweis + Abschlusszähler; Test: „Dauer weicht ab: 6,021 → 0,214 - MP4 bleibt erhalten“, „1 mit Pruefwarnung“ |
| AUD2-004 Doppelter Forced-Dialog | **behoben** | `StarteNaechsten` 3150–3151 prüft `_forcedFrageOffen`; `ForcedPruefen` 5396–5398 |
| AUD2-005 Direktstart beim Einlesen | **behoben** | `SpurenWaehlen` 5292–5297 prüft `_einleseLaeuft` |
| AUD2-006 Codec-Abweichung bei Konvertierung | **behoben** | `PruefePakete` 4967–4968 erwartet `mov_text` bei `Konvertieren`; Multi-Test bestandene Prüfung |
| AUD2-007 UT-Extraktion TOCTOU | **behoben** | Eigene GUID-Temp + `UntertitelBereitstellen` 3675–3703 (`File.Move` ohne Überschreiben, Nummerierung); Test: `multi.deu.srt` = „ALT“ unverändert, neue `multi.deu.2.srt` mit korrektem Inhalt |
| AUD2-008 Zwei Klicks beim Schließen | **behoben** | `_schliessenNachAbbruch` + `Close()` 5560–5564; Schließen während Remux beendet Prozess |
| AUD2-009 Doku-Widersprüche | **teilweise / wieder offen** | README/AGENTS/AGENT_STATUS weitgehend aktuell; **HANDOVER.md weiterhin v3.50/teils v3.07 (AUD3-009)**, sensible Daten in AGENT_STATUS (AUD3-008) |
| AUD2-010 toter `Aufraeumen(Job)` | **behoben** | Methode nicht mehr vorhanden; neue tote Elemente AUD3-013 |
| AUD2-011 unbegrenzte Wartezeit | **behoben (Code)** | Watchdogs `StarteFfmpeg` 4270–4286/4322–4345 und `ExtrahiereUntertitel` 3590–3633 (10 min Inaktivität); kein echter Hänger praktisch erzeugt |
| AUD2-012 `Helfer.Q` | **behoben** | 932–955 verdoppelt Backslashes vor Quote/Ende |
| AUD2-013 Protokoll-Race | **behoben** | `GespeichertBis = Math.Min(Puffer.Count, GespeichertBis + index)` 6537 mit tatsächlich geschriebener Zeilenzahl |
| AUD2-014 Wartbarkeit | **dokumentiert, unverändert** | weiterhin eine Datei, jetzt 6866 Zeilen; P4 bleibt |
| AUD2-015 Forced nur Bildformate | **behoben** | `ForcedPruefen`/`ErzeugeJob` 2068–2078 umfasst jede inkompatible Spur mit `Forced`/`ForcedVerdacht`; PGS-Pfad im Code vorhanden (praktisch nicht erneut getestet) |

**V01–V04** sind in AUD2-007, AUD2-004, AUD2-005 und AUD2-011 aufgegangen; dort mitgeführt.

## 5. Praktische Prüfungen und Messwerte

Testmedien (synthetisch, `%TEMP%\opencode\audit003`): `multi.mkv` 2,76 MB (2×h264, AAC/AC3/MP3, 2 SRT, 2 Kapitel, Titel, 12 s), `single.mkv` 1,07 MB (6 s), `gross.mkv` 114,77 MB (90 s 720p), `ext.mka` (AAC+AC3, 12 s), `kaputt_single.mkv` 40 KB, `keinvideo.mkv` 50 KB, `pcm.mkv` 613 KB.

| Prüfung | Ergebnis |
|---|---|
| Multi-Spur-Remux | MP4: 2 Video + 3 Audio + `mov_text` (forced) + Kapitel; Streamhashes (SHA-256 je Elementarstrom, `streamhash`) für Video 1/2 und Audio 1/2/3 **identisch**; Bitrate/Auflösung/Frame Rate/Raster unverändert; 12,000 s |
| Metadaten | Sprachtags deu/eng/fra, `handler_name` = Titel, Default der Quelle (Audio 1 deu) erhalten; MP4-Titel `Multi Test`; 2 Kapitel; Dateizeitstempel der MKV gesetzt |
| Untertitel | Forced-SRT → `mov_text`, Inhalt „Forced line“ und Zeit 2–5 s korrekt; SRT-Export: vorhandene `multi.deu.srt` („ALT“) unverändert, `multi.deu.2.srt` (96 B) korrekt |
| Externe Audiodateien | `ext.mka` mit 2 Spuren hinzugefügt (UI: „2 Audiospuren hinzugefügt“); MP4: Video 6,0 s + 3 Audio (6,0 s deu AAC, 12,0 s fra AAC `ExtTitel`, 12,0 s deu AC3 `ZweitTitel`); kein `-shortest` |
| Vorhandene MP4 (`-behalten`) | Sentinel unverändert, 0 Temp-Dateien |
| Überschreiben (`-ueberschreiben`) | Sentinel durch gültiges MP4 ersetzt; 0 Sicherungsreste |
| Abbruch beim Überschreiben | Part-Datei nach 0,53 s erkannt, Schließen; Prozess nach 1,01 s beendet; alte 114.769.461 B MP4 byte-identisch; 0 `.part`, 0 `-alt` |
| Hardlink self/cross | self: Ziel=Quelle → Größe/Hash unverändert; cross: `a.mp4` Hardlink auf `b.mkv` → `a.mkv` blockiert („Zieldatei ist gleichzeitig Quelldatei: a.mp4 (Quelle: b.mkv)“), `b.mkv` unverändert, `b.mp4` erzeugt; `a.mp4` weiterhin MKV (Magic `1A45DFA3`) |
| Abgeschnittene Quelle | `kaputt_single.mkv` → MP4 0,214 s statt 6,021 s; Prüfung warnt („Dauer weicht ab: 6,021 → 0,214 - MP4 bleibt erhalten“), Zusammenfassung „1 mit Pruefwarnung“ |
| Keine Videospur | `keinvideo.mkv` → Fehler, keine MP4, kein Lauf-Log (Job bleibt als Fehler in der Liste) |
| PCM-Tonspur + `-alle` | MP4 nur h264; Audio verworfen; **AUD3-005** (kein Job-Hinweis) |
| Endungstest `.mkvx`/`.mkv2` | 3 statt 1 Datei eingelesen, `b.mp4`/`c.mp4` erzeugt (**AUD3-002**) |
| Rekursiv + Junction | Baum `a.mkv`, `unter\b.mkv`, `unter\deep\c.mkv`, Junction `unter\loop` → 3 MP4 an den richtigen Orten; Log „1 Verknuepfung(en) nicht verfolgt (Zyklusschutz)“ |
| Parallel 3 + Pause | 5×114,8 MB: Pause bei 3 aktiv → „Fertig: 3, Aktiv: 0/3, Wartend: 2“, 3 MP4; Fortsetzen → „5 von 5“, 5 MP4, 0 Reste |
| Abbruch + Neustart | 2×114,8 MB: Abbruch → beide „Bereit“, 0 MP4, 0 `.part`, 0 ffmpeg; erneutes Start → „2 von 2 fertig“, 2 MP4 |
| Parallelitätsänderung im Lauf | ComboBox 3→1: Anzeige „Aktiv: 3/1“, danach weiter 3 parallel (**AUD3-004**) |
| Overlay/Buttons | DE „Tonspuren hinzufügen/ auswählen“ / EN „Add/ select audio tracks“; Overlay DE/EN; Mausbewegung (>150 ms nach Klick) schließt; erneuter Klick zeigt; 760 logisch (1330×658 physisch) Buttonbreite 456 physisch = 260 logisch |
| Schließen während Scan | Test-`ffprobe` (20 s) überlebte App-Ende um >500 ms (**AUD3-012**) |

### Messwerte

| Vorgang | Wert |
|---|---|
| Programmstart bis Hauptfenster (UIA, 175 %, lokale Platte) | **383 ms** |
| Einlesen 1 Datei (1,0–2,6 MB) | ~85–90 ms (Logzeitpunkte) |
| Single-Remux 1,0 MB | Umwandlung 0,1 s, Prüfung 0,2 s; Gesamt bis Log 1,31 s |
| Remux 114,8 MB (720p, 90 s) | Umwandlung **0,4 s**, Prüfung **0,3 s**; Gesamt bis Log **1,54 s**; MP4 1,17 s nach Start |
| Speicher/CPU single 114,8 MB | max. WorkingSet **132,1 MB**, CPU **594 ms** |
| 3 parallel × 114,8 MB | Gesamt bis Log **1,41 s** (Umwandlung je 0,2–0,4 s); max. WorkingSet **141,1 MB**; CPU **781 ms**; max. 4 ffmpeg-Prozesse (3 Remux + Audio-Prüfung) |
| Audio-Schnellprüfung | 82–214 ms, 2–3 Stichproben je Datei |
| Paketprüfung | 0,2 s (1 MB) bis 0,3 s (114,8 MB) |
| UI-Skalierung | 175 % (Fenster 1435×728 physisch für 820×416 logisch) |
| Temp-Reste nach Abbruch/Fehler | 0 `.mkv2mp4-part`, 0 `.mkv2mp4-alt` in allen Tests |

## 6. Duplikations-Audit, Build und Bestand

- **jscpd 5.4.3**, `--min-lines 4 --min-tokens 60`:
  - Produktivcode (`src`, csharp): 1 Datei, 6866 Zeilen, 46.391 Tokens, **0 Klone**.
  - Gesamtrepo (csharp+powershell ohne `dist/`, `1Ausgabe/`): 7 Dateien, 8744 Zeilen, **5 Klone** (46 Zeilen = 0,53 %): 4 C#-Klone (41 Zeilen) und 1 PowerShell-Klon (5 Zeilen), alle ausschließlich in `legacy/` (C#-Klone `legacy/Mkv2Mp4.winforms.cs` ↔ `src/WpfMain.cs`/innerhalb legacy; PS-Klon innerhalb `legacy/mkv2mp4-gui.ps1`). Keine neuen Klone im aktiven Code.
- **Buildskript:** `build.ps1` prüft Version und Kollision vor BOM-Schreiben/VersionInfo (§43–50); `-Test` schreibt nur `dist\test`. Praktisch: `build.ps1` (Release 3.64) → Exit 1, Kollision; `-Test` → Exit 1, Kollision `dist\test\mkv2mp4_v3.64_test.exe`; `-Version 3.63` → Exit 1, Abweichung `version.txt`. Danach `src\WpfMain.cs`, `src\VersionInfo.cs`, `src\app.ico`, `version.txt` SHA-256-identisch, 0 neue EXEs.
- **Versionskonsistenz:** `version.txt` = `3.64`; `src/VersionInfo.cs` = 3.64.0.0; `1Ausgabe\mkv2mp4_v3.64.exe` 782.336 B, Dateiversion 3.64.0.0, SHA-256 `5A2D7F1D0028CA14376FBE40DBD8E0C2482594B67B6DDA5EF550483830BF469C`.
- **EXE-Bestand:** 13 EXEs (dist: 3.59–3.64; dist\test: 3.62–3.65; 1Ausgabe: 3.54–3.64) vor und nach dem Audit byte-identisch (Startliste `%TEMP%\opencode\audit003\exe_start.csv`). Keine EXE geändert, überschrieben oder gelöscht.
- **Git:** HEAD = origin/main = `0bc45f8f1b945ae57725546387408d953f15f901`; keine Workflows auf `origin/main` (`.github/` fehlt, API 404) → Push löst keine GitHub Actions aus. `gh api repos/immerzu/mkv2mp4/actions/permissions`: `enabled=true`, aber ohne Workflowdateien kein Lauf. Kein Tag/Release/Force-Push.

## 7. Online-Primärquellen (Abruf 2026-12-14)

| Quelle | Erkenntnis | Relevanz |
|---|---|---|
| <https://ffmpeg.org/security.html> | Fix-Historie: 9.0 listet u. a. CVE-2026-8461, -12706, -30997/98/99, -66038, -70629/31; 8.1.2/8.0.3/7.1.2/… mit Backports; keine 9.1-Sektion (Stand Abruf) | Verwendet wird `ffmpeg`/`ffprobe` **9.1-full_build (gyan.dev)** — neuer als 9.0; Sicherheitsupdates bleiben Aufgabe des Nutzers (portable Binärdateien liegen außerhalb des Repos). Keine eigene Schwachstellenanalyse; kein Nachweis einer Betroffenheit. |
| <https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew> | `ReplaceFile` ersetzt atomar, übernimmt Attribute/ACLs; Backup-, ersetzte und Ersatzdatei müssen auf demselben Volume liegen | Deckt `BereitstellenKern` ab: Temp liegt im Zielordner (gleiches Volume), `File.Replace(temp, ziel, sicherung, true)` + Fallback. |
| Lokale Primärhilfe `ffmpeg -h full` (9.1) | `-default_mode` (infer/infer_no_subs/passthrough, Default passthrough); `-disposition` | Erklärt/relativiert AUD3-006; direkter ffmpeg-Test zeigt `default=1` beim ersten Untertitelstream. |

Keine kostenpflichtige Websuche verwendet; nur direkte Seitenabrufe und lokale Werkzeughilfen.

## 8. Offene Prüfgrenzen und theoretische Risiken

- **Nicht prüfbar:** voller Datenträger, fehlende Schreibrechte, Netzwerkabbruch während der Konvertierung, echtes NAS/SMB/UNC-Verhalten, HDR-Material, Kodi-Wiedergabe, Symlink-Ziele ohne entsprechende Rechte/Umgebung.
- **Teilweise:** Verlustfreiheit praktisch nur für h264 + AAC/AC3/MP3 + mov_text belegt; HEVC/AV1/VP9/FLAC/Opus/ALAC/DTS/truehd-Ablehnung nur Code/Doku. PGS/VobSub-Forceddialog nicht praktisch erneut getestet. Zeitversatz/Default-Änderung an externen Spuren nur Code. Rotationsgrenzen (20 Dateien/5 MB) nicht praktisch erreicht. Keine mehreren Programminstanzen parallel getestet (nur Codeanalyse; Temp-Namen enthalten PID+GUID, `File.Move`/`File.Replace` schützen vor stillem Ersetzen).
- **Theoretische Risiken (Code, nicht reproduziert):** unerwartete Ausnahme in `EinleseArbeit` außerhalb des `SucheMkv`-try (2326–2350) lässt `_einleseLaeuft=true` und den Auftrag ohne UI-Rückmeldung zurück (Neu-Einlesen möglich); `DateiInfoZeigen`/`AudioHinzufuegen` blockieren UI (AUD3-011); lange Pfade >260 Zeichen nur über Manifest/Windows-Einstellung, nicht getestet.
- **Bekannte Einschränkung:** Overlay schließt erst bei Mausbewegung >150 ms nach Klick (Selbstschutz); eine Bewegung innerhalb der Sperre wird erst mit der nächsten Bewegung ausgewertet (wie in FIX-050 dokumentiert).

## 9. Priorisierte Korrekturempfehlung

1. **AUD3-001 (P2)** — Laufabschluss/Fertig-Zählung race-frei machen (verhindert falsche „x von y“-Meldungen und voreilige Protokollspeicherung).
2. **AUD3-002 (P2)** — Endungsfilter `.mkv` exakt anwenden (verhindert Verarbeitung fremder `.mkvx`/`.mkv2`-Dateien).
3. **AUD3-012 (P2)** — `ffprobe`-Prozesse beim Schließen immer beenden (keine Prozesswaisen).
4. **AUD3-010 (P2)** — Ordnersuche beim Drag-and-drop asynchron.
5. **AUD3-011 (P2)** — Audio-Analyse/Dateiinfo asynchron mit Abbruch.
6. **AUD3-003/004/005 (P3)** — Statusmeldungen (UT-Zählung, verworfene Tonspuren) und Parallelitätsanzeige/Scheduler korrigieren.
7. **AUD3-006/007 (P3)** — Forced-Default-Verhalten prüfen/dokumentieren; englische Oberfläche vollständig lokalisieren.
8. **AUD3-008/009 (P3)** — `AGENT_STATUS.md` anonymisieren, `HANDOVER.md` aktualisieren.
9. **AUD3-013…017 (P4)** — toten Code bereinigen, Prozessabmeldung im UT-Pfad, Temp-Retry, Einlese-Races und Portable-Randfälle härten.

## 10. Nachweise und Unveränderlichkeit

- Testskripte: `%TEMP%\opencode\audit003\audit_lib.ps1`, `run_cli.ps1`, `ui_probe.ps1`, `ui_tests.ps1`, `ui_retest.ps1`, `ui_extract.ps1`, `ui_extern.ps1`, `ui_parallel_limit.ps1`, `ui_restart.ps1`, `ui_en_tracks.ps1`; Test-`ffprobe`-Quelle `fake_ffprobe.cs` (nur Testordner).
- Testläufe/Logs: `%TEMP%\opencode\audit003\bin\log\mkv2mp4_2026-12-14_*.log` (u. a. 16-03-41 multi, 16-04-02 single, 16-04-14 ueberschreiben, 16-04-18 hardlink_cross, 16-04-26 kaputt_single, 16-04-30 pcm, 16-05-45 ui_parallel, 16-09-32 ui_extract, 16-11-33 ui_extern, 16-14-58 extension mit „2 von 3“).
- Testdaten/EXE-Kopien ausschließlich unter `%TEMP%\opencode\audit003`; alle Testprozesse beendet, Testmedien/-ordner und Test-EXE-Kopie nach Abschluss entfernt; Skripte und Logs (`bin\log\`) als Nachweise dort belassen (die unveränderte `1Ausgabe\mkv2mp4_v3.64.exe` bleibt bestehen).
- **Unverändert:** `src/WpfMain.cs`, `src/VersionInfo.cs`, `src/app.manifest`, `build.ps1`, `tools/make-icon.ps1`, `version.txt`, `README.md`, `AGENTS.md`, `HANDOVER.md`, sämtliche EXEs; Änderungen nur: diese Datei, `MKV-MP4-AUDIT-003-CHECKLISTE.md`, `AGENT_STATUS.md`.
- Kein Tag, kein Release, kein Force-Push, keine GitHub Actions, keine kostenpflichtigen Dienste.

## 11. Nachtrag FIX-051 (2026-12-14, v3.65)

**AUD3-001 ist behoben.** Ursache und Korrektur in `src/WpfMain.cs` (Details in `AGENT_STATUS.md`,
Abschnitt v3.65): `LaufKontext` zählt offene UI-Finalisierungen (`FinalisierungAnmelden`,
`FinalisierungAbmelden`, `IstAllesFinalisiert`); Anmeldung vor `Task.Run` in `StarteNaechsten`,
Abmeldung im `finally` des Dispatcher-Callbacks nach Zählung/`_jobs.Remove`/Statistik. Abschlussplanung
in `StarteNaechsten` und `Abschluss()` verlangt zusätzlich `IstAllesFinalisiert`; der bestehende
`_laeuft`-Guard verhindert Mehrfachabschlüsse, `LaufAktuell(kontext)` fängt verspätete Callbacks
früherer Läufe ab.

**Nachweise:**
- 10 Testläufe mit je 3 parallelen kurzen Konvertierungen (Testbuild und Release 3.65): ausnahmslos
  3 MP4, 3 Fertigmeldungen, genau eine Abschlussmeldung „3 von 3 Datei(en) fertig“.
- Kontrollierter Delay-Test (temporärer Testbuild mit 2,5 s Verzögerung nach Status `Fertig` für
  `slow.mkv`): alter Stand 962cdb9 → Abschluss „2 von 3“ vor der slow-Fertigmeldung (Log unvollständig);
  neuer Stand → wartet, „Fertig: slow.mkv“ vor genau einem Abschluss „3 von 3“.
- UT-Export + 2 schnelle Paralleljobs: „Untertitel gespeichert: ut.deu.srt“ → „Fertig: ut.mkv“ →
  genau einmal „3 von 3 Datei(en) fertig“; Logdatei nach der SRT-Datei gespeichert.
- Gemischter Lauf (2 gut, 1 ohne Videospur): „2 von 3 Datei(en) fertig, 1 Fehler“, 2 MP4, 1 Fehler.
- Pause/Fortsetzen (5/5), Abbruch (0 MP4, 0 `.mkv2mp4-part`, 3× Bereit) und Neustart (3/3) unverändert.
- jscpd 5.4.3: `src` 0 Klone; Gesamtrepo 5 Klone (46 Zeilen, 0,52 %), ausschließlich `legacy/`.
- Version 3.65.0.0, `1Ausgabe\mkv2mp4_v3.65.exe`: 782.848 B, SHA-256
  `168203FBA5D8899AE19E03C8973D2BC20ADB0F228D403FB7CA691112F7C8BBD6`; 13 vor Auftrag vorhandene
  EXEs SHA-256-identisch.

**Verbleibend:** Die übrigen Auditbefunde AUD3-002…017 sind nicht Teil dieses Auftrags und bleiben
unverändert offen (u. a. Statuszählung „ohne Untertitelspur(en)“ bei AUD3-003, die auch im UT-Test
weiterhin erscheint).

## 12. Nachtrag FIX-052 (2026-12-14, v3.66)

**AUD3-016 ist behoben.** `_startNachEinlesen` (globales Bool) wurde durch `_autostartEinleseId` ersetzt
(0 = keine Freigabe). `Einlesen(bool mitMeldung, bool startNachEinlesen = false)` verwirft am Anfang
jede frühere Freigabe; nur ein gültiger Aufruf mit `startNachEinlesen == true` (aus `Loaded` bei
`-autostart`) bindet die Freigabe an die neu vergebene Einlese-ID. `EinleseUebernehmen(..., id)`
verbraucht die Freigabe einmalig und startet nur, wenn `_autostartEinleseId == id` (und Jobs
vorhanden sind). Fehlerpfad in `EinleseArbeit` sowie `Abbrechen()` und `OnClosing()` löschen die
Freigabe zusätzlich (jeweils nur passend zur ID bzw. global beim Lauf-/Fensterende).

**Nachweise (Testbuild `dist\test\mkv2mp4_v3.66_test.exe`):** Je 3 Läufe, alle 15/15 OK:
- **A:** `-autostart` mit ungültiger Quelle, danach gültigen Ordner per „Neu einlesen“ geladen:
  jeweils 1 Zeile, 0 MP4 und 0 neue Logs vor „Start“; nach Klick „Start“ genau 1 Lauf „1 von 1“.
  Gegenprobe mit Alter EXE 3.65: 1 MP4/Log vor „Start“ (Fehler reproduziert).
- **B:** laufender `-autostart`-Scan (150 Dateien) durch manuelles „Neu einlesen“ eines anderen
  Ordners ersetzt: 0 MP4/Logs vor „Start“, nach „Start“ genau 1 Lauf „1 von 1“.
- **C:** gültige Quelle mit `-autostart`: automatisch genau 1 Lauf, 1 MP4, „1 von 1 Datei(en) fertig“.
- **D:** reguläres manuelles Einlesen über „Neu einlesen“: 0 MP4/Logs vor „Start“, danach „1 von 1“.
- **E:** fehlgeschlagener Autostart-Scan (Zugriff verweigert, Status „Fehler beim Einlesen: …“),
  danach manueller Scan eines gültigen Ordners: 0 MP4/Logs vor „Start“, danach genau 1 Lauf „1 von 1“.
- Release-EXE 3.66 Stichprobe A und C: kein Autostart vor „Start“ bzw. automatisch „1 von 1“.
- jscpd 5.4.3: `src` 0 Klone; Gesamtrepo 5 Klone (46 Zeilen, 0,52 %), ausschließlich `legacy/`.
- Version 3.66.0.0, `1Ausgabe\mkv2mp4_v3.66.exe`: 782.848 B, SHA-256
  `F7FD7605154ED13042123D7F366A1879C2D18436E76C98A8622754F21B914CB2`; 15 vor Auftrag vorhandene
  EXEs unverändert (SHA-256); neu zusätzlich `dist\test\mkv2mp4_v3.66_test.exe` und die beiden
  3.66-Release-Ablagen.

**Verbleibend:** Die übrigen Auditbefunde AUD3-002…015 und AUD3-017 bleiben unverändert offen.

## 13. Nachtrag FIX-053 (2026-12-14, v3.67)

**AUD3-012 ist behoben.** `Helfer` besitzt eine atomare Registrierung für Analyseprozesse ohne
Laufkontext: `Helfer.Run` startet und registriert den Prozess unter `ProzessLock`; `ProgrammendeEinleiten()`
setzt unter demselben Lock ein Stopp-Flag und liefert die Liste der eigenen laufenden Prozesse
(`ProgrammendeEingeleitet` verhindert jeden weiteren Start, auch bei Aufrufen mit `LaufKontext`).
`OnClosing` stoppt die Audio-Schnellprüfung (`AudioPruefungStoppen`), stoppt die Analyseprozess-Annahme,
startet die Bereinigung ausschließlich der eigenen Prozesse samt Kindprozessen (`ProzessBaumBeenden`)
im Hintergrund und schließt das Fenster erst nach vollständiger Bereinigung automatisch per `Close()`
(`_schliessenBegonnen`, `_analyseBereinigungFertig`, `_analyseBereinigungLaeuft`, `VersuchSchliessen`).
`AudioStichprobe` startet/registriert unter `_pruefProzesse` nur, wenn `_pruefungStopp` nicht gesetzt ist.
`Abbrechen()` beendet eigene Analyseprozesse weiterhin mit `ProzessBaumBeenden`. Keine fremden Prozesse
werden beendet; keine Änderung an Konvertierungslogik, Oberfläche, Spurauswahl, Autostart oder Buildskript.

**Nachweise (Test-EXE `dist\test\mkv2mp4_v3.67_test.exe` mit langsamem Test-`ffprobe` inkl. Kindprozess):**
- **Alter Stand 3.66 (Reproduktion):** App-PID 31284, Test-`ffprobe` 31368, Kind 31768; App endete
  46 ms nach Schließen, beide Testprozesse lebten danach weiter (verwaist).
- **5 Läufe neuer Stand (Schließen während laufender Analyse):** jeweils ein Klick; Test-`ffprobe` und
  Kind vorher am Leben, nach Programmende beide beendet; keine weiteren Analyseprozessstarts
  (je genau 1 Start); gemessene Bereinigungsdauer 279/238/203/201/212 ms; App jeweils beendet.
  | Lauf | App-PID | Test-`ffprobe` | Kind | Bereinigung |
  |---|---|---|---|---|
  | F1 | 25788 | 24620 | 10412 | 279 ms |
  | F2 | 7612 | 37764 | 29940 | 238 ms |
  | F3 | 3540 | 3184 | 27292 | 203 ms |
  | F4 | 9320 | 38668 | 37004 | 201 ms |
  | F5 | 22140 | 40756 | 5928 | 212 ms |
- **Kontrollierter Übergang Prozessstart→Registrierung:** Testbuild mit injizierter 400-ms-Verzögerung
  zwischen `Process.Start` und `Prozesse.Add` (innerhalb des Locks): Schließen im Fenster; Testprozess
  und Kind vorhanden, App beendet, danach beide weg (Lauf REG1 295 ms, REG2 517 ms), kein Orphan.
- **Bereinigung/UI-Reaktivität (Testbuild mit 900 ms Verzögerung in der Hintergrundbereinigung):**
  `Close()` kehrte nach 3 ms zurück, UI-Titel nach 1 ms lesbar, Klick auf „Neu einlesen“ während der
  Bereinigung nach 28 ms beantwortet und ohne neuen `ffprobe`-Start (genau 1 Start); App beendete sich
  ohne zweiten Klick nach 1955 ms, Testprozess + Kind danach beendet.
- **Fremdprozess:** eigener Test-`ffprobe` (inkl. Kind) beendet; fremder Test-`ffprobe` 4180 mit Kind
  33616 blieb währenddessen und danach am Leben (manuell aufgeräumt).
- **Regulärer Betrieb (echter `ffprobe`):** 3 Dateien einlesen + konvertieren → „3 von 3“; Abbruch
  zweier großer Dateien (0 MP4, 0 `.part`, 0 ffmpeg) + Neustart „2 von 2“; Schließen während der
  Konvertierung mit einem Klick (App nach 393 ms beendet, 0 `.part`, 0 ffmpeg/ffprobe).
- **Release-EXE 3.67 Stichprobe:** Schließen während Test-`ffprobe`-Analyse (App 9428, Test-`ffprobe`
  28504, Kind 27784; vorher beide da, nach 207 ms beide weg, App beendet); reguläre Konvertierung „1 von 1“.
- **Duplikation:** jscpd 5.4.3 — `src` 0 Klone (7071 Zeilen); Gesamtrepo 5 Klone (46 Zeilen, 0,51 %),
  nur `legacy/`.
- **Version 3.67.0.0**, `1Ausgabe\mkv2mp4_v3.67.exe`: 785.408 B, SHA-256
  `01B740995773D90DA0B20B3ED493251F1D0D887EC9F023D893C9EDD904E1352E`; 18 vor Auftrag vorhandene
  EXEs unverändert (SHA-256); neu zusätzlich `dist\test\mkv2mp4_v3.67_test.exe` und die beiden
  3.67-Release-Ablagen.

## 14. Nachtrag FIX-054 (2026-12-14, v3.68)

**AUD3-012 vollständig geschlossen (Restrisiko bei gleichzeitiger Konvertierung und Audio-Schnellprüfung).**
- **Ursache:** Beim Schließen während eines Laufs rief `OnClosing` über `Abbrechen()` die
  `AudioPruefungBeenden()` auf, die den Elternprozess der Audio-Prüfung per `p.Kill()` beendete,
  bevor die parallele Hintergrundbereinigung `ProzessBaumBeenden` (taskkill `/T`) ausführen konnte.
  Deren `HasExited`-Prüfung übersprang danach den Baum-Kill; Kindprozesse des Audio-Prüfprozesses
  blieben zurück. Zusätzlich konnten Dateiauswahl/Drag-and-drop über `HinzugefuegtUebernehmen`
  `_pruefungStopp = false` setzen und die Audio-Prüfung während des Schließens neu aktivieren.
- **Korrektur (`src/WpfMain.cs`):** `AudioPruefungBeenden()` beendet bei `_schliessenBegonnen` nur
  noch den Prüflauf (`AudioPruefungStoppen`) und überlässt die Prozessbäume ausschließlich der
  Hintergrundbereinigung; `Abbrechen()` überspringt beim Schließen ebenfalls die konkurrierende
  Helfer-Prozessliste (Konvertierungsprozesse werden weiter über `kontext.Abbrechen()` beendet).
  `AudioStichprobe` beendet bei Zeitlimit den vollständigen Baum per `ProzessBaumBeenden` statt
  `p.Kill()`. `OnDrop`, `DateienHinzufuegen`, `DateienWaehlen`, `OrdnerWaehlen`,
  `HinzugefuegtUebernehmen`, `AudioPruefungEinreihen` und `PruefArbeiterStarten` sind bei
  `_schliessenBegonnen` gesperrt; `AudioPruefungEinreihen`/`PruefArbeiterStarten` zusätzlich bei
  gesetztem `_pruefungStopp`.
- **Reproduktion mit alter EXE 3.67** (Test-`ffmpeg` mit Kind; gleichzeitig Audio-Prüfung und
  Konvertierung; 3/3): App 39792, Audio 18188/39292, Konv. 26188/25180 → nach Schließen
  Audio-Kind 39292 verwaist; App 32828, Audio 12320/38604, Konv. 37708/40312 → 38604 verwaist;
  App 25076, Audio 20884/34544, Konv. 30020/40188 → 34544 verwaist (jeweils Eltern/Konvertierung weg).
- **5 Läufe neuer Testbuild 3.68** (Audio-Prüfung + Konvertierung gleichzeitig, Test-`ffmpeg` je mit
  Kind; je genau 1 Audio- und 1 Konvertierungsstart; alle 4 eigenen Prozesse vor Schließen am Leben,
  danach keiner mehr; App beendet):
  | Lauf | App-PID | Audio (Eltern/Kind) | Konv. (Eltern/Kind) | Bereinigung |
  |---|---|---|---|---|
  | AC1 | 25076 | 28380 / 7396 | 31276 / 36220 | 296 ms |
  | AC2 | 26632 | 29284 / 33504 | 38572 / 3272 | 265 ms |
  | AC3 | 33192 | 38660 / 33092 | 2480 / 24232 | 279 ms |
  | AC4 | 18524 | 28396 / 35796 | 40068 / 40716 | 298 ms |
  | AC5 | 22116 | 38528 / 37588 | 20468 / 24096 | 351 ms |
- **Schließbereinigung/UI/Dateiauswahl** (Testcopy mit 900 ms Verzögerung in der
  Hintergrundbereinigung): App 38496, Audio 664/5884, Konv. 6428/26372; `Close()` kehrte nach 2 ms
  zurück, UI-Titel nach 29 ms lesbar, Klick auf „Durchsuchen …“ (Dateiauswahl) nach 6 ms beantwortet,
  kein Dialog geöffnet (0/0), keine neuen Starts (Audio 1, Konv. 1), App nach 1145 ms beendet, alle
  4 Prozesse danach weg.
- **Fremdprozess:** fremder Test-`ffmpeg` 38592 mit Kind 32988 blieb während/nach dem Schließen am
  Leben; eigener Lauf App 26524 mit 35392/14464/31600/5100 danach vollständig beendet.
- **Schließen während Einlesen weiterhin OK:** SCAN1 App 4760, Test-`ffprobe` 26868, Kind 17436 →
  nach 228 ms alles weg; SCAN2 App 31088, Test-`ffprobe` 24716, Kind 23488 → nach 241 ms alles weg.
- **Regulärer Betrieb:** 2 Dateien konvertiert „2 von 2“; Abbruch zweier großer Dateien (0 MP4,
  0 `.part`, 0 ffmpeg) + Neustart „2 von 2“.
- **Release-EXE 3.68 Stichprobe:** Audio/Konv. App 31452, Audio 5504/12160, Konv. 13952/26056 →
  nach 285 ms alle 4 weg, je 1 Start; reguläre Konvertierung „1 von 1“.
- **Duplikation:** jscpd 5.4.3 — `src` 0 Klone (7089 Zeilen); Gesamtrepo 5 Klone (46 Zeilen, 0,51 %),
  nur `legacy/`.
- **Version 3.68.0.0**, `1Ausgabe\mkv2mp4_v3.68.exe`: 785.408 B, SHA-256
  `6DB03AA0398F140588ED875AEC6415F005ABA78765A89531A8012D0831544C93`; 21 vor Auftrag vorhandene
  EXEs unverändert (SHA-256); neu zusätzlich `dist\test\mkv2mp4_v3.68_test.exe` und die beiden
  3.68-Release-Ablagen.

**Verbleibend:** Die übrigen Auditbefunde AUD3-002…011 und AUD3-013…017 bleiben unverändert offen.

## 15. Nachtrag FIX-055 (2026-12-14, v3.69)

**AUD3-002, AUD3-010 und AUD3-015 sind behoben.**
- **AUD3-002 (Endung):** Zentrale Prüfung `IstMkvDatei` (exakt `.mkv`, `OrdinalIgnoreCase`) in `ErzeugeJob`,
  `DateienHinzufuegenArbeit`, `EinleseArbeit`, `HinzugefuegtUebernehmen` und `SucheMkv`
  (`Directory.GetFiles(..., "*")` + Filter statt Wildcard `*.mkv`). Testordner mit `a.mkv`, `b.MKV`,
  `c.mkvx`, `d.mkv2`, `e.mkv.bak`, `f.mp4`: Ordnerscan, CLI `-dateien`-Liste und asynchroner
  Ordnerpfad ergaben jeweils nur `a.mkv` und `b.MKV`; Autostart erzeugte `a.mp4`/`b.mp4`
  („2 von 2“), `f.mp4` blieb unverändert. Auf Release-EXE 3.69 ebenso geprüft.
- **AUD3-010 (asynchrones Drag-and-drop):** `OnDragOver` ohne Dateisystemzugriffe; `OnDrop` reicht die
  Pfade nur noch an `DateienHinzufuegen(pfade, true)` weiter. Klassifikation (Datei/Ordner), rekursive
  Suche, Analyse und Quellenanzeige laufen vollständig in `DateienHinzufuegenArbeit` (Task.Run) mit
  `CancellationToken`/Einlese-ID; `SucheMkv` prüft Abbruch je Verzeichnis/Datei. Gefundener
  WPF-Threadfehler (`DependencySource` muss im selben Thread wie `DependencyObject` erstellt werden)
  durch eingefrorene `Helfer`-Pinsel (`Pinsel(...).Freeze()`) behoben. Kontrollierter langsamer Scan
  (Testcopy mit 120 ms je Verzeichnis): ScanDauer **4035 ms**, UI-Reaktion **48 ms**, Ergebnis
  `s01.mkv,s02.mkv`; Schließen während des Scans 3/3 (UI-Klick 24/24/27 ms, Beendigung 53/46/53 ms,
  keine Restprozesse); Schließen während asynchroner Ordnersuche im Zusatzpfad (wie Drop) 2/2
  (UI 69/30 ms, Beendigung 72/52 ms).
- **AUD3-015 (konkurrierende Einlesevorgänge):** `_scanCts`/`_einleseId` entwerten alte Scans und
  Zugaben bei Neu-Einlesen/Abbruch/Schließen; `DateienHinzufuegenArbeit` arbeitet mit einer
  Generation; `HinzugefuegtUebernehmen(..., id)` dedupliziert über `PfadSchluessel` und merkt
  Zugaben während eines laufenden Vollscans in `_zusatzPfade`; `EinlesenUebernehmen` merged diese
  Einträge mit dem Scanergebnis. `EinleseArbeit` fängt alle Ausnahmen, setzt `_einleseLaeuft`/
  Autostart zuverlässig zurück und meldet „Fehler beim Einlesen: …“. Tests (jeweils 3×, Testcopy
  mit langsamem Scan):
  - Datei während Ordnerscan: `extra*.mkv` nach 42–50 ms sichtbar, Scan-Zeilen nach 3424–3484 ms,
    Endliste stabil 3 Einträge;
  - Ordner während Ordnerscan: `x*_1/x*_2.mkv` nach 64–70 ms, Scan nach 3494–3532 ms, stabil 4 Einträge;
  - identische Datei: mehrfach in einer Anforderung 3/3 → 1 Zeile; zwei parallele Add-Aufrufe
    (Testcopy mit Doppelaufruf + 500 ms Analyseverzögerung) 3/3 → 1 Zeile;
  - Neu-Einlesen während laufendem Scan: BtnNeu-Reaktion 29–76 ms, neuer Ordner nach 422–1126 ms,
    nach 4,5 s weiterhin nur `f1.mkv,f2.mkv` (2 von 2 konvertiert);
  - Dateien während Konvertierung: 12 große Dateien (parallel 1) + per Dateidialog hinzugefügte
    Datei; `.part` beim Hinzufügen vorhanden, Abschluss „13 von 13“, 12 + 1 MP4, 0 Reste;
  - kontrollierte Ausnahme (ACL-Zugriff verweigert) mit `-autostart`: „Fehler beim Einlesen: …“,
    danach manueller Scan ohne Autostart, „1 von 1“; ungültige Quelle ebenso 3/3 OK.
- **Regression:** Pause/Fortsetzen „5 von 5“ (Pause: 3 fertig, 2 wartend); Abbruch zweier großer
  Dateien (0 MP4/0 `.part`/0 ffmpeg) + Neustart „2 von 2“; Schließen während Konvertierung mit einem
  Klick nach 379 ms, 0 Reste. Autostart-Schließsperren/Schließen während Einlesen aus FIX-051–054
  unverändert (Slow-Close-Tests oben).
- **Duplikation:** jscpd 5.4.3 — `src` 0 Klone (7244 Zeilen); Gesamtrepo 5 Klone (46 Zeilen, 0,50 %),
  nur `legacy/`.
- **Version 3.69.0.0**, `1Ausgabe\mkv2mp4_v3.69.exe`: 788.480 B, SHA-256
  `03900A26800896BB6783BAF8CCDC7150CD1F9F515A674133B8AD4967C1F70D15`; 24 vor Auftrag vorhandene
  EXEs unverändert (SHA-256); die beiden 3.69-Release-Ablagen neu; der fehlerhafte Zwischen-Testbuild
  wurde entfernt, geprüfte Testbuilds (Dev/Slow/Dup) lagen in `%TEMP%`.

**Verbleibend (Stand FIX-055):** Die übrigen Auditbefunde AUD3-003…009, AUD3-011…014, AUD3-016,
AUD3-017 bleiben unverändert offen (AUD3-012 ist seit v3.67/v3.68 behoben).

## 16. Nachtrag FIX-056 (2026-12-14, v3.70)

**AUD3-011 und der Restpunkt AUD3-015 sind behoben.**
- **A01 – Mehrfachanalysen (Cache + In-flight):** `AnalyseCacheEintrag`, `_analyseCache` und
  `_analyseInFlight` (`WpfMain.cs` 1799 ff.); `ErzeugeJob` (2205) prüft Pfadschlüssel + Größe +
  `LastWriteTimeUtc`, führt gleichzeitige identische Anfragen über `Monitor.Wait`/`PulseAll`
  zusammen und liefert je Aufruf unabhängige `Spur.Kopie()` (158); geänderte Dateien laufen neu
  durch `Analysiere` (4966), das die Containerdauer in derselben ffprobe-Abfrage
  (`:format=duration`) mitliefert (`Job.Dauer`, `QuelleMtimeUtc`). Belege: erneutes Hinzufügen
  einer erfassten Datei → 0 neue ffprobe-Starts, 1 Zeile; paralleler Ordnerscan + `-dateien` auf
  dieselbe Datei (1300 ms Delay je ffprobe) → genau 1 Stream- und 1 Chapter-Start, 1 Zeile;
  geänderte MKV (3 s, 2 Audiospuren) → 1 neuer Stream-Start, sichtbarer Job ersetzt (1 Zeile,
  2 Audiospuren), UI-Reaktion (Protokollfenster) 53 ms.
- **A02 – AUD3-015-Rest:** `_zusatzJobs` (2704) merkt auch historische, fertige/ausgeblendete
  `_alleJobs`-Einträge; `HinzugefuegtUebernehmen` (2486) ersetzt historische bzw. geänderte
  Einträge durch die frische Analyse (keine Duplikate, keine veralteten Spuren);
  `EinlesenUebernehmen` (2808) führt Scan- und Zusatzjobs zusammen. `AufUi` (2470) verschluckt
  echte Fehler nicht mehr (nur abgebrochener/Shutdown-Dispatcher wird übergangen), die
  aufrufenden Hintergrund-Catches melden den Fehler sichtbar. 3×: fertige Datei `v1.mkv` aus
  Ordner A (MP4 vorhanden, in `_alleJobs` ausgeblendet), neuer Scan Ordner B (v2, v3 neu,
  1500 ms Delay je ffprobe); erneutes Hinzufügen während des Scans (nach 1,85–1,96 s sichtbar)
  → Endliste `v1.mkv,v2.mkv,v3.mkv`, 0 neue Stream-/Format-Dauer-ffprobes für v1, `v1.mp4`
  größen-/zeitgleich; bewusstes Neu-Einlesen ohne Zugabe → nur `v2.mkv,v3.mkv`.
- **A03 – externe Audiodateien:** `AudiodateienHinzufuegen` (6875) startet nach der Auswahl nur
  noch `AudioAnalyseArbeit` (6924) per `Task.Run`; Reservierung und `_analyseLaufend` unter
  `_analyseLock`, Analyse über `AnalysiereAudioDatei` (5091) mit `CancellationToken` in
  `Helfer.Run` (1091: 150-ms-Abbruchpoll, `ProzessBaumBeenden`); `_audioCache` je Größe/MTime;
  `AufDialogUi` (6858) wirft echte Fehler weiter; `AudioErgebnisUebernehmen` (7105),
  `AudioAnalyseAbgeschlossen` (7150); `ReservierungenAktualisieren` (7189) beachtet laufende
  Analysen; `ReservierungenFreigeben` (7220); `Fortfahren` (7232) blockiert bei
  `_audioAnalyseAktiv`; `OnClosed` (7335) setzt `_dialogGeschlossen`, cancelt das CTS und gibt
  Reservierungen frei. Belege: Mehrfachauswahl a1.m4a+a2.mp3+a3.flac 3×: BtnOk sofort deaktiviert,
  Meldung „Audiodateien werden analysiert …“, 3 externe Spuren, 3 ffprobe-Stream-Aufrufe;
  Bestätigung mit Sprache ger/eng/spa, `handler_name` TestA1/TestA2/TestA3, Default 1/0/0,
  Versatz +250 ms → Start 0,22678 s, −120 ms → Dauer 1,88 s (2,0 − 0,12), A3 2,0 s; MP4 mit
  4 Audiospuren (Video default 1); fehlerhafte `defekt.mp3` 3×: Meldung „Audiodatei nicht lesbar …“,
  BtnOk frei, keine Teilübernahme; reparierte Datei → 1 neue Analyse, „1 Audiospur hinzugefügt“;
  Abbruch während 4-s-Analyse 3×: Dialog zu 133–155 ms, ffprobe weg nach 139–148 ms, 0 späte
  Übernahmen, erneutes Hinzufügen „1 Audiospur hinzugefügt“; Dialog schließen (X) 3×: 79–104 ms,
  ffprobe weg, 0 späte Übernahmen, App läuft weiter; Programm schließen 3×: App zu
  1310–1314 ms, 0 ffprobe-/App-Reste; langsame Analyse 5,0 s (3600 ms Delay): UI-Toggle 5,6 ms,
  OK deaktiviert und Mausklick blockiert, Ende „1 Audiospur hinzugefügt“; Reserve/Zielkonflikt:
  `ziel.mp4` als aktives Ziel im Dialog von `ander.mkv` mit „Diese Datei ist gerade Zieldatei
  eines laufenden Jobs …“ abgewiesen (0 externe Spuren, BtnOk frei), nach Ende von `ziel.mkv`
  als externe Spur hinzufügbar (1 Analyse-Start).
- **A04 – Dateiinformationen:** `DateiInfoZeigen` (6250) startet `DateiInfoArbeit` (6279) per
  `Task.Run`; Dateisystem/ffprobe/Dauer im Hintergrund; Info-Cache `_infoCache` (Größe/MTime);
  Job-Spuren + Dauer aus `Job.Dauer` bzw. `format=duration` der Erstanalyse werden ohne neue
  ffprobe verwendet; `_infoAnfrageId`, Auswahlvergleich (`_liste.SelectedItem == anfrageJob`) und
  `_schliessenBegonnen` verwerfen veraltete Ergebnisse; Dateiänderung während der Analyse wird
  erkannt. Belege: MP4-Info mit 1600 ms Delay je ffprobe: Dauer 4301–4359 ms, Inhalt „Datei:
  v1.mp4 / Laufzeit 00:00:02 / Video 1 / Audio 1“, UI-Reaktion (Protokollfenster) 149–162 ms;
  1 Stream-Analyse (2 ffprobe: Stream + Kapitel, kein 3. für Dauer); 2. Aufruf 0 ffprobe, gleicher
  Inhalt; MKV-Info 0 ffprobe (Spuren+Dauer aus Job); Dateiwechsel während MKV-Neuanalyse (3,8 s
  gewartet): kein Info-Fenster; Programm schließen während Info-Analyse 3×: App zu 262–338 ms,
  0 Reste; fremder `ffprobe`-Prozess (5-s-Delay) lebte nach App-Schließen weiter, 0 eigene Reste.
- **Regression FIX-051…055:** Regelbetrieb 3 Dateien (2 + während Konvertierung hinzugefügte
  v3 per Dialog): „3 von 3 Datei(en) fertig“, 3 MP4, 0 `.part`, Quellen SHA-/MTime-identisch,
  Dateidatum übernommen; Autostart „1 von 1“; neue Einlese-Anforderung verwirft Autostart
  (kein v1.mp4, manueller Start OK); Dateifilter `gut.mkv`, `gross.MKV`, `tief.mkv` (nur exakt
  `.mkv`, rekursiv); Schließen während Konvertierung/Prüfung: App zu 438 ms, 0 Reste; Abbruch
  (0 MP4/Parts/Prozesse) + Neustart „2 von 2“.
- **Duplikations-Audit:** jscpd 5.4.3 (C#, PowerShell, min-lines 4, min-tokens 60): `src` 1 Klon
  (14 Zeilen, 0,18 %; die zweifache Aktualitätsprüfung in `DateiInfoArbeit`, 6376–6389 und
  6432–6445); Gesamtrepo 6 Klone (60 Zeilen, 0,61 %; davon 5 in `legacy/`). Der neue Klon in
  `WpfMain.cs` entstand durch die zwei getrennten Prüfpfade (Analyse vor Cache vs. Cache-Treffer)
  und bleibt in 3.70; Zusammenziehen in eine Hilfsmethode für eine Folgeversion vorgemerkt.
- **Prüfgrenzen:** Keine Netzwerk-/Langsam-Medien jenseits kontrollierter ffprobe-Wrapper-Delays
  (3600 ms Audio, 1600 ms Dateiinfo, 1300–1500 ms Scan); UI-Automation per UIA/Win32 in `%TEMP%`;
  keine Testläufe auf Produktivdaten. Native Datei-/Menübedienung über UIA plus Win32-Edit/
  `BM_CLICK` bzw. Shift+F10. Der `AufUi`-Fehlerpfad wurde nicht durch eine provozierte
  fehlgeschlagene UI-Übernahme praktisch ausgelöst (nur Code-/Konstruktionsprüfung).
- **Version 3.70.0.0**, `1Ausgabe\mkv2mp4_v3.70.exe`: 801.280 B, SHA-256
  `FFEA3B3C6965B0DD5ED116C17551B9D3D1610A58093D58D6773EC3347A9A3F55`; 33 vor Auftrag vorhandene
  EXEs SHA-256-identisch; `dist\mkv2mp4_v3.70.exe` und `1Ausgabe\mkv2mp4_v3.70.exe` identisch
  (gleicher SHA-256); Release-Smoke mit externer Audiospur OK.

## 17. Nachtrag FIX-057 (2026-12-14, v3.71)

**Fünf Restmängel aus der Abnahme von FIX-056 behoben; AUD3-011 und AUD3-015 damit vollständig abgeschlossen.**
- **A01 – fehlerhafte Cache-Einträge (Ursache bestätigt):** `AnalyseCacheEintrag.Fehler` und
  `AudioAnalyseEintrag.Fehler` speicherten Fehlschläge unter (Pfad, Größe, MTime), und
  `HinzugefuegtUebernehmen` verwarf die erfolgreiche Wiederholung eines Fehler-Jobs als
  „unverändert“. Neu: nur erfolgreiche Analysen werden gecacht; `AnalyseLauf` (1868) veröffentlicht
  Erfolg oder Fehler unter `_analyseCacheLock`, gleichzeitige Anfrager teilen sich das Ergebnis
  eines Laufs, spätere Versuche analysieren erneut; `altFehler` (2679) ersetzt Fehler-Jobs auch
  bei gleicher Größe/MTime; `_audioCache` speichert nur Spuren. Tests: MKV `fail.mkv` erster
  Aufruf injiziert fehlgeschlagen (1 Fehlstart, 0 Erfolgsstarts davor), unverändert erneut →
  1 Stream-Start + Kapitel, 1 Audio-Spur im Dialog, 1 Zeile, dritter Add 0 ffprobe; parallel
  Ordnerscan + `-dateien` mit 1500 ms Delay: genau 1 Fehlstart, 0 parallele Erfolgsstarts, nach
  Fehlerbereinigung erneut erfolgreich; externe `fail.m4a` ebenso (Meldung „Audiodatei nicht
  lesbar …“, danach „1 Audiospur hinzugefügt“, 1 Analyse-Start).
- **A02 – Änderung während der Analyse (Ursache bestätigt):** `ErzeugeJob` prüfte den
  Dateizustand nur vor der Analyse (und las `FileInfo` nach `Monitor.Wait` unter der globalen
  Cache-Sperre); `AudioAnalyseArbeit` speicherte/übernahm ohne Nachkontrolle. Neu:
  `Helfer.DateiZustand`/`DateiNochUnveraendert` (1323/1338) außerhalb jeder Cache-Sperre;
  Zustandsvergleich nach MKV- und Audioanalyse; MKV verwirft geänderte Ergebnisse, analysiert
  kontrolliert höchstens ein zweites Mal (`MaxVersuche = 2`) und meldet danach
  `Texte.AnalyseDateiGeaendert` (456); Audio verwirft und meldet
  `Texte.AudioDateiGeaendert` (461); nichts davon wird gecacht. Tests: MKV während Versuch 1
  auf Version C geändert → Versuch 1 verworfen, 2 Stream- und 2 Kapitel-Starts, Job ersetzt mit
  3 Audiospuren, erneuter Add 0 ffprobe; zwei Änderungen → nach genau 2 Stream-Starts Fehler,
  danach unverändert erneut → Erfolg mit 1 Audiospur (Fehler nicht gecacht); externe `chg.m4a`
  während 3200-ms-Delay auf MP3-Inhalt ersetzt → Meldung „Audiodatei wurde während der Analyse
  geändert oder entfernt …“, 0 übernommene Spuren, BtnOk frei, 1 Analyse-Start; danach erneut →
  1 Analyse-Start, „1 Audiospur hinzugefügt“.
- **A03 – Dateiinformationscache (Ursache bestätigt):** `InfoCacheEintrag.Text` speicherte den
  fertigen Anzeigetext einschließlich Spurauswahl, externer Spuren, Sprache, Titel, Default und
  Versatz; ein Cache-Treffer lieferte veraltete Benutzereinstellungen. Neu: der Cache hält nur
  physische Analysedaten (Spuren, Kapitel, Dauer; 1889); `DateiInfoText` (6474) baut den Text bei
  jeder Anfrage aus den aktuellen Job-Spuren, `DateiInfoArbeit` (6508) nutzt Job-Spuren bei
  unveränderter Quelle, sonst physischen Cache bzw. eine Analyse. Test: MKV-Info zunächst
  0 ffprobe; externe `ext.m4a` mit Sprache `ger`, Titel, Default an, Versatz 250 → Info
  „[ext.m4a] Audio 1 [extern: ext.m4a]: Deutsch, aac, mono, 63 kbit/s [Standard] [Versatz 250 ms]“,
  0 ffprobe; Sprachwechsel auf `eng`, Default aus, Versatz −75 → „Englisch … [Versatz -75 ms]“
  ohne `[Standard]`/`Deutsch`, 0 ffprobe; Abwahl → „(abgewählt)“; Entfernen → kein `ext.m4a`;
  stets 0 ffprobe. MP4-Info: 1. Aufruf 2 ffprobe (Stream+Kapitel, 2998 ms mit 800-ms-Delay),
  2. Aufruf 0 ffprobe und gleicher Inhalt (1217 ms inkl. Menüautomation).
- **A04 – Reservierungen und Analysebeendigung (Ursachen bestätigt):** `OnClosed`/`BtnAbbr` gaben
  alle Reservierungen sofort frei, obwohl der Analyse-Task und sein ffprobe-Prozess noch liefen;
  die Reservierung lag zudem im `_laufKontext`, den `Starten` durch einen neuen `LaufKontext`
  ersetzt – ein Zielstart nach Dialogschluss sah sie nicht. Neu: langlebiger
  `_dialogQuellen`-Kontext (1843), `QuellschutzSitzung` (1377) reserviert dort und prüft aktive
  Ziele des aktuellen `_laufKontext`; `AnalyseBeendetAufraeumen` (7315) gibt Reservierungen erst
  im finally des Analyse-Tasks nach Rückkehr von `Helfer.Run` (Prozess-Kill + `WaitForExit`) frei;
  `OnClosed` (7566) gibt nur sofort frei, wenn keine Analyse mehr aktiv ist; `Starten` (3674),
  `QuellkonfliktSetzen` (3496) und `StarteNaechsten` (3848) prüfen `_dialogQuellen`;
  `Job.ReserviertBlockiert` (760/6316) verhindert, dass ein blockiertes Ziel als „bereits
  vorhanden“ entsorgt wird; `OnClosing` (6657) schließt einen modalen Spurdialog asynchron statt
  synchron aus der verschachtelten `ShowDialog`-Schleife; `Helfer.Run` (1170) startet beim
  Programmende kein zweites `taskkill` parallel zur Bereinigung. Test 3×: `aud.mp4` als externe
  Spur mit 4000-ms-Delay reserviert, Dialog nach 99–101 ms geschlossen, Start-Klick auf `aud.mkv`
  (Ziel `aud.mp4`) nach 138–152 ms, Task-/Prozessende nach 311–605 ms; währenddessen blockiert
  (0 `.part`, `aud.mp4` unverändert, Protokoll „Quellenschutz: aud.mkv: Zieldatei ist eine gerade
  im Spurdialog ausgewählte Quelle …“); nach Prozessende erneuter Start → `aud.mp4` neu erzeugt,
  0 Restteile. Vergleichbare Läufe aus FIX-056: Audio-Slow 5089 ms/UI-Toggle 6,4 ms (FIX-056:
  5020 ms/5,6 ms); Info 4288 ms/UI 150,6 ms (FIX-056: 4301–4359 ms/149–162 ms). Weitere
  Regressionen: Abbruch 3× (Dialog zu 86–152 ms, ffprobe weg 140–149 ms, 0 späte Übernahmen),
  Fehlerfall 3×, Dialog-Close 3× (76–94 ms), Info-Programm-Close 3× (199–277 ms), fremder
  ffprobe-Prozess überlebte, Historien-/Scan-Test 3× (Endliste `v1,v2,v3`, 0 ffprobe für v1),
  externe Mehrfachauswahl 3× (ger/eng/spa, Titel `TestA1/2/3`, Default 1/0/0, Versatz +250/−120 ms),
  Schutz aktives Ziel, Autostart/Verfall, Filter, Hinzufügen während Konvertierung („3 von 3“),
  Schließen während Konvertierung (368 ms), Abbruch+Neustart „2 von 2“.
- **A05 – Duplikation:** doppelte Aktualitätsprüfung in `DateiInfoArbeit` durch
  `Helfer.DateiNochUnveraendert` (1338), `DateiInfoGeaendertMelden` (6467) und `DateiInfoText`
  (6474) ersetzt. jscpd 5.4.3 (C#, PowerShell, min-lines 4, min-tokens 60): `src` **0 Klone**
  (8127 Zeilen); Gesamtrepo **5 Klone** (46 Zeilen, 0,46 %), ausschließlich `legacy/`.
- **Prüfgrenzen:** Kontrollierte ffprobe-Wrapper-Delays (Fail-Injektion, 800–4000 ms) statt echter
  Netzwerk-/Langsammedien; UI-Automation per UIA/Win32 in `%TEMP%`; keine Produktivdaten.
  **Offener Randfall:** Schließen des Hauptfensters per `WM_CLOSE` während eines offenen modalen
  Spurdialogs mit laufender Audioanalyse (Testpfad, künstlich) – mit finalem Stand 8× geprüft:
  7× Ende nach 0,26–1,36 s, 1× Nachlauf von 3,5–6,5 s, danach selbst beendet, 0 Waisenprozesse;
  kein dauerhafter Deadlock, aber kein garantierter Sofortabschluss in diesem Randfall.
- **Version 3.71.0.0**, `1Ausgabe\mkv2mp4_v3.71.exe`: 803.328 B, SHA-256
  `9A12127BA4A78F59905D724FE608CB1F9A43D7D193565C64B98C6942DBB31ED9`; 35 vor Auftrag vorhandene
  EXEs SHA-256-identisch; `dist\mkv2mp4_v3.71.exe` identisch; Release-Smoke mit externer
  Audiospur (2 Audiospuren im MP4) OK. Die übrigen Befunde AUD3-003…009, AUD3-013, AUD3-014,
  AUD3-016, AUD3-017 bleiben offen (nicht Gegenstand von FIX-057).

## 18. Nachtrag FIX-058 (2026-12-14, v3.72)

**AUD3-003, AUD3-004, AUD3-005 sind behoben; Quellenschutz gegenseitig exklusiv abgesichert.**
- **A01 – Quellenschutz (Ursache bestätigt):** Reservierungen lagen in `_dialogQuellen`, aktive
  Ziele in `_laufKontext`; `QuellschutzSitzung.Reserviere` prüfte `IstAktivesZiel` und
  reservierte in getrennten kritischen Abschnitten, `StarteNaechsten` prüfte Reservierungen und
  meldete das Ziel erst später (`ZielAnmelden`) an, `BereitstellenGeschuetzt` prüfte nur den
  eigenen Kontext. Zwischen Prüfung und Registrierung war damit eine doppelte Belegung möglich.
  Änderung: gemeinsames statisches `LaufKontext.SchutzLock` (1472) für alle Quellschutz-Daten
  (`Schuetze`, `Reserviere`, `ReservierungFreigeben`, `ReservierungUebernehmen`,
  `ZielAnmelden`, `ZielAbmelden`, `IstAktivesZiel`, `IstReserviert`, `IstQuelle`,
  `BereitstellenGeschuetzt`); `QuellschutzSitzung.Reserviere` (1436) prüft aktives Ziel und
  reserviert unter demselben Lock; `StarteNaechsten` (3934) prüft Reservierungen (laufender und
  Dialog-Kontext) bzw. aktives Ziel und meldet das Ziel atomar in einem `SchutzLock`-Block an
  (vor Slot-Belegung, bei fehlendem Slot Abmeldung); `BereitstellenGeschuetzt` (1631) prüft
  zusätzlich den übergebenen Dialog-Kontext (`Bereitstellen` 4539). Stabile Tokens,
  Dateiidentität und verzögerte Freigabe aus FIX-057 unverändert. Tests: Reservierung aus dem
  Spurdialog blockiert den Zielstart 3× (Dialog zu 89–200 ms, Start-Klick 130–239 ms, Task-/Prozessende
  343–608 ms; 0 `.part`, Ziel-MP4 unverändert, Protokoll „Ziel ist reservierte Quelle“), danach
  Zielstart erfolgreich (MP4 neu, 0 Reste); aktives Ziel als Audioquelle abgewiesen, nach Jobende
  verwendbar (1 Analyse-Start).
- **A02 – AUD3-003 Untertitel (Ursache bestätigt):** `Job.Untertitel` zählte alle UT-Spuren der
  Quelle; `Texte.Status` zeigte deshalb „Fertig (ohne UT)“, `_anzahlMitUt`/`AbschlussLinks`/
  Protokoll meldeten „ohne Untertitelspur(en)“, der Tooltip kannte nur verworfene UT. Änderung:
  Job-Eigenschaften `UtUebernommen`, `UtAbgewaehlt`, `UtExportOk`, `UtExportFehler`, `HatUtSpuren`
  (816 ff.); `Texte.Status` (615) unterscheidet „Fertig“ (UT übernommen), „Fertig (UT separat)“,
  „Fertig (ohne UT)“ nur bei tatsächlich fehlenden, „Fertig (Audio verworfen/abgewählt)“,
  „Fertig (1. Video)“; `Texte.Verworfen` (592) meldet positiv „N Untertitelspur(en) in MP4
  übernommen.“ und getrennt nicht übernommene; `HinweisAuswahl` (6076) speist Tooltip/Statuszeile/
  Protokoll; `UntertitelExtrahieren` (4303) setzt `UtExportOk`/`UtExportFehler`, `UtHinweis` und
  `StatusAuffrischen`; Finalisierung (4247) zählt `_anzahlOhneUt`, `_anzahlMitUt`,
  `_anzahlUtExport`; `AbschlussLinks` (565) und Protokoll melden „mit übernommenen Untertiteln“,
  „mit separat gespeicherten Untertiteln“, „ohne Untertitelspur(en)“. Forced-Warnungen und
  Entscheidungen unverändert. Tests: `forced.mkv` → MP4 `mov_text` mit `forced=1`; Protokoll
  „1 Untertitelspur(en) in MP4 übernommen.“, Abschluss „1 mit übernommenen Untertiteln“, kein
  „ohne Untertitelspur(en)“; `plain.mkv` mit „UT separat“ → `plain.ger.srt` mit Inhalt, MP4 ohne
  UT, Protokoll „Untertitel gespeichert: plain.ger.srt“, „1 Untertiteldatei(en) gespeichert“,
  Abschluss „1 mit separat gespeicherten Untertiteln“, kein „ohne“; `plain.mkv` ohne Export →
  „1 Untertitelspur(en) nicht übernommen.“, Abschluss „1 ohne Untertitelspur(en)“; Statuszelle
  per Reflection `Texte.Status`: „Fertig“, „Fertig (UT separat)“, „Fertig (ohne UT)“,
  „Fertig (Audio verworfen)“, „Fertig (Audio abgewählt)“, Kombination UT+Audio → „Fertig (Audio
  verworfen)“.
- **A03 – AUD3-004 Parallelität (Ursache bestätigt):** `CmbParallel` war nie gesperrt,
  `StarteNaechsten` prüfte `ParallelAnzahl()` nicht. Änderung: `Knoepfe` (3511) sperrt
  `_cmbParallel` in `Laeuft`/`Pausiert` und gibt nur in `Bereit` frei; `StarteNaechsten` (3897)
  bricht bei `AktiveAnzahl() >= ParallelAnzahl()` ab (harter Scheduler-Guard, max. 3). Tests:
  Parallelität 1 mit 5 Dateien: gesperrt, AnzeigeStart „Aktiv: 1/1“, MaxAktiv 1, 0
  Nennerabweichungen, Ende „Aktiv: 0/1“, danach frei, 5/5 MP4; Parallelität 3 mit 6 Dateien:
  „Aktiv: 3/3“, MaxAktiv 3, 0 Abweichungen, Ende „Aktiv: 0/3“, danach frei, 6/6 MP4.
- **A04 – AUD3-005 Tonspuren (Ursache bestätigt):** `HinweisAuswahl`/`Texte.Verworfen` zählten
  Audio nicht; Status, Abschluss und Protokoll hatten keinen Audio-Hinweis. Änderung:
  Job-Eigenschaften `AudioInkompatibel`, `AudioAbgewaehlt`, `HatVerworfeneTonspuren` (824 ff.);
  `Texte.Status` (615) „Fertig (Audio verworfen)“ für inkompatible, „Fertig (Audio abgewählt)“
  für bewusst abgewählte; `Texte.Verworfen` (592) „X Tonspur(en) nicht MP4-fähig und nicht
  übernommen.“ bzw. „Y Tonspur(en) bewusst abgewählt und nicht übernommen.“; `HinweisAuswahl`
  (6076) für Tooltip/Statuszeile/Protokoll; Finalisierung zählt `_anzahlMitAudioVerworfen`;
  `AbschlussLinks` „X Datei(en) mit verworfener Tonspur.“, Protokoll „X mit verworfener
  Tonspur“; keine neuen Dialoge. Tests: `pcm.mkv` mit `-alle` → MP4 ohne Audio, Protokoll
  „1 Tonspur(en) nicht MP4-fähig und nicht übernommen.“, Abschluss „1 mit verworfener Tonspur“,
  nicht als Abwahl; `v1.mkv` mit bewusst abgewählter Audiospur → MP4 ohne Audio, Protokoll
  „1 Tonspur(en) bewusst abgewählt und nicht übernommen.“, Abschluss „mit verworfener Tonspur“,
  nicht als inkompatibel; `v1.mkv` normal → 1 Audiospur im MP4, keine Tonspur-Warnung, keine
  „ohne Untertitelspur(en)“-Meldung, Fertig-Zeile ohne Tonspur-Hinweis.
- **Regression:** Verlustfreier Remux/externe Spuren 3× (4 Audiospuren im MP4: ger/eng/spa,
  Default 1/0/0, Versatz +250 ms → Start 0,22678 s, −120 ms → Dauer 1,88 s, A3 2,0 s;
  h264/AAC/MP3/FLAC, 3 Stream-Analysen); Analyse-Cache (Doppelt 0 ffprobe/1 Zeile, parallel
  1 Stream- + 1 Kapitel-Start, geändert 1 neuer Start/2 Audiospuren/UI 55 ms); Überschreibschutz
  (Frage „Sollen sie überschrieben werden?“, Nein → vorhandene MP4 bytegleich erhalten, 0 Zeilen,
  0 `.part`); aktives Ziel abgewiesen; Reservierung blockiert Zielstart (s. A01).
- **Duplikation:** jscpd 5.4.3 (C#, PowerShell, min-lines 4, min-tokens 60): `src` **0 Klone**
  (8263 Zeilen); Gesamtrepo **5 Klone** (46 Zeilen, 0,45 %), ausschließlich `legacy/`.
- **Prüfgrenzen:** Kleine lokale Testmedien, kontrollierte Wrapper-Delays; Statuszelle per
  Reflection `Texte.Status` und Protokoll geprüft (fertige Jobs verlassen die Liste sofort, daher
  keine visuelle Statuszellenmessung); Fehlgeschlagener Untertitel-Export nicht praktisch
  provoziert (`mov_text` nicht in MKV speicherbar; Codepfad: `UntertitelFormat` null →
  `fehler++`, `UtHinweis` „… fehlgeschlagen“, `UtExportFehler` → „ohne UT“, falls nichts
  übernommen/exportiert); der künstliche WM_CLOSE-Randfall aus FIX-057 wurde auftragsgemäß nicht
  erneut untersucht.
- **Version 3.72.0.0**, `1Ausgabe\mkv2mp4_v3.72.exe`: 807.424 B, SHA-256
  `C48A1FBCEF1CB8FE40C63BEF89DEE30FEC28477AFB6EDF78D1B23D51D4F8F9BE`; 37 vor Auftrag vorhandene
  EXEs SHA-256-identisch; `dist\mkv2mp4_v3.72.exe` identisch; Release-Smoke mit externer
  Audiospur (2 Audiospuren im MP4) OK. Übrige Befunde AUD3-006…009, AUD3-013, AUD3-014,
  AUD3-016, AUD3-017 bleiben offen (AUD3-016 bleibt abgeschlossen).

## 19. Nachtrag FIX-059 (2026-12-14, v3.73) – Abschluss AUDIT-003

**Alle verbliebenen Befunde sind bearbeitet; AUDIT-003 ist fachlich abgeschlossen. AUD3-016 bleibt
abgeschlossen.** Abweichend vom ursprünglichen Testplan wurden die GUI-Prüfungen auf Anweisung des
Nutzers abgebrochen; die Nachweise zu FIX-059 sind Codeprüfung, Compiler/Reflection und kurze
technische Tests ohne GUI. Nicht praktisch geprüfte Stellen sind unten ausdrücklich genannt.

- **Quellenschutz-Restmangel (langlebiger `_dialogQuellen`-Kontext):** Ursache: `ReservierungUebernehmen`
  verschob bestätigte Reservierungen aus `_dialogQuellen._reservierungen` in `_dialogQuellen._quellen`.
  Diese festen Quellen wurden nie freigegeben; nach späterem Entfernen einer bestätigten externen
  Tonspur blieb die Datei dauerhaft als Quelle im Dialogkontext und `BereitstellenGeschuetzt` wies
  das Ziel dauerhaft ab („Die erzeugte Ausgabe wird verworfen“). Änderung: `ReservierungUebernehmen(r,
  laufZiel = null)` entfernt den Token atomar unter `SchutzLock` und legt den Eintrag nur noch im
  laufenden Laufkontext (`_laufZiele`) ab; ohne laufenden Lauf wird die Reservierung freigegeben
  (den Schutz zwischen Bestätigung und Start tragen `JobQuellen(j)` sowie `Starten`/
  `QuellkonfliktSetzen`). `QuellschutzSitzung.Uebernehmen` reicht `_laufZiele` durch. `SpurDialog.
  Fortfahren` übernimmt nur Reservierungen ausgewählter externer Spuren und gibt die übrigen
  (abgewählte/entfernte) frei. Gemeinsames `SchutzLock`, stabile Tokens, Dateiidentität und
  verzögerte Freigabe aus FIX-057/FIX-058 bleiben unverändert. Prüfung: Codeprüfung (Aufrufketten,
  Lock, finally/OnClosed). **Nicht praktisch geprüft:** der geplante Dialog-Ablauf „hinzufügen →
  bestätigen → entfernen → Ziel erzeugen“ (GUI-Test abgebrochen).
- **AUD3-006 (Default der ersten Untertitelspur) – technische Einschränkung dokumentiert:** FFmpeg
  9.1-Direktversuche (16 Kombinationen: `forced.mkv` und `plain.mkv` mit `default=0`; `-disposition:s:0
  forced|0`; `-default_mode` ohne/`passthrough`/`infer`/`infer_no_subs`): die erste `mov_text`-Spur
  erhält **immer** `default=1`; `forced`/Disposition werden korrekt übernommen, die
  Default-Kennzeichnung der Quelle lässt sich mit dem MOV/MP4-Muxer nicht auf 0 halten. Die App
  übergibt die Quellflags in `Dispositionen` korrekt (erklärender Code-Kommentar ergänzt); keine
  einfache zuverlässige FFmpeg-Option gefunden, keine Container-Manipulation. Einschränkung in
  Auditbericht, `HANDOVER.md`, `AGENT_STATUS.md` und Code dokumentiert. **Prüfgrenze:** nicht erneut
  mit der App-EXE praktisch ausgeführt (keine GUI-Starts mehr); belegt sind die FFmpeg-Direktaufrufe
  mit denselben Optionen und Stream Copy.
- **AUD3-007 (englische Oberfläche):** Dynamische Texte in `Texte` als DE/EN-Paare überführt:
  `KompatibelText`/`InkompatibelText`, `SpracheName` (German/English/French/…), `SpurTypName`/
  `SpurName`, `Kanaele`, Gründe (`GrundCover`, `VideoPasstNicht`, `GrundTonCodec`,
  `GrundForcedKonvertiert`, `GrundUtCodec`, `GrundAnhang`, `GrundDatenstrom`,
  `GrundBildForcedUnsicher`), Dateiinfo-Labels/Marken (`InfoDatei`, `InfoPfad`, `InfoGroesse`,
  `InfoLaufzeit`, `InfoErstellt`, `InfoGeaendert`, `InfoStandard`, `InfoVersatz`, `InfoNichtMp4`,
  `InfoAbgewaehlt`), Meldungen (`AudioanalyseMeldung`, `DateiInfoMeldung`, `ProtokollFilter`,
  `UtZielNichtAnlegbar`, `UtKeinFreierName`, `UtKeineFortschrittsmeldung`,
  `ZielNichtErstellbar`, `ZielZwischenzeitlichGeaendert`, `SicherungOrt`, `ErsetzenFehlgeschlagen`,
  erweiterte `ZielIstQuelleLauf`). `Spur.KompatibilitaetText`, `Helfer.SpracheName`, `Details`,
  `Bezeichnung`, `AnalysiereAudioDatei`, `IstKompatibel`, `DateiInfoText`, die UT-/Bereitstellungs-
  Fehlerpfade und der Speicherdialog-Filter nutzen sie. Nachweis per Reflection an Dev-EXE und
  Release 3.73 (Assembly.LoadFrom, kein Fenster): für `en` sind Sprach-/Typnamen, Kompatibilitätstext,
  Gründe, `Kanäle`, Dateiinfo-Zeilen und Marken englisch; `de` liefert die bisherigen deutschen Texte.
  **Prüfgrenzen:** keine UIA-Sichtprüfung des laufenden Dialogs (abgebrochen); Protokoll-/Logtexte
  bleiben unverändert deutsch (Diagnose, nicht Teil der Oberflächenlokalisierung).
- **AUD3-008 (sensible Angaben):** In `AGENT_STATUS.md` die privaten IP-/UNC-Angaben durch
  `<NAS-Quelle>`, die lokalen Laufwerkspfade durch `<lokaler Ordner>` ersetzt; weitere aktuelle
  Belege in `MKV-MP4-AUDIT-001.md`, `MKV-MP4-FIX-034-CHECKLISTE.md` und `MKV-MP4-FIX-050-CHECKLISTE.md`
  anonymisiert (`<Netzwerkfreigabe>`, `<Projektordner>`), Fundstelle in AUD3-008 ohne konkreten
  Laufwerkspfad umformuliert. Keine Git-Historie umgeschrieben. Nachweis: Mustersuche über die
  geänderten Dokumente (keine private IPv4, keine UNC-Pfade, keine Laufwerkspfade mit
  Laufwerksbuchstaben); die Projektpfad-Angaben in `AGENTS.md` sind Projektregel und unverändert.
- **AUD3-009 (`HANDOVER.md`):** auf Stand **v3.73** neu gefasst, DE/EN gleichwertig und
  widerspielfrei: Versionsstand v3.73, kein separater Zielordner, Prüfung als Warnung, Untertitel
  (inkl. Forced, Separater Export, Statusmeldungen, AUD3-006-Einschränkung), Übernahme aller
  kompatiblen Video-/Tonspuren, externe Audiodateien, Quellenschutz, Portable-Regeln, Architektur,
  Entscheidungen, Fallstricke, Prüfgrenzen, Build/Release. Verweis auf `AGENT_STATUS.md` als
  maßgeblichen Stand. Nachweis: Doku-Abgleich mit Code/AGENTS/AGENT_STATUS.
- **AUD3-013 (toter Code, Prozessabmeldung):** Entfernt: `MainWindow._prozesse` und
  `_prozessLock` (nie befüllt); `_fertigBytes` samt Schreibstellen; CLI-Parameter `-ziel` und
  ungenutzter `MainWindow`-Konstruktorparameter; `Protokoll.Fehler`; `ProtokollZeile.AusZeile`;
  `Texte.KeineDateiGewaehlt`; `Spur.Handler` samt Zuweisungen/Kopie; `Job.Temp`;
  `TempLoeschen(Job)`; Platzhalter `$BEREIT$`, `$INFOMKV$`, `$INFOHINT$`, `$EXP$`, `$EXPHINT$`
  samt Replace-Zeilen. Im `finally` der Untertitel-Extraktion (`UntertitelExtrahieren`, UT-ffmpeg)
  wird nun `kontext.ProzessEntfernen(p)` aufgerufen statt der nie befüllten MainWindow-Liste. Nachweis:
  erfolgreicher `build.ps1` (0 Fehler), Symbolsuche in `src/WpfMain.cs` (0 Treffer für die toten
  Symbole/Platzhalter; `_prozesse` nur noch im `LaufKontext`), Codeprüfung des finally.
  **Nicht praktisch geprüft:** Laufzeitverhalten der UT-Extraktion (kein GUI-/App-Lauf mehr).
- **AUD3-014 (`TempLoeschen`-Retry):** `TempLoeschen(string)` versucht bis zu 5 Mal mit wachsendem
  Abstand (100/200/300/400 ms = 1 s gesamt) und protokolliert nach dem letzten Fehlschlag die
  Warnung „Temporaere Ausgabe nicht entfernt (…): …“. Nachweis per Reflection: Datei mit exklusivem
  Handle 250 ms gesperrt → nach 312 ms gelöscht (Retry griff); dauerhaft gesperrt → Rückkehr nach
  1025,7 ms, Datei bleibt, Warnung im Protokollpuffer.
- **AUD3-017 (Portable-/Schreibfehler):** `Helfer.ProgrammOrdner` fällt nicht mehr auf
  `Directory.GetCurrentDirectory()` zurück, sondern liefert bei nicht bestimmbarem Ordner einen
  leeren Wert (keine cwd-Abhängigkeit). `LetzterOrdnerDatei`/`LetzterOrdner` behandeln das;
  `LetzterOrdnerMerken`, `Protokoll.Speichern` und `Protokoll.SpeichereFfmpegAusgabe` melden
  Schreib-/Bestimmungsfehler über `Protokoll.Schreibe(Warnung, …)` mit DE/EN-Texten
  (`LetzterOrdnerNichtSpeicherbar`, `ProtokollNichtSpeicherbar`, `DiagnoseNichtSpeicherbar`,
  `ProgrammordnerUnbekannt`), keine Ausweichablage. Nachweis mit C#-Testhost im schreibgeschützten
  Ordner (ACL `WD,AD,WA` verweigert; `AppDomain.BaseDirectory` = Testordner): alle drei Warnungen im
  Protokollpuffer, `Speichern`/`SpeichereFfmpegAusgabe` liefern `null`, 0 Dateien im Test- und
  Arbeitsordner, `ProgrammOrdner` = Testordner. **Prüfgrenzen:** kein Sicht-/UIA-Test des
  Protokollfensters (GUI abgebrochen); der rein theoretische Fall „BaseDirectory und
  Assembly.Location beide leer“ ist nur per Code geprüft.
- **Prüfgrenzen FIX-059:** Die GUI-Testautomatisierung wurde auf ausdrückliche Anweisung des Nutzers
  abgebrochen (keine automatisierten Fensteröffnungen/-schließungen, keine UIA-/Win32-Tests, keine
  wiederholten Programmstarts). Daher keine praktische App-Regression in 3.73 (Remux, externe
  Spuren, Überschreibschutz, UT-Export, Parallelität, Cache) und kein Release-Smoke; diese
  Funktionen wurden in 3.72 praktisch geprüft und in 3.73 nur in den oben genannten Punkten
  geändert. Der zuvor kompilierte Dev-Build und die Release-3.73-EXE wurden nur per
  Assembly-Reflection (Lokalisierung) bzw. Compiler/Symbolsuche geprüft.
- **Duplikation:** jscpd 5.4.3 (C#, PowerShell, min-lines 4, min-tokens 60): `src` **0 Klone**
  (8346 Zeilen, 54633 Tokens); Gesamtrepo **5 Klone** (46 Zeilen, 0,45 %; 392 Tokens, 0,56 %),
  ausschließlich `legacy/`.
- **Version 3.73.0.0**, `1Ausgabe\mkv2mp4_v3.73.exe`: 812.032 B, SHA-256
  `9A1CFDC1A2730B1DFD7F1FD8BBE81CC8A63D5B80F92D9530DD018241640003A5`; 39 vor Auftrag vorhandene
  EXEs SHA-256-identisch; `dist\mkv2mp4_v3.73.exe` identisch. Kein Tag, kein Release, kein
  Force-Push, keine GitHub Actions.
