# MKV-MP4-FEATURE-046 — Arbeitscheckliste

**Stand:** 2026-12-11 · **Version:** 3.60 · **Build:** `1Ausgabe\mkv2mp4_v3.60.exe`
(769.024 B, SHA-256 `ACA77395D9A1C9D170D11284D42D64E237E09DBDF81A7F1793DBFFF357EF3929`)

Die Liste ist die verbindliche Auftragscheckliste; alle Punkte wurden abgearbeitet. Belege stehen
in `AGENT_STATUS.md` (Abschnitt v3.60), im Protokoll `log\mkv2mp4_2026-12-11_*.log` und in den
Screenshots `1Ausgabe\FEATURE-046-Spurdialog.png` sowie `1Ausgabe\FEATURE-046-Wiedergabe.png`.

## A01 — Erweiterung der Spurauswahl

- [x] Bestehender Dialog „Spuren auswählen“ erweitert (`SpurDialog`, `src/WpfMain.cs:5213`).
- [x] Schaltfläche „Audiodateien hinzufügen …“ im Dialog (`BtnHinzu`).
- [x] Nativer Windows-Dateiauswahldialog mit Mehrfachauswahl (`OpenFileDialog`, `Multiselect`).
- [x] Einzelne oder mehrere Audiodateien aus beliebigen zugänglichen Ordnern.
- [x] Ausgewählte Dateien werden per ffprobe analysiert, Audiospuren in die Liste aufgenommen
  (`AnalysiereAudioDatei`, `src/WpfMain.cs:3994`).
- [x] Ursprüngliche und hinzugefügte Spuren getrennt: Spalte „Herkunft“ (Hauptdatei bzw.
  Dateiname), Bezeichnung `Audio N [extern: Datei]`.
- [x] Hinzugefügte Spuren einzeln aktivieren/deaktivieren (Auswahl-Checkbox) und entfernen
  (`SpurenEntfernen`).
- [x] Mehrfaches Hinzufügen derselben Spur verhindert (Prüfung auf Datei + Streamindex).
- [x] Vorhandene Gestaltung und Bedienlogik beibehalten; keine neuen Knöpfe in der Hauptansicht.

## A02 — Unterstützte Eingabeformate

- [x] Containerformat und Audiocodecs per ffprobe bestimmt (nicht die Dateiendung; die realen
  Nutzerdateien sind MP4-Inhalte mit `.mkv`-Endung und wurden korrekt erkannt).
- [x] Dateikompatibilität nicht anhand der Endung; Filter bietet zusätzlich „Alle Dateien“.
- [x] MKV/MKA mit ausschließlich Audiospuren (getestet: MKA, audio-only MKV, audio-only Matroska).
- [x] Dateien mit Video und Audio: nur die Tonspuren werden angeboten (getestet mit `multi.mkv`
  mit Video + zwei Tonspuren).
- [x] Mehrere Audiospuren je Datei einzeln auswählbar.
- [x] Ausschließlich ausgewählte Audiospuren werden übernommen.
- [x] Inkompatible Codecs rot markiert und nicht wählbar (WAV/PCM-Test).
- [x] Dateien ohne Audiospur mit verständlicher Meldung zurückgewiesen
  („Keine Audiospur gefunden: …“).

## A03 — Eigenschaften der Audiospuren

- [x] Dateiname und Herkunft (Spalte „Herkunft“).
- [x] Audiocodec (Spalte „Codec“).
- [x] Sprache (editierbar als ISO-Code, Anzeigename bei Hauptspuren).
- [x] Titel der Audiospur (editierbar).
- [x] Kanalanzahl/-layout und Bitrate (Spalte „Details“).
- [x] Standardtonspur (editierbare Checkbox).
- [x] Laufzeit (Spalte „Laufzeit“).
- [x] Optionaler positiver/negativer Zeitversatz in Millisekunden (Spalte „Versatz (ms)“).
- [x] Vorhandene Sprach-/Titelinformationen automatisch übernommen (S6: ger/eng;
  `audio_title.mka` → Bezeichnung „Audio 1 (Kommentar)“, Sprache fra).
- [x] Abweichende Laufzeiten sichtbar; keine Kürzung/Streckung/Geschwindigkeitsänderung
  (ohne `-shortest`; Ergebnis so lang wie der längste Strom).

## A04 — Verbindlicher Bedienablauf

- [x] Ablauf Datei markieren → „Spuren auswählen“ → „Audiodateien hinzufügen …“ → Datei(en)
  wählen → Analyse/Ergänzung → Spuren festlegen → OK → Hauptansicht → Start.
- [x] „OK“ löst keinen Konvertierungsstart aus (Direktstart entfernt; Beleg: nach OK keine MP4,
  0 ffmpeg-Prozesse).
