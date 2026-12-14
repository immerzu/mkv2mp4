# MKV-MP4-AUDIT-003 — Prüfcheckliste

**Stand:** 2026-12-14 · **Version:** 3.64 · **Ausgangscommit:** `0bc45f8f1b945ae57725546387408d953f15f901`
**Bericht:** `MKV-MP4-AUDIT-003.md` · **Status:** bestanden / Befund / teilweise geprüft / nicht prüfbar / nicht anwendbar

| ID | Prüfpunkt | Status | Kurzbeleg / Bezug |
|---|---|---|---|
| A01.1 | Lokaler HEAD, Arbeitsbaum, Branch, Remote | bestanden | HEAD = origin/main = `0bc45f8…`; Arbeitsbaum vor Audit sauber |
| A01.2 | version.txt, VersionInfo.cs, EXE-Version | bestanden | 3.64 / 3.64.0.0 / 3.64.0.0; `version.txt` = `3.64` |
| A01.3 | FFmpeg-/FFprobe-Version | bestanden | `ffmpeg`/`ffprobe` 9.1-full_build-www.gyan.dev |
| A01.4 | EXE-Bestand und Prüfsummen | bestanden | 13 EXEs (dist, dist\test, 1Ausgabe) vor/nach Audit SHA-256-identisch |
| A01.5 | Inventar aktive Dateien, Klassen, Methoden, Ereignisse, Buildskripte | bestanden | 6866 Zeilen `src/WpfMain.cs`; 28 Typen; 259 Methodentreffer; 26 Click- + 10 weitere Bindungen; 3 P/Invoke |
| A02.1 | Datei-/Ordnerauswahl, Drag-and-drop, rekursives Einlesen | Befund | rekursiv + Junction-Schutz praktisch OK; **AUD3-002** (Wildcard `.mkv` erfasst `.mkvx`/`.mkv2`), **AUD3-010** (Drop-Suche synchron); Drag-and-drop nicht praktisch ausgelöst |
| A02.2 | Einzeldateien, Stapelverarbeitung, Mehrfachauswahl | bestanden | Einzeldatei, 5er-/6er-Stapel, 3 Dateien rekursiv; `-dateien` und Ordnerquelle |
| A02.3 | Verlustfreier Remux sämtlicher unterstützter Video-/Audiocodecs | teilweise geprüft | h264/HEVC nicht abschließend: praktisch h264 + AAC/AC3/MP3 per `streamhash` (SHA-256 je Strom identisch); übrige Codec-Liste nur Code/Doku |
| A02.4 | Mehrere Video- und Tonspuren | bestanden | 2 Video + 3 Audio: alle Streamhashes identisch; Reihenfolge/Tags erhalten |
| A02.5 | Externe Audiodateien, Bezeichnung, Sprache, Default, Zeitversatz | teilweise geprüft | 2 externe Spuren aus `ext.mka` hinzugefügt, Sprache/Titel/`handler_name` erhalten, längere Tonspur bleibt erhalten; Default-Änderung und Versatz nur Code geprüft |
| A02.6 | Forced Subtitles, Text-/Bilduntertitel, Untertitelexport | Befund | Forced-SRT → `mov_text` + `forced`; SRT-Export mit Kollisionsnummerierung praktisch OK; **AUD3-003** („ohne UT“ trotz enthaltener/exportierter UT), **AUD3-006** (erste UT im MP4 zusätzlich `default=1`); PGS/VobSub nicht praktisch geprüft |
| A02.7 | Kapitel, Metadaten und Dateizeitstempel | bestanden | 2 Kapitel, Titel `Multi Test`, Sprachtags, `handler_name`; Erstellungs-/Änderungszeit der MKV übernommen |
| A02.8 | Audio-Schnellprüfung und abschließende Integritätsprüfung | bestanden | Audio-Prüfung 3 Stichproben (125–214 ms); Paket-/Dauerprüfung; 114,8-MB-Datei in 0,3 s geprüft |
| A02.9 | Beschädigte, unvollständige und inkompatible Quellen | teilweise geprüft | abgeschnittene MKV → MP4 0,214 s statt 6,021 s mit Prüfwarnung; ohne Video → Fehler, keine MP4; PCM-Audio mit `-alle` verworfen (**AUD3-005**); TrueHD nicht praktisch geprüft |
| A02.10 | Fortschrittsanzeigen, Statusmeldungen, Fehlerbehandlung | Befund | Pause/Fortsetzen/Abbruch/Neustart praktisch OK; **AUD3-001** („2 von 3“ bei 3 fertigen Dateien), **AUD3-003**, **AUD3-005** |
| A03.1 | Schutz sämtlicher Originaldateien | bestanden | Quellen in allen Tests unverändert; Hardlink-Tests: Quelle/Ziel-Hardlink unangetastet |
| A03.2 | Schutz vorhandener MP4-Dateien | bestanden | Sentinel mit `-behalten` unverändert; Abbruch mit `-ueberschreiben` ließ alte 114,8-MB-MP4 byte-identisch |
| A03.3 | Überschreibfreigaben und zwischenzeitlich veränderte Zieldateien | teilweise geprüft | Logik gelesen (Größe/mtime, Laufbindung, erneute Prüfung in `BereitstellenKern`); kein praktischer Race-Test |
| A03.4 | Hardlinks, Symlinks, unterschiedliche Pfadschreibweisen | teilweise geprüft | Self- und Cross-Hardlink praktisch blockiert; Symlink/Pfadschreibweise/Groß-Kleinschreibung nur Code (`DateiIdentitaet`) |
| A03.5 | Dynamische Quellenreservierungen und stabile Registrierungstokens | teilweise geprüft | Token-Mechanik gelesen; externe Auswahl/Übernahme praktisch, Konflikt-Race nicht praktisch |
| A03.6 | Gleichzeitiger Zugriff mehrerer Jobs und Programminstanzen | teilweise geprüft | 3 parallele Jobs praktisch; mehrere Programminstanzen nur Codeanalyse |
| A03.7 | Temporäre Dateien, Wiederherstellung und Abbruchbereinigung | bestanden | Abbruch: 0 `.mkv2mp4-part`, 0 `.mkv2mp4-alt`; alte MP4 intakt; Prozess endet nach ~0,5 s Bereinigung; **AUD3-014** (P4-Retry-Hinweis) |
| A03.8 | FFmpeg-Argumente, Pfadbehandlung und Prozesssicherheit | teilweise geprüft | `UseShellExecute=false`, `Helfer.Q` mit Backslash-Härtung, feste Argumentlisten; keine Injection-Tests; Prozesswaisen siehe A04.4 |
| A03.9 | Portable Datenhaltung und Protokollbegrenzung | teilweise geprüft | Logs im EXE-Unterordner `log\` praktisch; Rotationsgrenzen (20/5 MB) nur Code; **AUD3-017** (P4) |
| A03.10 | Sensible Angaben im Repository | Befund | **AUD3-008**: `AGENT_STATUS.md` Zeilen 80, 157, 378, 607 |
| A04.1 | 1–3 parallele Konvertierungen | Befund | 3 parallel praktisch OK; **AUD3-001** (Zähl-Race), **AUD3-004** („Aktiv: 3/1“ nach Änderung während des Laufs) |
| A04.2 | Pause, Fortsetzung, Abbruch und Neustart | bestanden | Pause: 3 fertig, 2 wartend; Fortsetzen: 5/5; Abbruch: 3× Bereit; Neustart danach: 2/2 |
| A04.3 | Programmende während laufender Verarbeitung | bestanden | Schließen während Remux (Part-Datei erkannt): Prozess endet, alte MP4 unverändert, keine Reste |
| A04.4 | Prozessüberwachung und vollständige Prozessbereinigung | Befund | **AUD3-012**: Schließen während des Einlesens lässt `ffprobe` verwaisen (praktisch mit langsamem Test-`ffprobe`) |
| A04.5 | Hängende FFmpeg-/FFprobe-Prozesse | teilweise geprüft | Watchdogs im Code: 10 min Remux/UT, 60 s ffprobe, größenabhängiges Paketlimit; kein echter Hänger erzeugt |
| A04.6 | Warteschlange und nachträglich hinzugefügte Dateien | teilweise geprüft | Pause-Warteschlange praktisch; Hinzufügen während des Laufs nur Code; **AUD3-015** (P4) |
| A04.7 | Dialoge während paralleler Verarbeitung | teilweise geprüft | Spurdialog, Verlustdialog, Abbruch/Neustart praktisch; paralleler Dialog-Race nicht erzwungen |
| A04.8 | Fehlende Schreibrechte, voller Datenträger, Netzwerkunterbrechung | nicht prüfbar | nicht ohne Eingriff in die Umgebung reproduzierbar |
| A04.9 | Race Conditions, Deadlocks, Ressourcenfreigabe | Befund | **AUD3-001** praktisch nachgewiesen; **AUD3-013**, **AUD3-015** Code; keine Deadlocks beobachtet |
| A05.1 | CPU, RAM, Startzeit, Einlesedauer, Remux-Dauer, Prüfzeit | bestanden | Messwerte im Bericht (Start 383 ms; 114,8 MB: Remux 0,4 s, Prüfung 0,3 s; max. 141 MB RAM) |
| A05.2 | Unnötige Lesevorgänge, Mehrfachanalysen, Prozessstarts, UI-Blockaden | Befund | **AUD3-010** (Drop-Suche synchron), **AUD3-011** (Audio-Analyse/Dateiinfo synchron im UI-Thread); Audio-Prüfung selbst nur 3 Stichproben |
| A05.3 | NAS-/SMB-/UNC-Verhalten | nicht prüfbar | keine sichere Netzwerk-Testumgebung in diesem Lauf; Produktivdaten nicht angefasst |
| A06.1 | Alle Buttons, Dialoge, Bedienelemente, Zustände praktisch | teilweise geprüft | Start, Pause, Fortsetzen, Abbruch, Spuren, Spurdialog, Verlustdialog/Abbrechen, Checkboxen, ComboBox, nativer Audiodialog; nicht alle Kontextmenüs/Protokollfenster/Dateiinfo |
| A06.2 | Button „Tonspuren hinzufügen/ auswählen“ | bestanden | DE/EN exakt; bei 820 und 760 logisch (175 %: 1435×728 bzw. 1330×658) Breite 260 logisch, Text vorhanden |
| A06.3 | Overlay-Hinweise und Mausbewegung | bestanden | DE/EN-Hinweis erscheint; >150 ms nach Klick echte Mausbewegung → weg; erneuter Klick → wieder da; 150-ms-Sperre bekannt |
| A06.4 | Fenstergrößen, DPI-Skalierung, abgeschnittene Texte | teilweise geprüft | System bei 175 %; 820/760 logisch geprüft; andere Dialoge/Mindestgrößen nicht vollständig |
| A06.5 | Deutsche und englische Oberfläche | Befund | **AUD3-007**: Spurzeilen/Gründe und Dateiinfo im EN-Modus teilweise deutsch |
| A06.6 | Eindeutige Rückmeldungen bei Fehlern und fehlenden Voraussetzungen | Befund | Overlay/Fehlermeldungen mit Grund OK; **AUD3-003**, **AUD3-005** (irreführende/fehlende Zusammenfassung) |
| A07.1 | Logikfehler, ungenutzter Code, Redundanzen, Wartungsrisiken | Befund | **AUD3-013**, **AUD3-014**, **AUD3-015**, **AUD3-016**, **AUD3-017** (überwiegend P4) |
| A07.2 | Duplikations-Audit jscpd (bisherige Einstellungen) | bestanden | jscpd 5.4.3, min-lines 4/min-tokens 60: `src` 0 Klone; Gesamtrepo 5 Klone (46 Zeilen, 0,53 %), alle in `legacy/` |
| A07.3 | Buildskript, Versionskonsistenz, Schutz vorhandener EXEs | bestanden | Kollisionswächter praktisch: Release/`-Test`/falsche Version brechen vor jeder Änderung ab; `version.txt`/Quellen/EXEs danach identisch |
| A07.4 | README, AGENTS, HANDOVER, AGENT_STATUS mit Implementierung abgleichen | Befund | **AUD3-008** (sensible Daten), **AUD3-009** (HANDOVER veraltet); README/AGENTS im Übrigen konsistent |
| A07.5 | Befunde aus AUDIT-001 und AUDIT-002 aktuell einordnen | bestanden | Tabelle im Bericht: AUD-001…008; AUD2-001…015 (AUD2-009 teilweise wieder offen, AUD2-014 dokumentiert) |
| A07.6 | Technische Aussagen zu FFmpeg/MP4/Sicherheit an Primärquellen prüfen | bestanden | ffmpeg.org/security.html und Microsoft `ReplaceFileW` am 2026-12-14 abgerufen; lokale FFmpeg-9.1-Hilfe |
| A08.1 | Befunde klassifizieren und Bericht erstellen | bestanden | 17 Befunde (AUD3-001…017): 5× P2, 7× P3, 5× P4, kein P0/P1; Bericht `MKV-MP4-AUDIT-003.md` |

## Statusbilanz

| Status | Anzahl |
|---|---|
| bestanden | 22 |
| Befund | 12 |
| teilweise geprüft | 14 |
| nicht prüfbar | 2 |
| nicht anwendbar | 0 |
| **Gesamt** | **50** |

## Verwendete Testmittel

- Arbeitskopie der Release-EXE: `%TEMP%\opencode\audit003\bin\mkv2mp4_v3.64.exe`
  (identische SHA-256 wie `1Ausgabe\mkv2mp4_v3.64.exe`; Logs dadurch nicht in `1Ausgabe\`).
- Synthetische Testmedien in `%TEMP%\opencode\audit003\`: `multi.mkv` (2 Video, 3 Audio, 2 SRT, 2 Kapitel),
  `single.mkv`, `gross.mkv` (114,8 MB), `ext.mka` (2 Tonspuren), `kaputt_single.mkv` (40 KB), `keinvideo.mkv`,
  `pcm.mkv`; Testordner `tests\*`, Skripte `audit_lib.ps1`, `run_cli.ps1`, `ui_*.ps1`.
- Für AUD3-012: `slowbin\ffprobe.exe` als reines Testwerkzeug (schläft 20 s) neben einer EXE-Kopie.
- Keine Produktivdaten, keine Original-EXE und kein Quellcode verändert; Testmedien/-ordner und Test-EXE-Kopie entfernt, Skripte/Logs als Nachweise in `%TEMP%\opencode\audit003` belassen.

## Nachtrag FIX-056/FIX-057 (v3.70/v3.71)

Die Tabelle oben dokumentiert den Audit-Snapshot v3.64. Für die inzwischen behobenen Befunde gilt:

- **A02.1 / AUD3-002, AUD3-010:** exakte `.mkv`-Prüfung und asynchrones Drag-and-drop seit
  v3.69 (FIX-055) behoben; in v3.70/v3.71 weiter geprüft (Filter `gut.mkv,gross.MKV,tief.mkv`).
- **A03.5 / Reservierungen:** seit v3.70 asynchron koordiniert; seit v3.71 (FIX-057) bleiben
  Reservierungen bis zum tatsächlichen Analyseende wirksam (`_dialogQuellen`,
  `AnalyseBeendetAufraeumen`), Zielkonflikte werden auch nach Dialogschluss erkannt
  (3× praktisch geprüft), danach vollständig freigegeben.
- **A04.3 / A04.9 / A05.2 / AUD3-011:** synchrone Audio-/Dateiinfo-Analysen seit v3.70 im
  Hintergrund (Cache, Absagen/Abbruch, Info-Cache); seit v3.71 nur erfolgreiche Analysen im
  Cache, Zustandsprüfung vor/nach Analyse, Info-Text aus aktuellen Job-Spuren (Sprache, Titel,
  Default, Versatz, Auswahl), maximale Wiederholung 2, stets 0 ffprobe bei Einstellungsänderung.
- **A04.6 / AUD3-015:** Zusammenführen konkurrierender Einlesevorgänge seit v3.69/v3.70;
  historische ausgeblendete Dateien bleiben bei erneuter Zugabe während eines Scans erhalten
  (3× geprüft, keine Duplikate).
- **A07.1 / A07.2:** Produktivcode-Duplikat in `DateiInfoArbeit` in v3.71 beseitigt; jscpd 5.4.3:
  `src` 0 Klone (8127 Zeilen), Gesamtrepo 5 Klone (46 Zeilen, 0,46 %), nur `legacy/`.
- **Offen:** AUD3-003…009, AUD3-013, AUD3-014, AUD3-016, AUD3-017 (nicht Gegenstand von
  FIX-056/FIX-057). Randfall: Nachlauf von 3,5–6,5 s in 1 von 8 Läufen beim Schließen des
  Hauptfensters während modaler Audioanalyse (kein dauerhafter Deadlock, 0 Waisen).
- **Stand:** Version 3.71.0.0, `1Ausgabe\mkv2mp4_v3.71.exe` 803.328 B, SHA-256
  `9A12127BA4A78F59905D724FE608CB1F9A43D7D193565C64B98C6942DBB31ED9`; Details im Bericht,
  Nachtrag 17.

## Nachtrag FIX-058 (v3.72)

- **A02.6 / A02.10 / A06.6 / AUD3-003:** Statuszelle, Tooltip, Abschluss und Protokoll
  unterscheiden übernommene (`mov_text`, `forced=1`), separat exportierte (`plain.ger.srt`),
  tatsächlich ausgelassene Untertitel und fehlgeschlagene Exporte; „Fertig (ohne UT)“ bzw.
  „ohne Untertitelspur(en)“ nur noch bei tatsächlich fehlenden Untertiteln. Forced-Warnungen
  unverändert.
- **A04.9 / A05.2 / AUD3-004:** Paralleleinstellung ist während Lauf/Pause gesperrt und danach
  frei; Scheduler-Guard `AktiveAnzahl() >= ParallelAnzahl()`. Praktisch: Parallelität 1 →
  „Aktiv: 1/1“, MaxAktiv 1, 5/5 MP4; Parallelität 3 → „Aktiv: 3/3“, MaxAktiv 3, 6/6 MP4;
  0 Nennerabweichungen.
- **A02.9 / A06.6 / AUD3-005:** Verworfene Tonspuren werden getrennt gemeldet: inkompatibel
  („nicht MP4-fähig und nicht übernommen“) vs. bewusst abgewählt („bewusst abgewählt und nicht
  übernommen“), in Statuszelle („Fertig (Audio verworfen)“/„Fertig (Audio abgewählt)“), Tooltip,
  Protokoll und Abschluss („mit verworfener Tonspur“); vollständig übernommene Tonspuren ohne
  Warnung.
- **A03.5 / Quellenschutz:** gemeinsames `LaufKontext.SchutzLock` macht Prüfung und Registrierung
  von Reservierungen und Zielen atomar; `BereitstellenGeschuetzt` prüft zusätzlich den
  Dialog-Kontext. Praktisch: Reservierung blockiert Zielstart bis zum Analyseende, danach
  erfolgreicher Zielstart; aktives Ziel als Quelle abgewiesen, danach frei.
- **A07.2:** jscpd 5.4.3: `src` 0 Klone (8263 Zeilen); Gesamtrepo 5 Klone (46 Zeilen, 0,45 %),
  nur `legacy/`.
- **Offen:** AUD3-006…009, AUD3-013, AUD3-014, AUD3-017 (AUD3-016 bleibt abgeschlossen).
  Prüfgrenzen: Statuszelle per Reflection/Protokoll; Export-Fehlerfall nur Code; künstlicher
  WM_CLOSE-Randfall nicht erneut untersucht.
- **Stand:** Version 3.72.0.0, `1Ausgabe\mkv2mp4_v3.72.exe` 807.424 B, SHA-256
  `C48A1FBCEF1CB8FE40C63BEF89DEE30FEC28477AFB6EDF78D1B23D51D4F8F9BE`; Details im Bericht,
  Nachtrag 18.

## Nachtrag FIX-059 (v3.73) – Abschluss AUDIT-003

- **Quellenschutz-Restmangel:** `ReservierungUebernehmen` legt bestätigte Reservierungen nur noch
  atomar im laufenden Laufkontext ab statt dauerhaft in `_dialogQuellen._quellen`;
  `SpurDialog.Fortfahren` übernimmt nur ausgewählte externe Spuren und gibt die übrigen frei.
  Gemeinsames `SchutzLock`, Tokens und Dateiidentität aus FIX-057/058 erhalten. Beleg:
  Codeprüfung; praktischer Dialogtest abgebrochen (Nutzeranweisung).
- **AUD3-006:** FFmpeg 9.1-Muxer setzt die erste `mov_text`-Spur stets `default=1` (16
  Direktversuche: zwei Quellen, `-disposition:s:0 forced|0`, `-default_mode` ohne/passthrough/
  infer/infer_no_subs). Keine einfache zuverlässige Lösung; keine Container-Manipulation;
  Einschränkung in Auditbericht, HANDOVER, AGENT_STATUS und Code dokumentiert.
- **AUD3-007:** Dynamische Texte (Sprach-/Typnamen, Kompatibilitätsgründe, Kanäle,
  Dateiinfo-Labels, UT-/Bereitstellungs-/Audioanalyse-/Dateiinfo-Meldungen, Speicherdialog-Filter)
  als DE/EN-Paare in `Texte`; Reflection-Nachweis an Dev- und Release-3.73-EXE (EN vollständig
  englisch, DE wie zuvor). Keine UIA-Sichtprüfung (abgebrochen); Logtexte bleiben deutsch.
- **AUD3-008:** `AGENT_STATUS.md` und weitere aktuelle Doku-Belege anonymisiert (`<NAS-Quelle>`,
  `<lokaler Ordner>`, `<Netzwerkfreigabe>`, `<Projektordner>`); keine Git-Historie umgeschrieben.
  Nachweis: Mustersuche über die geänderten Dokumente.
- **AUD3-009:** `HANDOVER.md` auf v3.73 neu gefasst (DE/EN gleichwertig, Widersprüche beseitigt).
- **AUD3-013:** Tote Symbole entfernt (`MainWindow._prozesse`/`_prozessLock`, `_fertigBytes`,
  `-ziel`/Konstruktorparameter, `Protokoll.Fehler`, `AusZeile`, `KeineDateiGewaehlt`,
  `Spur.Handler`, `Job.Temp`, `TempLoeschen(Job)`, Platzhalter `$BEREIT$`/`$INFOMKV$`/
  `$INFOHINT$`/`$EXP$`/`$EXPHINT$`); UT-finally nutzt `kontext.ProzessEntfernen(p)`. Beleg:
  Build, Symbolsuche, Codeprüfung; kein Laufzeittest der UT-Extraktion.
- **AUD3-014:** `TempLoeschen` mit 5 Versuchen (100/200/300/400 ms); Reflection-Test: Freigabe
  nach 250 ms → gelöscht nach 312 ms; Dauer-Sperre → 1025,7 ms, Datei bleibt, Warnung
  protokolliert.
- **AUD3-017:** `ProgrammOrdner` ohne cwd-Fallback; `LetzterOrdnerMerken`, `Protokoll.Speichern`
  und `Protokoll.SpeichereFfmpegAusgabe` melden Schreibfehler im Fensterprotokoll. Testhost im
  schreibgeschützten Ordner: drei Warnungen, Rückgaben `null`, 0 Ausweichdateien.
- **Prüfgrenzen:** GUI-Testautomatisierung auf Nutzeranweisung abgebrochen; keine Fenster-/UIA-/
  Win32-Tests, keine wiederholten Programmstarts, kein Release-Smoke und keine App-Regression in
  3.73. Nicht praktisch geprüft: Quellenschutz-Übernahme/Entfernen im Dialog,
  UT-Prozessabmeldung zur Laufzeit, Sichtprüfung der englischen Oberfläche, Protokollfenster-
  Hinweis. AUDIT-003 fachlich abgeschlossen; AUD3-016 bleibt abgeschlossen.
- **A07.2:** jscpd 5.4.3: `src` 0 Klone (8346 Zeilen, 54633 Tokens); Gesamtrepo 5 Klone
  (46 Zeilen, 0,45 %), nur `legacy/`.
- **Stand:** Version 3.73.0.0, `1Ausgabe\mkv2mp4_v3.73.exe` 812.032 B, SHA-256
  `9A1CFDC1A2730B1DFD7F1FD8BBE81CC8A63D5B80F92D9530DD018241640003A5`; 39 vorherige EXEs
  SHA-256-identisch; Details im Bericht, Nachtrag 19.
