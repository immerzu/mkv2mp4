# mkv2mp4 — Audit-Checkliste AUDIT-001

Ausgangscommit: `2856f19f0755eac98e6ad0f15f493af853a5ba41` · Version 3.43 · Stand 2026-12-02
Prüfumfang: `src/WpfMain.cs` (4.107 Zeilen), `src/VersionInfo.cs` (generiert), `src/app.manifest`,
`build.ps1`, `tools/make-icon.ps1`; `legacy/*` (4 Dateien, nicht im Build → ausgeschlossen).

Status: **B**estanden · **F** Befund · **T**eilweise · **N**icht prüfbar · **NA** nicht anwendbar

## A01 – Quellcode und Architektur

| Punkt | Status | Ergebnis |
|---|---|---|
| Alle aktiven Dateien untersucht, ausgeschlossene begründet | B | Aktiv: `WpfMain.cs`, `VersionInfo.cs`, `app.manifest`, `build.ps1`, `make-icon.ps1`. `legacy/*` (WinForms/PowerShell, 1.426 Zeilen) wird von `build.ps1` nicht kompiliert → ausgeschlossen, dokumentiert. |
| Struktur, Klassen, Methoden, Verantwortlichkeiten, Zustand | B | Eine Klasse `MainWindow` mit 278 Methoden; `Job`/`Spur` als Modelle; `Protokoll`, `Helfer`, Dialoge. Zustand: `_jobs` (sichtbar), `_alleJobs` (Lauf), `_warteschlange`, `_pruefWarteschlange`. |
| Logikfehler, toter Code, Komplexität | F | MKV-AUD-005 (totes Feld `AudioFehler`). Große Datei (4.107 Zeilen) bewusst nicht als Befund gewertet. |
| Exception-Behandlung, Ressourcen, Wartbarkeit | F | MKV-AUD-002 (kein Timeout in `Helfer.Run`); Prozesse werden in `finally` freigegeben und aus der Liste entfernt (B). |
| Duplikations-Audit (jscpd 5.4.3) | B | 0 Klone (C#, PowerShell, min-lines 4, min-tokens 60). |

## A02 – Medienverarbeitung

| Punkt | Status | Ergebnis |
|---|---|---|
| FFmpeg-/FFprobe-Aufrufe, Parameter, Mapping, Codecs | B | `-c copy -map_metadata 0 -map_chapters 0 -movflags +faststart` (nur lokal), `-map 0:<typ>:<nr>` je ausgewählter Spur, `-disposition` für Standardspuren, `-y`, `-nostdin`, `-progress pipe:1`. Kein Neukodieren. |
| Verlustfreies Remuxing, vollständige Spurübernahme | B | Praktisch: h264+aac inkl. Kapitel/Metadaten; Datenstrom `timed_id3` wird mit Hinweis verworfen. |
| Metadaten, Kapitel, Untertitel, Datenströme, inkompatible Spuren | B | `-map_chapters 0`, `-map_metadata 0`; Untertitel nur mit MP4-Codec, sonst Hinweis/Separat-Export; Datenströme mit Hinweis. |
| Sonderfälle MPEG-TS, AAC/ADTS, beschädigt, Zeitstempel, Pakete | F | TS/AAC-Fälle untersucht (Burning Bright, Balls Up, The Runner, V H S Beyond). FIX-028/029/3.38–3.42 belegt. MKV-AUD-006 (Doku). |
| Wiedergabe, A/V-Sync, HDR, Spulen | T | Wiedergabe/Spulen auf TV/Kodi durch Nutzer bestätigt (frühere Versionen); HDR-Metadaten nicht praktisch geprüft (kein HDR-Material). |

## A03 – Audio- und Integritätsprüfung

| Punkt | Status | Ergebnis |
|---|---|---|
| Audio-Schnellprüfung: Abdeckung, Erkennung, Zeitlimit, nur lokal | B | 3 Stichproben à 2 s, alle Tonspuren gemeinsam, 5-s-Limit, nur lokale Laufwerke; 122–350 ms/Datei (60 s) und 289 ms (4K/127 MB). Netzwerk-Datei übersprungen (belegt). |
| Integritätsprüfung: Richtigkeit, Aussagekraft | F | MKV-AUD-008 (2 vollständige Dateidurchläufe je Datei); Paketvergleich seit v3.40 korrekt (nur weniger = Verlust), Dauer ±1 s. |
| Falsche Fehler-/Erfolgsmeldungen | B | Fehlalarme aus v3.37/v3.39/v3.40 behoben und belegt; nicht blockierend (Nutzerentscheidung v3.41). |
| Unnötige Lesevorgänge, Netzwerkbelastung | F | MKV-AUD-008; Audio-Prüfung überspringt Netzwerk (B). |

## A04 – Dateisicherheit und Datenverlust (Priorität)

| Punkt | Status | Ergebnis |
|---|---|---|
| Alle dateiverändernden/-löschenden Operationen | F | MKV-AUD-001: `Aufraeumen` löscht `j.Ziel`; `-y` überschreibt direkt. |
| Schutz MKV und vorhandener MP4 | F | MKV unangetastet (B); vorhandene MP4 beim Überschreiben gefährdet (MKV-AUD-001, praktisch belegt). |
| Überschreibbestätigung, Zielerstellung, Kollisionen, Bereinigung | F | MKV-AUD-001; `SchreibeEindeutig` für Logs atomar (B). |
| Abbruch, Rechte, voller Datenträger, Netzabbruch | T | Abbruch praktisch (MKV-AUD-001); Rechte praktisch („Keine Schreibrechte am Ziel"); voller Datenträger/Netzabbruch nicht praktisch geprüft. |
| Pfade, Verknüpfungen, Netzp fad, Gleichzeitigkeit, Races | T | Pfad-Quoting `Helfer.Q`; `-nostdin`; Reparse-Points bei Audio-Prüfung übersprungen; gleichzeitige Instanzen nicht praktisch geprüft. |

## A05 – Prozesssteuerung und Stabilität

| Punkt | Status | Ergebnis |
|---|---|---|
| Prozessstarts, Argumente, stdout/stderr, Exitcodes | B | Eigene Prozesslisten, Quoting, stderr-Auswertung (FIX-028), AVERROR-Mapping. |
| Threads, Dispatcher, Parallelität, Timeouts, Deadlocks | F | MKV-AUD-002 (kein Timeout bei ffprobe); MKV-AUD-003 (Einlesen im UI-Thread). Prüf-Tasks nutzen `Dispatcher.Invoke` ohne Rückwärts-Warten → kein Deadlock beobachtet. |
| Pause, Abbruch, Neustart, Schließen praktisch | B | Abbruch (0 %), Neustart (100 %), Pause (Restzeit „pausiert") in früheren Läufen belegt. |
| Hintergrundprozesse, Speicher, Ressourcen | B | Prozesse werden beendet/freigegeben; keine Restprozesse nach Tests; 229 MB WorkingSet bei 198 Dateien. |

## A06 – Funktionalität und Benutzeroberfläche

| Punkt | Status | Ergebnis |
|---|---|---|
| Alle Benutzerfunktionen | B | Übersicht im Bericht; Kernfunktionen praktisch geprüft. |
| Dateiauswahl, rekursive Suche, Drag & Drop, Mehrfachauswahl, Entf, Kontextmenüs | B | Entf-Mehrfachauswahl (v3.33), Drag & Drop (OnDrop), rekursive Suche praktisch belegt. |
| Listenverwaltung, Spurauswahl, Überschreibdialog, sofortiges Entfernen | B | Übersprungene Dateien verschwinden sofort (v3.43, belegt); Spurauswahl praktisch belegt. |
| Fortschritt, Zähler, Geschwindigkeit, Restzeit | F | MKV-AUD-007 (Status „Bereit" statt „Nichts zu tun"); 0 % nach Lauf (v3.42, belegt). |
| Oberfläche, Skalierung, DE/EN, Protokollfenster, Laufschrift | T | DE/EN-Umschaltung, 100 %/175 % beobachtet; 125 %/150 % nicht geprüft. Protokollfenster behält Lauf (v3.36). |

## A07 – Performance und Ressourcen

| Punkt | Status | Ergebnis |
|---|---|---|
| Start, Einlesen, Stapel messen | B | Start ~0,3 s; Einlesen 198 Dateien (Netzwerk) ~38 s (UI blockiert, MKV-AUD-003); Lauf 174 s. |
| Audio-Prüfung, Remux, Integritätsprüfung | B | Audio 122–350 ms; Remux 1,4 GB 8 s, Prüfung 3,7 s; 100 MB <1 s. |
| CPU, RAM, Datenträger, Netzwerk, UI-Reaktionsfähigkeit | T | RAM 229 MB; Netzwerkdurchsatz 9–12 MB/s (früher); UI während Einlesen blockiert (MKV-AUD-003). |
| Unnötige Prozessstarts, Mehrfachzugriffe | F | MKV-AUD-008 (6 ffmpeg-Prozesse/Datei bei Audio-Prüfung). |

## A08 – Sicherheit, Portabilität, Abhängigkeiten

| Punkt | Status | Ergebnis |
|---|---|---|
| FFmpeg-/FFprobe-Version, Herkunft, Suchpfade | B | ffmpeg/ffprobe **9.1-full_build (gyan.dev)**, `C:\Users\lolo\AppData\Local\Microsoft\WinGet\Links\`; `FindTool` sucht zuerst neben der EXE, dann PATH. |
| Sicherheitslücken, unsichere Aufrufe, manipulierte Medien | T | Keine Shell (`UseShellExecute=false`), Argumente gequotet, `-nostdin`; ffmpeg 9.1 aktuell (Security-Seite geprüft). Manipulierte Medien = Risiko im ffmpeg-Parser (extern). |
| Portable-Regeln (`lastdir.txt`, `log\`) | B | `ProgrammOrdner()` = EXE-Verzeichnis; Logs in `log\`; keine AppData/Registry/Temp-Nutzung im Produktivcode (Tests getrennt). |
| Protokollierung, Rotation, Grenzen, sensible Daten | F | MKV-AUD-004 (`ffmpeg_*.txt` ohne Rotation); `mkv2mp4_*.log` 20 Dateien/5 MB (B); keine sensiblen Daten beobachtet. |

## A09 – Build, Tests, Dokumentation

| Punkt | Status | Ergebnis |
|---|---|---|
| Buildskripte, Compiler, Manifest, Version, Artefakte | B | `build.ps1` (csc, /win32icon, /win32manifest, /resource), Version aus `version.txt`, `VersionInfo.cs` generiert; EXE in `dist\` und `1Ausgabe\`. |
| Kontrollbuild isoliert, ohne Release-EXE zu überschreiben | B | Testbuilds nach `C:\Users\lolo\AppData\Local\mkv2mp4-audit\test-build\` (csc direkt) – Release-EXE unberührt. |
| Tests: Aussagekraft, Sicherheit, Abdeckung | T | Keine automatisierten Unit-Tests; Prüfungen über UI-Automation auf separatem Desktop (Skripte in `mkv2mp4-audit\`). |
| Quelle/Version/Tag/Release | N | Audit ohne Netzwerkabgleich; lokal: Version 3.43, Tag v3.43 vorhanden (letzter veröffentlichter Stand geprüft in REL-027 für 3.34). |
| README, AGENTS.md, AGENT_STATUS.md: Aktualität, Widersprüche | F | MKV-AUD-006 (README: „100 % am Ende" überholt); AGENTS.md Release-Body-Regel aktualisiert (B). |

## A10 – Online-Recherche

| Punkt | Status | Ergebnis |
|---|---|---|
| Technische Doku, Fehler, Sicherheit recherchieren | B | ffmpeg-Security-Seite (CVE-Liste), OWASP Secure Code Review (Methodik), MSDN ProcessStartInfo/Threading (Abruf 2026-12-02). |
| Erkenntnisse mit Implementierung vergleichen | B | `-nostdin`, Quoting, stderr-Auswertung, Timeout-Lücke (MKV-AUD-002) bestätigt durch MSDN-Doku (WaitForExit ohne Timeout blockiert). |
| Risiken und Prüfaufgaben ableiten | B | Siehe Bericht. |
| Quellen mit URL/Abrufdatum/Relevanz | B | Im Bericht dokumentiert. |