- [x] Bestätigte Spurauswahl dem Job zugeordnet (`Job.Spuren`).
- [x] Beim erneuten Öffnen wird die bestätigte Auswahl angezeigt (realer Test und S17).
- [x] „Abbrechen“ verwirft nur unbestätigte Änderungen (Arbeitskopie im Dialog; S15/S17).
- [x] Einstellungen verschiedener Jobs strikt getrennt (S22).
- [x] Aktive Verarbeitungsvorgänge nicht nachträglich veränderbar (S23: kein Dialog, Statusmeldung).

## A05 — FFmpeg-Integration

- [x] Mehrere Eingabedateien (`ExterneEingaben`, `src/WpfMain.cs:4155`).
- [x] Spuren über Eingabedatei + absoluten Streamindex eindeutig zugeordnet (`Spur.Datei`,
  `Spur.DateiIndex`).
- [x] Mapping erweitert (`Mapping`, `src/WpfMain.cs:4136`).
- [x] Vorhandene Tonspuren behalten oder ersetzen (S3/S4).
- [x] Mehrere zusätzliche Audiospuren gemeinsam (S2/S6/S21).
- [x] Sprache, Titel und Standardkennzeichnung gesetzt (`Metadaten`, `Dispositionen`).
- [x] Kapitel, Metadaten und ausgewählte Untertitel erhalten (S5: 2 Kapitel, mov_text).
- [x] Forced-Subtitle-Schutz unverändert.
- [x] Keine separate Vorab-Extraktion der externen Spuren.
- [x] Keine Neukodierung (MD5 von Video und Audio Quelle = Ziel).
- [x] Kein `-shortest`.

## A06 — Integritätsprüfung und Datensicherheit

- [x] Prüfung auf mehrere Eingabedateien erweitert (`PruefePakete`, `src/WpfMain.cs:4334`).
- [x] Jede ausgewählte Spur ihrer tatsächlichen Quelldatei zugeordnet (Datei + Streamindex).
- [x] Spuranzahl, Codecs, Paketanzahlen und Laufzeiten unter Berücksichtigung der Zusatzquellen.
- [x] Abweichende Laufzeiten und Zeitversatz berücksichtigt (positiv: erwartete Dauer verlängert;
  negativ: längere Zieldauer kein Verlust).
- [x] Entfernte/geänderte/nicht zugängliche Audiodateien vor Verarbeitung erkannt
  (`ExternePruefen`, `src/WpfMain.cs:4312`; Log: „nicht gefunden“ / „seit der Auswahl geändert“).
- [x] Keine stillschweigende Auslassung ausgewählter Audiospuren (Mapping + Prüfung je Spur).
- [x] Nicht blockierende Prüfung und Überschreibschutz unverändert (S12).
- [x] LaufKontext, Prozessüberwachung, Abbruchsteuerung und Temp-Bereinigung weiterverwendet
  (S18: Abbruch ohne MP4-/Temp-Rest).
- [x] Sämtliche Originaldateien unverändert (SHA-256 vor/nach identisch).

## A07 — Praxisprüfung mit den Nutzerdateien

- [x] `Affection.mkv` (unveränderte Testkopie) in das Programm geladen.
- [x] In der Hauptansicht markiert.
- [x] „Spuren auswählen“ angeklickt.
- [x] „Audiodateien hinzufügen …“ angeklickt.
- [x] `Affection_A.mkv` im Windows-Dateidialog ausgewählt.
- [x] Enthaltene Audiospur erkannt und angezeigt (AAC, stereo, 44,1 kHz, deu, 1:29:20).
- [x] Video- und externe Audiospur ausgewählt.
- [x] Mit „OK“ bestätigt.
- [x] Rückkehr zur Hauptansicht ohne automatischen Start nachgewiesen.
- [x] Spurauswahl erneut geöffnet und gespeicherte Zuordnung kontrolliert.
- [x] Konvertierung regulär gestartet.
- [x] MP4 erfolgreich erzeugt (1.694.346.068 B).
- [x] MP4 mit ffprobe untersucht (h264 + AAC, 5360,023 s, Sprache deu, beide default).
- [x] Übernahme beider Spuren nachgewiesen (MD5 identisch).
- [x] Wiedergabe: 60-s-Dekodierlauf fehlerfrei, ffplay 6 s ab 120 s ohne Fehler; Startzeiten
  beider Spuren 0,000 s. Eine visuelle Synchronitätsbeurteilung durch den Agenten ist nicht
  möglich; die Messwerte und die bitidentische Tonspur sprechen für Synchronität.
- [x] Originaldateien unverändert (SHA-256 identisch).
- [x] Screenshot des erweiterten Dialogs mit den realen Dateien
  (`1Ausgabe\FEATURE-046-Spurdialog.png`).

## A08 — Ergänzende Funktions- und Regressionstests

| Videodatei | Zusätzliche Audiodatei | Ergebnis |
|---|---|---|
| MKV ohne Audio | MP3 | MP4 mit h264 + mp3, 5 s |
| MKV ohne Audio | MKV ausschließlich mit Audio | MP4 mit h264 + aac |
| MKV ohne Audio | MKA | MP4 mit h264 + aac (S2) |
| MKV mit vorhandener Tonspur | AC3 | 3 Spuren, intern behalten (S3) |
| MKV mit vorhandener Tonspur | Zwei zusätzliche Audiodateien | 4 Spuren (S21) |
| MKV mit Untertiteln und Kapiteln | Zusätzliche AAC-Tonspur | mov_text + 2 Kapitel + 8-s-Audio (S5) |
| MKV | MKV mit mehreren Audio- und Videospuren | nur 2 Audiospuren angeboten und übernommen (S6) |

Zusätzlich:

- [x] Vorhandene Tonspur behalten (S3).
- [x] Vorhandene Tonspur ersetzen (S4).
- [x] Mehrfachauswahl im Windows-Dateidialog (S2).
- [x] Entfernen hinzugefügter Spuren (S17).
- [x] Abbrechen und erneutes Öffnen (S15/S17).
- [x] Kein automatischer Start durch „OK“ (realer Test, S1).
- [x] Sprachinformationen und Standardtonspur (S6, S16b).
- [x] Positiver und negativer Audio-Zeitversatz (+500 ms: Audio-PTS 0,479 s; −500 ms:
  Audio-PTS −0,521 s).
- [x] Abweichende Laufzeiten (S9: 5-s-Bild + 8-s-Ton → 8,021 s).
- [x] Inkompatibler Audiocodec (S10: WAV/PCM rot, nicht wählbar).
- [x] Fehlende externe Audiodatei (S11: Fehler mit Grund, keine MP4).
- [x] Abbruch während der Konvertierung (S18: keine MP4, kein Temp-Rest).
- [x] Schutz bereits vorhandener MP4-Dateien (S12: Überschreibdialog, „Nein“ → Datei
  SHA-256-unverändert).
- [x] Reguläre Konvertierung ohne zusätzliche Audiodateien (S13).
- [x] Datei ohne Audiospur zurückgewiesen (S20c).
- [x] Geänderte externe Datei erkannt (S19).
- [x] Zwei Jobs getrennt konfiguriert (S22).
- [x] Aktive Datei nicht nachträglich änderbar (S23).

## A09 — Abschlusscheckliste

- [x] Sämtliche Anforderungen umgesetzt.
- [x] Endgültigen Quellcode kontrolliert.
- [x] Beide realen Nutzerdateien praktisch getestet.
- [x] Gezielte Funktions- und Regressionstests abgeschlossen.
- [x] Duplikations-Audit: Produktivcode 0 Klone; Gesamt 5 Klone ausschließlich zwischen
  `legacy/` und `src/` (41 Zeilen, 0,58 %), keine neuen Duplikate im Produktivcode.
- [x] README DE/EN/RU aktualisiert.
- [x] AGENT_STATUS.md und Projektdokumentation aktualisiert.
- [x] Version 3.60 lokal gebaut.
- [x] `1Ausgabe\mkv2mp4_v3.60.exe` erstellt.
- [x] Ältere EXEs erhalten (3.54–3.58 unverändert; 3.59 nach versehentlichem Überschreiben
  aus demselben Commit `24e2ec8` neu gebaut, gleiche Größe 739.328 B).
- [x] Änderungen lokal committet.
- [x] Änderungen auf `main` gepusht (keine CI/keine kostenpflichtigen Dienste).
- [x] HEAD und origin/main abgeglichen.

## Verbleibende Einschränkungen

- MP4 speichert keine Spurtitel; ein bearbeiteter Titel bleibt in der Oberfläche, wird vom
  MP4-Muxer aber nicht geschrieben.
- Eine einzelne Tonspur ist in MP4 technisch immer Default; die Standard-Auswahl wirkt bei
  mehreren Tonspuren.
- Die visuelle Bild-Ton-Synchronität wurde nicht durch den Agenten beurteilt; gemessen wurden
  Startzeitpunkte, Dauer, Paketanzahlen und bitidentische Streams.
- Externe Dateien werden für die Paketprüfung einmal vollständig gelesen (eine Quellprüfung je
  Datei, wie bei der Hauptdatei); zusätzliche Durchläufe entstehen nicht.
