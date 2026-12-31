# AGENT_STATUS — mkv2mp4

## Deutsch

**Stand:** 2026-12-31, v3.95.0.0 (Härtung, Speicherbegrenzung Protokollpuffer, nicht veröffentlicht). **Harness:** DSH (seit 29.12.2026).

### Ziel

MKV-Dateien verlustfrei in MP4 umpacken (Remux, `-c copy`), damit Kodi beim Spulen nicht ruckelt.
Kein Neukodieren: Bitrate, Auflösung und Bildrate bleiben unverändert.

### Stand

- WPF-Oberfläche (`src/WpfMain.cs`), DPI-unabhängig (`PerMonitorV2`), Fenster 820×416 logisch.
- Zweisprachig: Deutsch bei deutscher Windows-Anzeigesprache, sonst Englisch; `-sprache de|en`.
- Quelle/Ziel getrennt, Unterordner, 1–3 parallele Prozesse, Pause, Abbruch.
- Fortschritt je Datei aus `ffmpeg -progress`; Gesamtbalken und Zähler laufen mit.
- Prüfung je Datei blockiert nicht: Paket-/Dauerabweichungen werden als Warnung protokolliert.
- Untertitel: nicht MP4-fähige Spuren werden gemeldet („Fertig (ohne UT)"); Text-Forced wird
  seit v3.47 nach mov_text konvertiert und mit `forced`-Flag übernommen.
- „Start" setzt nach Abbruch oder Fehler alle offenen Dateien fort (kein Neu-Einlesen).
- Build: `build.ps1` → `dist\mkv2mp4_v<version>.exe`; `dist/` ist nicht versioniert
  (Release-Asset).

### Bereinigung 2026-12-27 (Stand v3.89; kein Release durch die Bereinigung)

- **Entfernt (Arbeitsreste, nicht versioniert):** `%TEMP%\opencode\mkv2mp4_fix` (40 Dateien,
  1051,5 MB Testdaten), `dist\test\` (40 Dateien: Testbuilds v3.62-v3.88 samt mp4fpsmod-Kopie und
  Log), `dist\log\` (21 Protokolle), `1Ausgabe\log\` (3 Protokolle), alte Builds in `dist\`
  (28 EXEs v3.59-v3.88, darunter der abgeschnittene v3.88-Zwischenbuild), `1Ausgabe\mkv2mp4_v3.87.exe`
  und `1Ausgabe\mkv2mp4_v3.88.exe`, sechs ältere Screenshots in `1Ausgabe\`
  (`MKV-IMPORT-FIX-002-v3.88.png`, `FEATURE-046-Spurdialog.png`, `FEATURE-046-Wiedergabe.png`,
  `FIX-050-Button-760.png`, `FIX-050-Button.png`, `FIX-050-Overlay.png`) sowie der leere Ordner
  `1Ausgabe\!old`. Keine laufenden mkv2mp4-Prozesse; Testskripte hatten ihre `%TEMP%`-Ordner selbst
  aufgeräumt.
- **Bewusst bewahrt:** aktuelle EXEs `dist\mkv2mp4_v3.89.exe` und `1Ausgabe\mkv2mp4_v3.89.exe`
  (identisch, SHA-256 `99BF3C7ED370ED8C5E1200C955A291EE957FB4CFCB7D65E439E5A0139DBCD028`),
  `mp4fpsmod.exe` in `dist\` und `1Ausgabe\`, `1Ausgabe\lastdir.txt`, Beleg-Screenshots
  `1Ausgabe\MKV-IMPORT-FIX-001-v3.82.png` und `1Ausgabe\MKV-IMPORT-FIX-002-v3.89.png`, `legacy/`,
  Audit-/Fix-Dokumente (Historie).
- **Doku auf v3.89 gebracht:** `HANDOVER.md`-Kopf (war v3.74; Nachträge v3.81-v3.89 waren
  vorhanden); `AGENTS.md`: ohne-Tonspur-Regel (Was das Programm tut + Harte Regeln), `tests/`,
  `RELEASE_NOTES.md`, `tools/mp4fpsmod.exe` in der Aufbau-Tabelle, Regressionstest-Aufrufe unter
  Testläufe, mp4fpsmod in der Umgebung, Klarstellung zu Release-Bodies (nur Angaben, die für die
  veröffentlichte EXE zutreffen); `RELEASE_NOTES.md`: 23,9-Hz-Bug, MP4-Quelle, Dateien ohne Tonspur,
  mp4fpsmod (EN/DE/RU); `README.md`: ohne-Tonspur-Bullet (EN/DE/RU), doppelte Post-check-Zeile
  entfernt, Status-Zeile (seinerzeit letztes Release v3.43 vom 2026-12-02, Entwicklung v3.89
  nicht veröffentlicht; inzwischen v3.89 veröffentlicht), mp4fpsmod in den RU-Voraussetzungen.
  Zusätzlich beim Abschluss: `README.md`
  Titelbeispiele v3.89, Quellen MKV/MP4, „nicht still überschrieben“ (EN/DE), Aufbau-Tabelle um
  `tests/` und `RELEASE_NOTES.md` ergänzt; `HANDOVER.md` Stand-Überschriften als Basis v3.74 mit
  Nachträgen; `RELEASE_NOTES.md` Statuswerte „OK (nur nach Prüfung)/ungeprüft/Bug“ und
  Überschreiben-Rückfrage (EN/DE/RU).
- **Veröffentlichungsstand:** Auf Freigabe des Nutzers GitHub-Release **v3.89** angelegt
  (2026-12-27): Titel `v3.89`, Body `RELEASE_NOTES.md`, Asset `mkv2mp4_v3.89.exe` (848896 Bytes,
  SHA-256 `99BF3C7ED370ED8C5E1200C955A291EE957FB4CFCB7D65E439E5A0139DBCD028`), Tag `v3.89` zeigt
  auf `608001e` (`main`). Vorheriges Release war v3.43 (unverändert). Keine Wiki, keine offenen
  Issues, 0 Actions-Workflows; GitHub-Repo-Beschreibung auf den aktuellen Funktionsumfang
  korrigiert (vorher nur „mkv2mp4“). `origin/main` = `HEAD` (nach Push geprüft).
- **Prüfungen:** Die v3.89-Regressionstests (`ImportRegression.ps1` 20/20,
  `SameInstanceRegression.ps1` 9/9) liefen laut v3.89-Abschnitt erfolgreich. Keine Codeänderung
  durch die Bereinigung; Doku-Diff, Pfadreferenzen und EXE-Hashes geprüft.

### v3.95 - HARDENING-001A: Speicherbegrenzung des Protokollpuffers (2026-12-31, nicht veröffentlicht)

- **Ausgang verifiziert:** HEAD `ae3ee20e4f1fe8ab311b2f9ce98a15cf4939b70c` (`main` = `origin/main`,
  v3.94); 0 Actions-Workflows. Auftrag: das mit v3.94 eingefuehrte unbegrenzte Wachstum von
  `DateiPuffer` (Klasse `Protokoll`) begrenzen, Verluste ausdruecklich kennzeichnen, Fensterpuffer
  (2000 Zeilen) und Dateirotation erhalten. Keine weiteren Audits oder Erweiterungen.
- **Befund [M] (rot gegen v3.94):** `DateiPuffer` wuchs mit jeder Zeile und wurde nur bei
  erfolgreichem Speichern geleert; bei Schreibfehlern blieben alle Zeilen und die Warnungen
  wuchsen weiter. Messung im neuen Harness: 60.000 Zeilen -> `DateiPuffer.Count` = 60.000;
  20 Zeilen a 900.000 Zeichen -> 20 Zeilen; nach 12.000 Zeilen + fehlgeschlagenem Speichern
  12.001 Zeilen, nach weiteren 3.000 + fehlgeschlagenem Speichern 15.002 Zeilen; die Logdatei
  enthielt keinen Verlusthinweis.
- **Fix (`src/WpfMain.cs`, Klasse `Protokoll`):**
  - `DateiPufferGroesse = 5000` Zeilen und `DateiPufferMaxZeichen = 4 MiB` (gezaehlter Text +
    40 Zeichen Overhead je Zeile). Bei Ueberschreitung werden die aeltesten Zeilen verworfen und
    in `DateiVerworfen` gezaehlt (`DateiPufferKuerzen`).
  - `Speichern` friert den Puffer ein (Swap auf eine neue Liste). Nach Erfolg ist er geschrieben;
    bei einem Fehler werden die eingefrorenen Zeilen ueber `DateiPufferZurueckfuehren` wieder vor
    die inzwischen angekommenen gesetzt und erneut begrenzt -> auch wiederholte Schreibfehler
    lassen den Speicher nicht ueber die Grenze wachsen.
  - Verworfene Zeilen werden beim naechsten erfolgreichen Speichern als erste Logzeile
    ausdruecklich gekennzeichnet: `WARN  Protokoll gekuerzt: <N> aeltere Zeile(n) nicht gespeichert
    (Puffergrenze 5000 Zeilen / 4 MB).` Der Fensterpuffer bleibt bei 2000 Zeilen; die
    vollstaendige Speicherung bis zur Grenze (z.B. 2500 Zeilen) und die Dateirotation (max. 20
    Dateien, 5 MB je Datei) bleiben erhalten.
- **Tests (ergaenzt in `tests\HardeningHarness.cs`/`tests\HardeningRegression.ps1`; bestehende
  Tests unveraendert):**
  - `puffer_grenze`: 60.000 Zeilen -> Puffer <= 5000; Datei enthaelt die letzten 5000 echten
    Zeilen, neueste Zeile vorhanden, Kennzeichnung nennt 55.000 verworfene; danach Puffer leer.
  - `puffer_zeichen`: 20 Zeilen a 900.000 Zeichen -> Puffer <= 6 Zeilen (Zeichengrenze greift).
  - `schreibfehler_puffer`: `log` als Datei blockiert den Logordner; 12.000 + 3.000 Zeilen und
    zwei fehlgeschlagene Speichervorgaenge -> Puffer bleibt <= 5000; nach Behebung schreibt
    `Speichern` die Kennzeichnung und die letzte Zeile.
  - Rot v3.94: 3 Szenarien FAIL (Exit 1), die bisherigen Tests gruen. Gruen Testbuild v3.95:
    15/15 (12 Szenarien + 3 End-to-End), Exit 0.
- **Build/Version:** version.txt 3.95; Testbuild `dist\test\mkv2mp4_v3.95_test.exe` (847360 Bytes,
  3.95.0.0, SHA-256 `620B15178341654DC158AB555BF4439102B3C2023FFA868368FE0239D4518188`).
  Release-Build: `dist\mkv2mp4_v3.95.exe` = `1Ausgabe\mkv2mp4_v3.95.exe`, 847360 Bytes, Dateiversion
  3.95.0.0, SHA-256 `6C93EC837C36B8BC43D3E16772CAB759CF8BCCAD0DC2F76CF07F2D68B7A494DF`.
  `1Ausgabe\mkv2mp4_v3.95_portable.zip`: 186767486 Bytes, SHA-256
  `10999D90DA1111218432EE518DF5CFB24DCF50CF401849EAEAA75BF8CC988B28`.
- **Tests Release v3.95 (ExitCodes jeweils 0):** `HardeningRegression.ps1 -Exe dist\mkv2mp4_v3.95.exe`:
  **15/15** (12 Szenarien + 3 End-to-End); `ImportRegression.ps1 -Exe …`: **30/30**;
  `SameInstanceRegression.ps1 -Exe …`: **9/9**; `PortableRegression.ps1 -Zip 1Ausgabe\mkv2mp4_v3.95_portable.zip`:
  **22/22**.
- **Commit/Push:** Code-/Fix-Commit `79205f0` (`79205f05e1e75b0b5126c9bace8faa9411731220`) auf
  `main` → `origin/main` (2026-12-31); GitHub-Vergleich
  https://github.com/immerzu/mkv2mp4/compare/ae3ee20e4f1fe8ab311b2f9ce98a15cf4939b70c...79205f05e1e75b0b5126c9bace8faa9411731220 .
  Dieser Doku-Nachtrag folgt als eigener Commit. Keine CI ausgeloest (0 Actions-Workflows),
  kein Tag, kein Release; die Haertungsserie HARDENING-001/001A ist abgeschlossen.
- **Offen:** Tag/Release/Upload nur auf ausdrueckliche Freigabe. Mit v3.95 ist die
  Haertungsserie HARDENING-001/001A abgeschlossen.

### v3.94 - HARDENING-001: Haertung gegen Fehlbedienung und Ressourcenprobleme (2026-12-31, nicht veröffentlicht)

- **Ausgang verifiziert:** HEAD `58d22c4a79e50ad4f836427b7a7b6135c7cb3789` (`main` = `origin/main`,
  v3.93); Arbeitsbaum sauber bis auf die vorbestehende unversionierte
  `AGENTS.md.bak-vor-antwortregel-20261230`. 0 Actions-Workflows.
- **Auftrag:** Haertung ohne Aenderung von Normverhalten, UI, CLI-Schnittstelle, Dateinamen oder
  Statuslogik; ffmpeg/ffprobe/mp4fpsmod inhaltlich gleich; bestehende Tests unveraendert
  (Defaults bleiben v3.93; Aufruf mit `-Exe`/`-Zip`). Keine neuen Abhaengigkeiten, kein Release.
- **Befunde und Fixes (jeweils Rot gegen v3.93, Gruen gegen v3.94 belegt):**
  1. **`Helfer.FindTool` (alt Z. 1561-1569)** – ein PATH-Eintrag in Anfuehrungszeichen oder mit
     ungueltigen Zeichen warf in `Path.Combine`; der aeussere `catch` brach die ganze Suche ab
     -> Werkzeug `null` trotz gueltigem spaeteren PATH-Eintrag. Fix: lokaler EXE-Ordner separat;
     jeder PATH-Eintrag einzeln in `try/catch`, Anfuehrungszeichen am Rand entfernt.
     Repro/Test: `findtool_path` – PATH `"C:\nicht\vorhanden";C:\kaputt<zeichen>;<toolDir>`:
     vorher `null`, jetzt `<toolDir>\ffprobe.exe`.
  2. **`Helfer.LetzterOrdner` (alt Z. 1291)** – las `lastdir.txt` ohne Groessenbegrenzung; eine
     1-MB-Datei wurde als 1-MB-Zeichenkette geliefert (Speicher-Risiko bei beschaedigter/
     aufgeblaehter Datei). Fix: `LetzterOrdnerMaxBytes = 64 KiB`; groessere/fehlende Datei -> `null`.
     Test: `lastdir_gross` (vorher 1048576 Zeichen, jetzt `null`), `lastdir_normal` gruen.
  3. **`Program.Main`, `-dateien` (alt Z. 9562)** – `Split(';')` zerlegte auch Dateinamen mit
     Semikolon; gueltige Datei wurde als zwei nicht existierende Pfade abgewiesen. Fix: neue
     `Program.ZerlegeDateien(arg)`: existiert das ganze Argument als Datei/Ordner, bleibt es ein
     Pfad; sonst Trennung an `;` wie bisher. Test: `dateien_semikolon` (echte MKV `Film;Teil.mkv`,
     UIA `Gesamt: 1 Datei`; vorher 0).
  4. **`Protokoll` (alt Z. 9143-9149/9164-9166, `GespeichertBis`)** – der auf 2000 Zeilen begrenzte
     Fensterpuffer war zugleich Quelle der Logdatei; bei 2500 Zeilen fehlten die ersten 500 in der
     Datei. Fix: getrennter `DateiPuffer` fuer noch nicht geschriebene Zeilen; Fensterpuffer bleibt
     auf 2000 begrenzt; nach erfolgreichem Schreiben werden nur die geschriebenen Zeilen entfernt.
     Test: `protokoll_viele_zeilen` (vorher 2000 Zeilen/`ZEILE 1` fehlte; jetzt 2500, erste und
     letzte vorhanden, Folgedatei enthaelt nur die neue Zeile).
  5. **`Protokoll.SpeichereFfmpegAusgabe` (alt Z. 9263)** – unbegrenzter Namensanteil; bei sehr
     langen Videodateinamen ueberschritt der Pfad die Pfadlaenge -> Diagnosedatei nicht schreibbar
     (`null` + Warnung). Fix: Namensanteil auf 48 Zeichen gekuerzt. Test: `diagnose_lang`
     (300-Zeichen-Name; vorher `null`, jetzt Datei vorhanden).
  6. **`Helfer.ProgrammOrdner` (alt Z. 1274)** – `TrimEnd('\\')` machte aus der Laufwerkswurzel
     `C:\` das laufwerksrelative `C:`; `Path.Combine("C:","log")` = `C:log` -> `lastdir.txt`/`log`
     waeren nicht im EXE-Verzeichnis gelandet. Fix: neue `Helfer.ProgrammOrdnerAus(basis)` erhaelt
     die Wurzel (`C:\`), entfernt nur ueberzaehlige Backslashes. Test: `programmordner_wurzel`
     (`C:\`, `C:\ordner`, UNC).
- **Geprueft, kein belegter Befund / bewusst keine Aenderung:**
  - Prozessaufrufe: `UseShellExecute=false`, `CreateNoWindow=true`, kein `cmd.exe`; alle
    Nutzervariablen in ffmpeg/ffprobe/mp4fpsmod-Argumenten laufen durch `Helfer.Q` (Windows-Quoting
    inkl. Backslash-Regel); `taskkill` erhaelt nur eine PID, `explorer` nur den Pfad. Roundtrip-Test
    `argumente_roundtrip` gruen (10 Zeichenketten inkl. `"`, Backslash am Ende, `& ^ % ! ( ) ; ,`,
    Unicode, leer – alle kommen unveraendert an).
  - Timeout/Abbruch `Helfer.Run`: Test `run_timeout` (endlos schreibender Prozess, 300-ms-Limit)
    gruen: Exitcode -1, Zeitlichtmeldung, Dauer begrenzt, keine unbeobachtete Task-Ausnahme. Die
    Lesetasks werden nicht explizit beobachtet; keine Repro einer Auswirkung -> nicht geaendert,
    offener Punkt (unbelegt).
  - CLI: `-ueberschreiben`/`-behalten` – letzter gewinnt (bestehende Tests decken beide
    Reihenfolgen); unbekannte Parameter, ungueltige `-sprache`, fehlender Wert nach `-quelle`
    werden still ignoriert, kein Absturz (E2E `fehlbedienung_kein_absturz` gruen). Eine Meldung
    waere eine CLI-/UI-Aenderung -> offen.
  - Log-Rotation: `protokoll_rotation` gruen (25 alte + fremde Datei -> max. 20 eigene, neueste
    bleibt, fremde bleibt). `dnd_diagnose.log` (nur mit `-dndlog`) wird angehaengt und nicht
    rotiert – Testdiagnose, unveraendert (offen).
  - Zielintegritaet/Temp-Dateien/Quellenschutz/Reservierungen: Code-Review ohne neuen belegten
    Befund; bestehende Tests 9/9. Spurdialog nicht praktisch per GUI getestet (keine
    Desktop-Automation), nur Code-Review.
- **Build/Version:** version.txt 3.94; Testbuild `dist\test\mkv2mp4_v3.94_test.exe` (846336 Bytes,
  3.94.0.0, SHA-256 `06ABD0A222C3DFDA348F9C64F7F52FA03B7920F51E7ECF624F1AB6D3A2757A2D`).
  Release-Build: `dist\mkv2mp4_v3.94.exe` = `1Ausgabe\mkv2mp4_v3.94.exe`, 846336 Bytes, Dateiversion
  3.94.0.0, SHA-256 `04E6210BE76C4022DDB15AF8B33553583764E02E04FE5A136C49A7FA8D9139CA`.
  `1Ausgabe\mkv2mp4_v3.94_portable.zip`: 186766944 Bytes, SHA-256
  `5263041A0ABAC4F451886DE3E1F8B906806CD6FC28252EF62956A40423CD9040`. Build-Ausgabe ohne
  Compilerwarnungen (ExitCode 0).
- **Tests v3.94 (Release-EXE, ExitCode jeweils 0):** `HardeningRegression.ps1`: **12/12** (9
  In-Prozess-Szenarien + 3 End-to-End); `ImportRegression.ps1`: **30/30**; `SameInstanceRegression.ps1`:
  **9/9**; `PortableRegression.ps1 -Zip 1Ausgabe\mkv2mp4_v3.94_portable.zip`: **22/22**.
  Neue Dateien: `tests\HardeningRegression.ps1`, `tests\HardeningHarness.cs`; bestehende Tests
  unveraendert.
- **Commit/Push:** Code-/Fix-Commit `334c241` (`334c241c6c6e053ed0385b4372f4fbd3c664fb08`) auf
  `main` → `origin/main` (2026-12-31); GitHub-Vergleich
  https://github.com/immerzu/mkv2mp4/compare/58d22c4a79e50ad4f836427b7a7b6135c7cb3789...334c241c6c6e053ed0385b4372f4fbd3c664fb08 .
  Dieser Doku-Nachtrag folgt als eigener Commit. Keine CI ausgeloest (0 Actions-Workflows),
  kein Tag, kein Release.
- **Offen:** Tag/Release/Upload nur auf ausdrueckliche Freigabe; offene, nicht belegte Punkte s.o.

### v3.93 - UI-SYMMETRIE-001: Logo aus der Kopfzeile entfernt (2026-12-30, nicht veröffentlicht)

- **Auftrag:** Das Logo im Fensterinhalt entfernen; das App-Icon oben links in der Titelleiste genügt.
- **Änderung (`src/WpfMain.cs`):** Kopfzeile: `BtnLogo`/`LogoBild` (36×36) und das StackPanel entfernt;
  `BtnProtokoll` steht direkt in Spalte 2 (rechtsbündig, 120×28, zentriert). Durch die entfernte
  Logo-Funktion ungenutzt und mit entfernt: Felder `_btnLogo`, `_toast`, `_toastText`, `_toastTimer`,
  `ZeigeVersion()`, `Texte.VersionAnzeige`, `_toast`-Schließen in `OnClosing`; `ZeigeOverlay` ohne
  `rechtsbuendig`-Parameter (nur noch mittiger Hinweis in `ZeigeHinweis`). `Helfer.Logo()` bleibt für
  `Window.Icon` (Haupt-, Protokoll-, Spurfester) und die EXE-Icon-Ressource. Die Version steht weiter
  im Fenstertitel. Keine Änderung an Arbeitsabläufen oder anderen Fenstern.
- **Messung [M] (UIA, Testbuild v3.93, 175 %):** BtnProtokoll [1762,368,210,49], BtnQuelle
  [1762,431,210,49], BtnZiel [1762,494,210,49], BtnNeu [1762,557,210,49]; alle 210×49 px
  (= 120×28 DIP), rechte Kante 1972, Abstand je 14 px (= 8 DIP). Kein Logo-Button/LogoBild mehr im
  Baum; die Titelleiste zeigt weiter das App-Icon (Screenshot). Version im Titel: v3.93.
- **Beleg:** `1Ausgabe\UI-SYMMETRIE-001-v3.93.png` (frühere Stände: `…-v3.92.png`,
  `…-vorher-v3.91.png`).
- **Build/Version:** version.txt 3.93; Testbuild `dist\test\mkv2mp4_v3.93_test.exe` (845824 Bytes,
  3.93.0.0, SHA-256 `778C8049CAF8C032313467FFD9DA99B51910B6F91006D6B4BD5857882B2B688D`).
  Release-Build: `dist\mkv2mp4_v3.93.exe` = `1Ausgabe\mkv2mp4_v3.93.exe`, 845824 Bytes, Dateiversion
  3.93.0.0, SHA-256 `DEE9C40858005857FAE3198149302B5D3A50305EAE40DFE4B09F9DABA1094395`.
  `1Ausgabe\mkv2mp4_v3.93_portable.zip`: 186766802 Bytes, SHA-256
  `4FA72D1FB7B6F31F912819C4E5B14D3F3C690B4A53F01B058BB8F457F8726B9B`.
  Testskript-Defaults (`ImportRegression.ps1`, `SameInstanceRegression.ps1`, `PortableRegression.ps1`)
  auf v3.93 gesetzt.
- **Tests:** `ImportRegression.ps1` gegen `dist\mkv2mp4_v3.93.exe`: **30/30 PASS**, ExitCode 0.
  `SameInstanceRegression.ps1`: **9/9 PASS**, ExitCode 0. `PortableRegression.ps1` gegen
  `1Ausgabe\mkv2mp4_v3.93_portable.zip`: **22/22 PASS**, ExitCode 0.
- **Commit/Push:** `e91b9b6` auf `main` → `origin/main` (2026-12-30); keine CI ausgelöst
  (0 Actions-Workflows).
- **Offen:** Tag/Release/Upload nur auf ausdrückliche Freigabe.

### v3.92 - UI-SYMMETRIE-001: Rechte Button-Spalte und Logo (2026-12-30, nicht veröffentlicht)

- **Auftrag:** Rechte obere Ansicht symmetrischer. Protokoll, Durchsuchen (2×) und Neu einlesen
  gleich breit/hoch und bündig untereinander; Logo vom rechten Rand weg links neben Protokoll.
- **Änderung (`src/WpfMain.cs`, nur XAML des Hauptfensters):** Kopf-StackPanel: `BtnLogo` (36×36,
  Klick auf Version unverändert) jetzt links neben `BtnProtokoll`, 8 DIP Abstand, beide unten bündig.
  `BtnProtokoll` ohne eigene Breite/Höhe → Stil `Btn` = 120×28. `BtnQuelle`/`BtnZiel` rechtsbündig
  (`HorizontalAlignment='Right'`, Margin links 8). Zeilen 2 und 3 oberer Abstand 6 → 8.
  `BtnNeu` unverändert 120×28. `BtnSpuren` („Tonspuren hinzufügen/auswählen“) bleibt 260×28.
  Keine Änderung an Logik, Texten, Abläufen oder anderen Fenstern.
- **Messung [M] (UIA, Testbuild v3.92, 175 %):** BtnProtokoll/BtnQuelle/BtnZiel/BtnNeu je
  210×49 px (= 120×28 DIP), linke Kante x=1762, rechte Kante 1972, y=382/445/508/571 →
  Abstand jeweils 14 px (= 8 DIP). BtnLogo 63×63 px (= 36×36), x=1685–1748 → 14 px (= 8 DIP)
  links neben Protokoll, Unterkante mit Protokoll bündig.
- **Belege (Screenshots):** `1Ausgabe\UI-SYMMETRIE-001-vorher-v3.91.png` und
  `1Ausgabe\UI-SYMMETRIE-001-v3.92.png`.
- **Build/Version:** version.txt 3.92; Testbuild `dist\test\mkv2mp4_v3.92_test.exe` (3.92.0.0).
  Release-Build: `dist\mkv2mp4_v3.92.exe` = `1Ausgabe\mkv2mp4_v3.92.exe`, 848896 Bytes, Dateiversion
  3.92.0.0, SHA-256 `E73508D10A18A98B75D0FCF85FE1B3A3E04E0C1AAB86FDC56B708D4DA23BFD49`.
  `1Ausgabe\mkv2mp4_v3.92_portable.zip`: 186767453 Bytes, SHA-256
  `35AE4BF56EEE94BC19287ECDAE88ED9218C8B04DEE2AED255F86D90EBCEA6885`.
  Testskript-Defaults (`ImportRegression.ps1`, `SameInstanceRegression.ps1`) auf v3.92 gesetzt.
- **Tests:** `ImportRegression.ps1` gegen `dist\mkv2mp4_v3.92.exe`: **30/30 PASS**, ExitCode 0.
  `SameInstanceRegression.ps1`: **9/9 PASS**, ExitCode 0. `PortableRegression.ps1` gegen
  `1Ausgabe\mkv2mp4_v3.92_portable.zip`: **22/22 PASS**, ExitCode 0.
- **Commit/Push:** `13a8681` auf `main` → `origin/main` (2026-12-30); keine CI ausgelöst
  (0 Actions-Workflows). In `AGENTS.md` ist die bereits vorher vorhandene Antwortregel-Änderung
  mit im Commit; `AGENTS.md.bak-vor-antwortregel-20261230` bleibt unversioniert.
- **Offen:** Tag/Release/Upload nur auf ausdrückliche Freigabe.

### v3.91 - MKV-PORTABLE-FIX-001: Vollstaendige portable Auslieferung (2026-12-28, nicht veröffentlicht)

- **Auftrag/Version:** 3.91 auf Ausgangscommit `8f023d14` (v3.90). Keine Aenderung an `src/WpfMain.cs`,
  Oberflaeche oder Konvertierungslogik; `Helfer.FindTool` bevorzugte bereits das EXE-Verzeichnis vor
  PATH. Hilfsprogramme sind nicht in die EXE eingebettet.
- **Build (`build.ps1`):** Release-Build erzeugt zusaetzlich `1Ausgabe\mkv2mp4_v3.91_portable.zip`.
  ZIP-Inhalt: `mkv2mp4_v3.91\` mit `mkv2mp4_v3.91.exe`, `ffmpeg.exe`, `ffprobe.exe`, `mp4fpsmod.exe`,
  `LIESMICH.txt`, `LIZENZEN\...` (16 Dateien). **Vor jeder Aenderung** prueft der Build die Ziele
  (dist-EXE, 1Ausgabe-EXE, ZIP) und die portablen Pflichtkomponenten: erwartete SHA-256 von
  ffmpeg/ffprobe/mp4fpsmod (in `build.ps1` festgeschrieben) und alle Lizenz-/Hinweisdateien.
  Danach Staging in `dist\.portable-*` und ZIP-Validierung (jede Staging-Datei vorhanden, gleiche
  Groesse, gleiche Anzahl); erst dann atomare Moves; bei Fehler werden neu angelegte Ziele entfernt.
  Fehlende/falsche Komponenten brechen vor dem Kompilieren ab. `-Test` baut weiter nur nach
  `dist\test\..._test.exe` und erzeugt kein ZIP.
- **Tools (Versionen/SHA-256):** `ffmpeg.exe` und `ffprobe.exe` = FFmpeg 9.1-full_build-www.gyan.dev
  (GPLv3, 64-Bit statisch, gcc 16.2.0; Build-Commit 74e4393595, Tag n9.1), SHA-256
  `3AB4A9C404504EBFF6662D6A48661DB952F88EE7FB7D5949A711CAD7A763B2CF` bzw.
  `FF181A5B52664AAE7A9F673C3A718440706B33511E8A3E38064FF4F21F1A7BED`; `mp4fpsmod.exe` 0.29 x64
  `1B7707FE196429D228A177B6EC2BB6385D6E36FF5D4896D7C696E50A53D02B53`. Die grossen Binaries liegen
  lokal in `tools\bin\` (`.gitignore`, nicht im Repo); Bezug: WinGet `Gyan.FFmpeg` 9.1 bzw.
  https://www.gyan.dev/ffmpeg/builds/.
- **Lizenzen/Hinweise:** `Lizenzen\` im Repo, als `LIZENZEN\` im ZIP: `FFmpeg\COPYING.GPLv3.txt`,
  `COPYING.LGPLv3.txt`, `COPYING.GPLv2.txt`, `COPYING.LGPLv2.1.txt`, `LICENSE.md`, `LICENSE-Gyan.txt`,
  `README-9.1-full_build-gyan.txt`, `FFmpeg\QUELLCODE.txt` (Commit-URL/Archiv, Build-Konfiguration,
  SHA-256), `mp4fpsmod\COPYING.txt` + `README.txt`, `QUELLCODE.txt` (Uebersicht inkl. mkv2mp4-Repo).
  GPLv3 verlangt Quellcode-/Angebots-Hinweise; bereitgestellt werden exakte Quell-URLs und
  Build-Konfiguration, der Quellcode selbst ist nicht im ZIP. (Keine Rechtsberatung.)
- **Build-Ergebnis:** `dist\mkv2mp4_v3.91.exe` = `1Ausgabe\mkv2mp4_v3.91.exe`, Dateiversion 3.91.0.0,
  848896 Bytes, SHA-256 `C748CCCD6F22D41CB845E9B8FBC7FA395CFBD1DBC814E02588ED877C198766B8`.
  `1Ausgabe\mkv2mp4_v3.91_portable.zip`: 186767424 Bytes (178,12 MB), SHA-256
  `0DEA0F601E7D230C9550C732C9B29794079ED55FD3508F058FF8636CCEFE3C51`.
- **Regressionstests (Release-EXE v3.91):** `ImportRegression.ps1` 30/30 bestanden,
  `SameInstanceRegression.ps1` 9/9 bestanden (Default-Exe in beiden auf v3.91 gesetzt).
- **Praktischer Test der portablen ZIP:** `tests\PortableRegression.ps1` gegen
  `1Ausgabe\mkv2mp4_v3.91_portable.zip`: **22/22 PASS**. Ablauf: Entpacken in `%TEMP%`, Dateiliste
  und SHA-256 von ffmpeg/ffprobe/mp4fpsmod, Dateiversion 3.91.0.0; MKV→MP4 und TS→MP4 mit minimalem
  PATH `%WINDIR%\System32;%WINDIR%` (kein FFmpeg in PATH), Paketzahlen Video/Audio gleich, bei TS
  zusaetzlich Datenstrom (timed_id3) nicht im Ziel; 23,9-Hz-Rasterkorrektur fuer MKV (ffmpeg-Remux +
  mp4fpsmod) und fuer MP4-Quelle (`_korrigiert.mp4` direkt via mp4fpsmod, Quelle bytegleich): Ziel
  24/1 (Fixture-avg 24,043 liegt naeher an 24 als an 24000/1001), PTS-Abstand 1000 in time_base
  1/24000, DTS monoton und <= PTS; unpassender PATH (`where.exe` als ffmpeg/ffprobe/mp4fpsmod) wird
  nicht benutzt; Ordner verschoben/umbenannt und danach erneut konvertiert; keine
  `.mkv2mp4-part`-Reste. Der Test bestaetigt zusaetzlich, dass der modale Hinweisdialog
  „23,9-Hz-Bug erkannt“ auch bei `-autostart` erscheint (per UIA OK gedrueckt).
  Ein physisch frisches Windows-Image/VM stand nicht zur Verfuegung (keine Adminrechte, Windows
  Sandbox nicht installiert); der Nachweis ist die isolierte Prozessumgebung ohne FFmpeg im PATH.
- **Negativtests des Build-Schutzes (temporaer Version 3.92, danach zurueckgesetzt):**
  (1) Pflichtdatei fehlt (`Lizenzen\FFmpeg\LICENSE.md` kurzzeitig entfernt) und
  (2) `ffmpeg.exe` fehlt in `tools\bin` und im PATH (PATH nur Windows-Systemordner): `build.ps1`
  bricht jeweils mit Exit 1 und klarer Meldung ab („Pflichtdatei fuer die portable Auslieferung
  fehlt“ bzw. „Portable Komponente 'ffmpeg.exe' fehlt oder hat eine unerwartete SHA-256“), bevor
  etwas geschrieben wird. Keine 3.92-EXE/ZIP entstanden, `src\VersionInfo.cs` und `version.txt`
  unveraendert; Dateien danach wiederhergestellt, Hashes geprueft.
- **Offen:** Kein Tag, kein Release, kein Upload (nur auf ausdrueckliche Freigabe). Beim spaeteren
  Release ist das Asset die portable ZIP.

### v3.90 - MKV-FORMAT-001: TS-Videodateien als Quelle (2026-12-27, nicht veröffentlicht)

- **Änderung (kleinster Eingriff):** `IstQuelldatei` akzeptiert neben `.mkv` und `.mp4` auch `.ts`
  (case-insensitiv); damit gilt das für Dateiauswahl, Drag & Drop, Ordnerimport, `-dateien`,
  `-quelle` und `-autostart`. Datei-Filter `MkvFilter`, Kopfzeile `MkvKopf` und `KeineMkv` nennen TS.
  Ziel für `.ts` ist `<Name>.mp4` neben der Quelle (`ZielPfad`, wie MKV). Analyse (ein ffprobe-Aufruf),
  Kompatibilitätsprüfung, 23,9-Hz-Prüfung, Fehlerbehandlung, Quellenschutz und Remux (`-analyzeduration
  30M -probesize 20M -fflags +discardcorrupt`, `-c copy`, `-map_metadata 0 -map_chapters 0`) waren
  bereits formatneutral und wurden nicht geändert. Keine Oberflächen-/Layoutänderung außer den Texten.
- **Was mit TS-Daten passiert:** `timed_id3` (data) ist `Ignorierbar` und wird nicht in die MP4
  gemappt (Hinweis „Datenspuren nicht übernommen“). Video H.264 und Audio AAC-LC werden kopiert.
  Nicht MP4-fähige Codecs (z. B. MPEG-2-Video) bleiben als `Auswahl` gesperrt, Dateien ohne eigene
  Tonspur rot „Fehlerhaft – ohne Tonspur“. `.m2ts`/`.mts` bleiben abgewiesen.
- **Tests:** `tests\ImportRegression.ps1` um 10 TS-Fälle erweitert (gültige TS klein/groß, Konvertierung
  per `-autostart`, Paketgleichheit ohne Datenspur, ohne Tonspur, inkompatibler Hauptcodec, beschädigt,
  `-behalten`, `.m2ts` abgewiesen, Ordnerimport mit TS+MKV). Stand v3.90: **30/30** Import- und **9/9**
  Same-Instance-Fälle bestanden (Release-EXE). Gegenprobe v3.89: 9 der neuen Fälle schlagen fehl.
- **Praktisch geprüft (nur die vom Nutzer freigegebenen Dateien):** `E:\Downloads\!rar\The Well (2024).ts`
  und `E:\Downloads\!rar\Malnazidos (2020).ts`; getestet mit bytegleichen Kopien (SHA-256) in `%TEMP%`,
  Originale unverändert. Beide: MPEG-TS, H.264 High 1280x720, 24/1 fps, AAC-LC stereo (The Well 44,1 kHz,
  Malnazidos 48 kHz), timed_id3. Konvertierung mit Release-EXE: „Fertig: 1, Fehler: 0“.
  - The Well: 132485 Videopakete -> 132485, 237741 Audio -> 237741, Dauer 5520,292 s -> 5520,335 s,
    A/V-Startversatz -83,3 ms -> -83,3 ms (Δ 0,0 ms). Malnazidos: 147847 -> 147847, 288778 -> 288778,
    6160,555 s -> 6160,597 s, Versatz 0,0 ms -> 0,0 ms.
  - Ziel-MP4: 1280x720, 24/1 fps, AAC unverändert, nur Video+Audio (Datenspur nicht übernommen).
  - Dekodier-MD5 (ffmpeg `-f md5`): erste 6000 Videobilder und erste 300 s Audio bei beiden gleich.
    Eine vollständige Dekodierung über die gesamte Laufzeit wurde nicht abgeschlossen (auf
    Nutzerwunsch gestoppt); ganzzahlige Paketgleichheit gilt für die gesamte Datei.
- **Synthetische TS-Fälle (in `%TEMP%` erzeugt):** 0,9 s Audio-Verzögerung (Versatz 876,8 ms -> 876,8 ms),
  30 fps und 23,976 fps: Paketzahlen, Rate, Auflösung, Versatz und Dekodier-MD5 (Video 6000 Bilder,
  Audio 300 s) gleich. Nicht praktisch geprüft: TS mit 23,9-Hz-Rasterfehler (kein Fixture erzeugt;
  die bestehende 23,9-Hz-Erkennung/-Korrektur ist formatneutral und bleibt unverändert).
- **Build:** `dist\mkv2mp4_v3.90.exe` = `1Ausgabe\mkv2mp4_v3.90.exe`, Dateiversion 3.90.0.0,
  SHA-256 `9B0C43D34CCF2E630C392BFBF7B2BAAA31E68DDE58826D493220FE0970DE691D`.
- **Offen:** Commit/Push, GitHub-Release v3.90 nur auf ausdrückliche Freigabe. Die NAS
  (`\\192.168.1.21\NAS-Share`) war ab 14:54:25 nicht mehr nutzbar (WLAN-Wechsel zeitgleich); vom
  Nutzer freigegeben waren nur die zwei Dateien unter `E:\Downloads\!rar\`. Die übrigen neun
  TS-Dateien der NAS sind daher nicht mit der neuen EXE geprüft; ihr früherer `ffprobe`-Befund
  (alle MPEG-TS, H.264 High 720p, AAC-LC, timed_id3; 24/1 fps außer The Medium 30/1 und Bridget Jones
  24000/1001) ist nur eine Vorabanalyse.

### v3.89 - MKV-IMPORT-FIX-002: Fehlende Tonspur erkennen (2026-12-27)

- **Auftrag/Version:** Ursprung sollte v3.88 werden. Der erste v3.88-Build enthielt die
  Erkennung, aber die Statusspalte (Breite 115) schnitt „Fehlerhaft – ohne Tonspur“ sichtbar ab.
  Fuer die geforderte vollstaendige sichtbare Anzeige wurden die Spaltenbreiten angepasst
  (Name 170, Groesse 70, Zielname 150, Fortschritt 200, Status 180; Summe unveraendert 770).
  Wegen build.ps1-Regel (vorhandene EXEs nie ueberschreiben) wurde die korrigierte finale
  Version **3.89** gebaut; v3.88 bleibt als Zwischenbuild liegen und ist nicht die Auslieferung.
- **ffprobe-Nachweis betroffene Datei:** `The Only Living Boy in New York (2017).mkv` im lokalen
  Quellordner vorhanden; `ffprobe -show_entries stream=index,codec_type,codec_name:format=duration`
  → Exit0, `index=0|codec_name=h264|codec_type=video`, `duration=5286.291667` – **keine Audiospur**.
- **Umsetzung (`ErzeugeJob`, `HatKonvertierbareHauptspur`, `PruefeAudio`, Status):**
  - Nach erfolgreicher Spurenanalyse wird fuer jede unterstuetzte Videodatei geprueft, ob
    mindestens eine eigene Audiospur (`Typ=="audio"`, nicht extern) vorhanden ist.
  - Ohne eigene Tonspur: `Job.OhneTonspur=true`, `Status=Fehler`, `Fehler="Ohne Tonspur"`,
    Hinweis „Ohne Tonspur – die Videodatei enthält keine eigene Audiospur …“,
    `AuswahlBestaetigt=false`. Statusspalte zeigt dauerhaft rot **`Fehlerhaft – ohne Tonspur`**;
    `StatusText` gibt diesen Text vor allen anderen Zusatzhinweisen zurueck. StatusBrush/Balken rot.
  - Vorrang vor `Vorhanden`, `Auswahl`, MP4-Rasterpruefung und 23,9-Hz-Hinweisen: auch eine
    unauffaellige MP4 ohne Audio wird nicht mehr uebersprungen, sondern als Fehler-Job gefuehrt;
    vorhandene Zieldateien unterdruecken den Fehlerstatus nicht.
  - `HatKonvertierbareHauptspur` liefert bei `OhneTonspur` immer false; damit bleibt die Datei aus
    `Einreihen`, `StarteNaechsten`, `Starten` und Autostart ausgeschlossen. `PruefeAudio` meldet
    den Fall als Warnung „keine eigene Tonspur … nicht konvertierbar“ statt „nichts zu pruefen“.
- **Tests v3.89 (Release):**
  - **`ImportRegression.ps1`: 20/20 PASS**, ExitCode0. Neu: `ohne_Tonspur_MKV`,
    `ohne_Tonspur_MKV_vorhandenes_Ziel`, `ohne_Tonspur_MP4`, `ohne_Tonspur_MP4_vorhandenes_Ziel`
    – jeweils UI-Status `Fehlerhaft – ohne Tonspur`, kein „MP4-Datei umgewandelt“, kein
    Konvertierungsstart trotz `-autostart -alle`, vorhandene `ALT-ZIEL`-Ziele unveraendert.
    Bestehende 16 Faelle (u. a. gueltige MKV mit Audio, inkompatibler Codec, ungepruefte MP4,
    CLI, Fake-ffprobe) weiter gruen.
  - **`SameInstanceRegression.ps1`: 9/9 PASS**, ExitCode0 (Regressionsschutz unveraendert).
  - **Raster-/Importreferenz mit Audio:** Teilmenge `b_raster2.mp4`, `Spaceballs_5min.mp4`,
    `gut.mp4`, `normal.mkv`, `multi_audio_normal.mkv`, `multi_audio_bug.mkv` → 5 Jobs,
    3 mit 23,9-Hz-Bug (unveraendert). Video-only-Fixturen werden nun erwartungsgemaess als
    „Fehlerhaft – ohne Tonspur“ statt als geprueft gefuehrt.
  - **Screenshot v3.89:** `1Ausgabe\MKV-IMPORT-FIX-002-v3.89.png` zeigt die genannte MKV rot mit
    vollstaendigem **„Fehlerhaft – ohne Tonspur“**, Zaehler Fehler:1, Wartend:0, 0 konvertiert.
- **Builds:** final `dist\mkv2mp4_v3.89.exe` = `1Ausgabe\mkv2mp4_v3.89.exe`, SHA-256
  `99BF3C7ED370ED8C5E1200C955A291EE957FB4CFCB7D65E439E5A0139DBCD028`, Dateiversion 3.89.0.0.
  Zwischenbuild v3.88 (nur Erkennung, Statusspalte abgeschnitten):
  `dist\mkv2mp4_v3.88.exe` = `1Ausgabe\mkv2mp4_v3.88.exe`, SHA-256
  `5D6767E933F19D97483E298679902634F5CD959AC7D0A5AEF7718546BD9509B2`.

### v3.87 - MKV-IMPORT-FIX-001E: Laufzugehörigkeit und Quellgültigkeit (2026-12-27)

- **Ausgang:** v3.86 (`e29375a`). Nur die drei verbliebenen Befunde, keine Oberflaechenaenderung.
- **A01 Laufzugehoerigkeit ab Ausloesung:**
  - Rot v3.86: Eine manuelle Zugabe, die VOR dem Autostart ausgeloest wurde, aber erst waehrend
    des Autostart-Laufs fertig analysiert war, traf in `HinzugefuegtUebernehmen` auf
    `_laeuft==true` und wurde in die laufende Warteschlange eingereiht/gestartet. Ausserdem
    entfernte `Abschluss()` alle Jobs mit Status `Vorhanden` aus `_jobs`, auch nicht teilnehmende
    manuelle Dateien mit vorhandenem Ziel.
  - Gruen v3.87: `DateienHinzufuegen` haelt beim Ausloesen (UI-Thread) `AusloeseLaufId` fest
    (`_laeuft ? _laufId : 0`, bei Startimport 0). `Job.AusloeseLaufId` wird beim Anlegen gesetzt.
    Die `_laeuft`-Ergaenzung in `HinzugefuegtUebernehmen` akzeptiert nur manuelle Jobs mit
    `AusloeseLaufId != 0 && == _laufId`, die nicht Startimport sind. Vor dem Autostart ausgeloeste
    oder aus einem anderen Lauf stammende Zugaben bleiben `Wartet` in der Liste, unabhaengig vom
    Abschlusszeitpunkt. Waehrend des laufenden Auftrags ausgeloeste Zugaben werden wie bisher
    ergaenzt.
  - `_laufJobs` (HashSet) haelt die genau bei Laufstart eingereihten Jobs. `Abschluss()` entfernt
    `Vorhanden`-Eintraege, zaehlt Fehler/Forced und bildet die Zusammenfassung (`x von n`) nur
    ueber diese Teilnehmer. `-alle` bestaetigt bei `Starten(true)` nur Startimport-Jobs. Nicht
    teilnehmende Jobs samt vorhandenen Zieldateien bleiben sichtbar und unveraendert.
- **A02 Quellgueltigkeit vor Verarbeitung:**
  - Rot v3.86: `Arbeite` startete mit den bei der Analyse gespeicherten Spuren/Befunden, ohne
    Groesse/mtime der Hauptquelle vor der Verarbeitung erneut zu pruefen. Eine nach der Analyse
    geaenderte Quelle wurde mit veralteten Daten konvertiert.
  - Gruen v3.87: Direkt nach dem Lauf-Check und VOR `ExternePruefen`/jedem ffprobe-/ffmpeg-Start:
    `Helfer.DateiZustand(j.Quelle)` gegen `j.Groesse` und `j.QuelleMtimeUtc`. Nicht erreichbar →
    Fehler „Quelle nicht erreichbar oder nicht lesbar … bitte Datei erneut einlesen“; geaendert →
    „Quelle wurde seit der Analyse geändert … Spurdaten/Zeitstempel veraltet …“. Kein Prozessstart,
    keine Zieldatei; Job Status `Fehler` mit Grund, erneuter Import ersetzt die Analyse.
- **A03 deterministische Tests (`SameInstanceHarness.cs`/`SameInstanceRegression.ps1` erweitert):**
  - Neue synchronisierte Szenarien (Datei-/Release-Marker statt Zufall):
    - `autostart_manual_before`: Startimport durch Fake-ffprobe blockiert; manuelle `fast.mkv`
      und `mitziel.mkv` (mit vorhandener Ziel-MP4 `ALT-ZIEL`) vor Autostart fertig; Freigabe →
      nur Startimport wird konvertiert; `fast.mkv` bleibt `Wartet`, `mitziel.mkv` bleibt nach
      Laufabschluss sichtbar `Vorhanden`, Ziel unveraendert.
    - `autostart_manual_during`: Startimport startet Lauf (`fake ffmpeg` haelt ihn aktiv);
      `manual_slow.mkv` war vorher ausgeloest und endet waehrend des Laufs → bleibt `Wartet`,
      nicht in `_warteschlange`, keine Ausgabe.
    - `manual_during_run_enqueued`: `lang.mkv` laeuft; `fast.mkv` wird erst danach ausgeloest →
      wird ergaenzt und im laufenden Auftrag verarbeitet (Status nicht `Wartet`).
    - `source_validity`: drei Quellen analysiert; `changed.mkv` nach Analyse geaendert,
      `gone.mkv` geloescht, `control_ok.mkv` unveraendert. Lauf → nur `control_ok.mp4` gueltig
      erzeugt; geaenderte und nicht erreichbare Quelle Status `Fehler` mit passender Meldung,
      keine Ausgabedatei, geaenderte Testdatei nicht von der App veraendert.
- **Tests v3.87 (Release `dist\mkv2mp4_v3.87.exe`, Testbuild identischer Quellstand):**
  - **`SameInstanceRegression.ps1`: 9/9 PASS**, ExitCode 0 (5 bisherige + 4 neue Szenarien).
  - **Rot v3.86 mit erweitertem Harness:** `autostart_manual_before` FAIL („nicht teilnehmende
    Datei mit Ziel bleibt nach Laufabschluss sichtbar“), `autostart_manual_during` FAIL
    („vor Autostart ausgeloeste manuelle Datei bleibt Wartet“), `source_validity` FAIL
    („geaenderte Quelle NICHT konvertiert“ = sie wurde konvertiert). `manual_during_run_enqueued`
    und die uebrigen 5 waren gruen.
  - **`ImportRegression.ps1`: 16/16 PASS**, ExitCode 0 (Standard-EXE v3.87).
  - **Rastererkennung v3.87 (12 Fixturen):** 11 Jobs, 3 mit 23,9-Hz-Bug, unveraendert.
  - Keine Desktop-Automation; praktische Explorer-/NAS-Abnahme bleibt beim Nutzer.
- **Build v3.87:** `dist\mkv2mp4_v3.87.exe` = `1Ausgabe\mkv2mp4_v3.87.exe`, SHA-256
  `40AAFF03FF6BC032EBF50326428993ACED7CA91EB39DB3D1373CDBC9F4039F6D`, Dateiversion 3.87.0.0,
  `mp4fpsmod.exe` daneben.

### v3.86 - MKV-IMPORT-FIX-001D: Abschließende Sicherheitskorrekturen (2026-12-27)

- **Ausgang:** v3.85 (`e446014`). Nur B09/B12/B13, keine Oberflaechen- oder Probed-Aenderungen.
- **B09/A01 eindeutiges Analyseergebnis:**
  - Rot v3.85: `ErzeugeJob` lieferte fuer „nachweislich unauffaellige MP4“ und fuer fruehe
    Fehlschlaege (z. B. Datei zwischen Klassifikation und Analyse nicht mehr erreichbar,
    `DateiZustand` false) beide `null`. Der Aufrufer wertete jedes `null` bei `.mp4` als
    unauffaellig und konnte dadurch einen bestehenden Eintrag faelschlich entfernen.
  - Gruen v3.86: `ErzeugeJob(f, out bool mp4NachweislichUnauffaellig)`. Das Flag ist nur am
    positiv abgeschlossenen Zweig `spuren!=null && Befund.Geprueft && !Betroffen` true.
    Nicht erreichbar/verschwunden/Abbruch/Fehler liefern `null, false`. Bereinigung alter
    Eintraege (`VeraltetenEintragEntfernen`, nur Liste) ausschliesslich bei Flag true; sonst
    Abweisung „MP4 nicht lesbar oder Analyse nicht abgeschlossen – kein Nachweis unauffaellig“
    und vorhandener Job bleibt unangetastet.
  - Cache-Treffer werden vor Verwendung erneut per `DateiZustand` gegen Groesse/mtime geprueft;
    bei Aenderung wird der Cache verworfen und neu analysiert, bei voruebergehendem
    Zugriffsfehler gibt es keinen Job (kein alter Befund, keine Bereinigung).
- **B12/A02 Autostart vollstaendig begrenzt:**
  - Neues Job-Flag `StartimportZugehoerig`, gesetzt nur fuer Jobs des jeweiligen Startimports
    (`-autostart -dateien` im selben Task, `-autostart -quelle` in `EinlesenUebernehmen`).
  - `Starten(bool nurStartimport=false)`: Zaehlung offener Auswahlen, Ueberschreibermittlung
    und Einreihung beruecksichtigen bei `true` ausschliesslich markierte Jobs. Gleichzeitig
    manuell hinzugefuegte Dateien bleiben `Wartet` und werden nicht mitgestartet. Sind keine
    startbaren Startimport-Jobs vorhanden, wird kein Status ueberschrieben und nichts gestartet.
  - Manuelle Zugaben waehrend eines bereits laufenden Auftrags nutzen weiterhin den normalen
    `_laeuft`-Zweig in `HinzugefuegtUebernehmen` und werden wie bisher eingereiht.
  - Die Freigabe ist lokales Argument des Start-Tasks; Abbruch/Fehler/leere Liste verwerfen sie.
- **B13/A03 deterministische Tests:**
  - `tests\ImportRegression.ps1` Default-EXE v3.86; 16 externe Faelle unveraendert plus UI-Status,
    ffprobe-Gueltigkeit und Fake-ffprobe.
  - **Neu `tests\SameInstanceHarness.cs` + `tests\SameInstanceRegression.ps1`:** kompiliert
    einen STA-Reflection-Treiber, laedt die echte EXE, erzeugt `MainWindow` und ruft die
    produktiven privaten `DateienHinzufuegen`/`Starten`-Pfade in **derselben Instanz** auf
    (Dispatcher gepumpt, keine Desktop-/Maus-Automation). Szenarien:
    `unchecked_cleanup`, `unreachable_keep`, `failed_then_success_settings`,
    `autostart_manual`, `autostart_failed_manual`.
- **Tests v3.86 (Release `dist\mkv2mp4_v3.86.exe`):**
  - **`ImportRegression.ps1`: 16/16 PASS**, ExitCode 0.
  - **`SameInstanceRegression.ps1`: 5/5 PASS**, ExitCode 0:
    - `unchecked_cleanup`: ungepruefte MP4 -> zweite Analyse `cleanpts` -> alter Eintrag entfernt,
      Quelldatei bleibt.
    - `unreachable_keep`: ungepruefte MP4 -> Datei vor zweitem Import geloescht -> Eintrag bleibt
      `Auswahl`, keine falsche Bereinigung.
    - `failed_then_success_settings`: Nachanalysefehler -> `Geprueft=False`, Code
      `nachanalyse_fehler`, nicht im Cache; bestaetigte Auswahl + Audio-Titel „MeinTon“/Sprache
      `deu`/Abwahl gesetzt; erfolgreicher Wiederimport -> `Geprueft=True`, Cache enthaelt
      gepruefte Analyse, keine Doppelung, manuelle Einstellungen erhalten.
    - `autostart_manual`: Startimport `start.mkv` (`startNachImport=true`) plus gleichzeitig
      manuelle `manual.mkv` -> nur `start.mp4` erzeugt, `manual.mp4` fehlt, `manual.mkv` bleibt
      `Wartet`.
    - `autostart_failed_manual`: vollstaendig abgewiesener Startimport (`bad.txt`) plus manuelle
      `manual2.mkv` -> keine Konvertierung der manuellen Datei, bleibt `Wartet`.
  - **Rot-Nachweis v3.85 mit neuem Harness:** `autostart_manual` FAIL („manuelle Datei NICHT
    automatisch konvertiert“ – v3.85 konvertierte sie mit). `unchecked_cleanup`,
    `unreachable_keep` (Klassifikationspfad), `failed_then_success_settings` und
    `autostart_failed_manual` waren dort gruen; der mehrdeutige `null`-Pfad in `ErzeugeJob`
    ist durch die neue out-Signatur und die zusaetzliche Cache-Zustandspruefung abgesichert.
  - **Rastererkennung v3.86 (12 Fixturen):** 11 Jobs, 3 mit 23,9-Hz-Bug, unveraendert.
  - **Nicht durchgefuehrt:** praktische Desktop-Drags (nicht Teil dieses Auftrags; v3.84/v3.85
    bereits als offen dokumentiert). Keine neuen GUI-Automationsversuche.
- **Build v3.86:** `dist\mkv2mp4_v3.86.exe` = `1Ausgabe\mkv2mp4_v3.86.exe`, SHA-256
  `DAB7A5E830140AB08B9A11E2D5BF0F369BDE74703CCEBFFD01AED374F35B7B27`, Dateiversion 3.86.0.0,
  `mp4fpsmod.exe` daneben. Testbuild `dist\test\mkv2mp4_v3.86_test.exe` (Zwischenstand,
  beide Suites gruen).

### v3.85 - MKV-IMPORT-FIX-001C: Abschließende Importabsicherung (2026-12-27)

- **Ausgang:** v3.84 (`50dc583`).
- **B09 (veralteter MP4-Eintrag + Einstellungen):**
  - Rot v3.84: Wurde eine zuvor ungepruefte MP4 beim erneuten Import nachweislich als
    unauffaellig erkannt, lieferte `ErzeugeJob` `null`; der alte `Auswahl · 23,9-Hz ungeprüft`-
    Eintrag blieb in der Liste stehen. Ausserdem ersetzte die Wiederanalyse ungepruefter Dateien
    den Job durch ein frisches Default-Objekt und verwarf damit bestaetigte Spurauswahl/
    manuelle Einstellungen.
  - Gruen v3.85: `VeraltetenEintragEntfernen` (UI-Liste, nie Datei) entfernt bei nachweislich
    unauffaelliger MP4 den vorhandenen nicht laufenden Eintrag derselben Datei aus `_jobs`,
    `_alleJobs`, `_zusatzJobs` und Warteschlange, korrigiert Bytes/Zaehler/Statistik und meldet
    „veralteten Listeneintrag entfernt“. Nur wenn kein alter Eintrag existiert, bleibt die
    bisherige Abweisung „MP4 ohne Rasterfehler“. `UebernehmeBestaetigteEinstellungen` kopiert
    bei unveraenderter Datei bestaetigte Auswahl (Ausgewaehlt, Extrahieren), manuelle Sprache,
    Titel, Standard, Versatz sowie hinzugefuegte externe Tonspuren in die neue Analyse und
    setzt `AuswahlBestaetigt=true`.
- **B10 (Einreihungspfade/Status):**
  - `SpurenWaehlen` setzte `Wartet` bisher vor der Konvertierbarkeits-/Quellschutzpruefung.
    v3.85 prueft nach Quellkonflikt und Bestaetigung `IstInhaltlichKonvertierbar`; nur dann
    `Wartet`/`Einreihen`. Ungepruefte MP4, fehlende Hauptspur oder gesperrte Jobs bleiben
    `Auswahl`/`Fehler` und werden nie dauerhaft `Wartet`. Abbrechen des Dialogs reiht nur neu
    ein, wenn `Einreihen` erfolgreich ist, sonst `Auswahl`.
  - Weitere Pfade (`HinzugefuegtUebernehmen`, `Starten`, `StarteNaechsten`, `Einreihen`) nutzen
    weiterhin `IstInhaltlichKonvertierbar`/`KannGestartetWerden`; Laufzeitfehler mit Spuren
    bleiben wiederholbar, Analysefehler (`Spuren==null`) nie.
- **B11 (CLI `-alle` + Ziele + Wiederholung):**
  - Rot v3.84: `_alleSpuren` wurde erst NACH der Ermittlung der vorhandenen Ziele angewandt;
    dadurch wurde ein wegen unbestätigter Spurauswahl zunaechst als nicht konvertierbar
    eingestufter Job mit vorhandenem Ziel uebersprungen statt in die Ueberschreibabfrage
    aufgenommen. Ausserdem wurden alle Status `Fehler` mit Ziel uebersprungen, auch
    wiederholbare Laufzeit-Konvertierungsfehler mit vollstaendigen Spuren.
  - Gruen v3.85: `-alle` setzt `AuswahlBestaetigt` fuer alle Jobs VOR der Zielermittlung;
    die anschliessenden Pruefungen (`Sperre`, `Spuren!=null`, `AuswahlBestaetigt`,
    `HatKonvertierbareHauptspur` inkl. MP4-Betroffen-Bedingung) bleiben voll wirksam.
    `vorhanden` schliesst nur noch Analysefehler (`Spuren==null`) und nicht konvertierbare Jobs
    aus, nicht pauschal `Status==Fehler`; Laufzeitfehler mit validen Spuren werden bei
    vorhandenem Ziel korrekt gefragt/ueberschrieben oder behalten.
- **B12 (Autostart strikt gebunden):**
  - Rot v3.84: globales `_autostartDateienAusstehend` konnte bei paralleler manueller Zugabe
    von deren Abschluss verbraucht werden oder nach Abbruch/Fehler des Startimports haengen
    bleiben und einen spaeteren Import starten.
  - Gruen v3.85: `startNachImport` ist lokales Argument genau des Startaufrufs
    (`DateienHinzufuegen(_startDateien, false, _autostart && quelle leer)` →
    `DateienHinzufuegenArbeit(..., startNachImport)`). Nur dieser Task kann `Starten()` nach
    seinem Importabschluss aufrufen. Manuelle Zugaben haben immer `false`; bei Abbruch,
    Token-/ID-Wechsel, Fehler oder vollstaendig leerer Liste verfaellt die Freigabe mit dem
    Task. Keine globale Flagge mehr.
- **B13 (Regressionstests):** `tests\ImportRegression.ps1` Standard-EXE auf v3.85 gesetzt;
  prueft zusaetzlich UI-Statuswerte per UI Automation (`Wartet · OK`, `Fehler: 1`,
  `Auswahl · 23,9-Hz ungeprüft`, `… MP4-Datei umgewandelt`), validiert Ausgabedateien per
  ffprobe (Video-Codec lesbar) statt nur Groesse, und enthaelt dauerhaft kompilierten
  Fake-ffprobe fuer fehlende PTS, Nachanalysefehler und Wiederimport.
- **Tests v3.85 (Release):**
  - **`ImportRegression.ps1` gegen `dist\mkv2mp4_v3.85.exe`: 16/16 PASS**, ExitCode 0:
    gueltige MKV (Status Wartet·OK), beschaedigte MKV/MP4 (Status Fehler:1), inkompatibler
    Hauptcodec (Auswahl·ungeprueft, kein Start, Ziel unveraendert), nicht erreichbar/nicht
    unterstuetzt, ungepruefte MP4 mit `-autostart -alle` (kein Start, keine Ausgabedatei),
    echte Konvertierung mit ffprobe-gueltiger Ausgabe, `-ueberschreiben`/`-behalten` in beiden
    Reihenfolgen (Zielinhalt und Gueltigkeit), Fake fehlende PTS (Nachanalyse ausgeloest,
    `geprueft_ok`), Fake Nachanalysefehler (`nachanalyse_fehler`, `Wartet · 23,9-Hz ungeprüft`),
    Fake Wiederimport ohne Fehler (`geprueft_ok`, `Wartet · OK`).
  - **Rastererkennung v3.85 (12 lokale Fixturen):** 11 Jobs, **3 mit 23,9-Hz-Bug**
    (`b_raster2.mp4`, `Spaceballs_5min.mp4`, `multi_audio_bug.mkv`), unveraendert zu v3.81/v3.83/v3.84.
  - **NAS v3.85 (Release, `-dateien`, minimiert):** Zieldatei Exit0 nach **27.789 s**,
    `Geprueft=True Code=geprueft_ok`, keine PTS-Nachabfrage (gleicher schneller Pfad), 1 neu,
    0 abgewiesen, Titel 1 Datei/0 Fehler; Gesamt 28.692 s. Gegenuber v3.84 (57.068 s) und
    v3.83 (33.031 s) keine Verlangsamung; Netzwerkantwort schwankt weiterhin.
  - **Nicht automatisiert/praktisch offen:** B09-Bereinigung eines alten MP4-Eintrags in
    derselben laufenden Instanz (Code umgesetzt; Fake-Wiederimport belegt Analyse/Cache,
    nicht den UI-Entfernen-Pfad), SpurenWaehlen-Statuswechsel mit realem Dialog, Autostart-
    Negativfall mit gleichzeitiger manueller Zugabe in derselben Instanz. Praktische A04-Punkte
    (beschaedigte Datei waehrend laufender Konvertierung per Explorer-Drag; echter Explorer-
    Drag ueber NAS in v3.85) nicht abgeschlossen. **Konkrete Ursache:** Die GUI-Automation
    (cua-driver) auf dem gemeinsam genutzten Desktop kollidierte bei den Drag-Versuchen mit
    wechselnden Vordergrundfenstern (Browser/OpenCode) und wurde vom Nutzer abgebrochen; ein
    Drag landete dadurch im falschen Fenster. Eine verlaessliche, nicht stoerende reale
    Explorer-Mausabnahme war in dieser Sitzung nicht durchfuehrbar. Keine Sicherheitszonen,
    Registry oder UAC geaendert; kein Erfolg fuer diese praktischen Punkte behauptet.
- **Build v3.85:** `dist\mkv2mp4_v3.85.exe` = `1Ausgabe\mkv2mp4_v3.85.exe`, SHA-256
  `443CCC3CD9714EBFD1832B47AF28448724DC57301BC4C4287090B2614BFEE763`, Dateiversion 3.85.0.0,
  `mp4fpsmod.exe` daneben. Testbuild `dist\test\mkv2mp4_v3.85_test.exe` (Zwischenstand, 16/16 PASS).

### v3.84 - MKV-IMPORT-FIX-001B: Import- und Analysesicherheit (2026-12-27)

- **Ausgang:** v3.83 (`4f6fb26`). **Rot in v3.83 / Korrektur in v3.84:**
  - **B06 (ungeprüfte MP4):** v3.83 verwarf eine MP4 mit `Geprueft=false` wie eine unauffaellige
    MP4 (`spuren!=null && !Betroffen -> return null`). v3.84 ueberspringt nur noch **nachweislich
    geprueft unauffaellige** MP4 (`Geprueft=true && !Betroffen`). Ungepruefte MP4 wird als
    `Auswahl · 23,9-Hz ungeprüft` sichtbar aufgenommen; Tooltip nennt zusaetzlich „MP4 ohne
    bestätigten 23,9-Hz-Rasterfehler – keine Konvertierung/Reparatur freigegeben“.
    `HatKonvertierbareHauptspur` verlangt bei MP4-Quellen `Befund.Betroffen==true`; `AuswahlBestaetigt`
    bleibt bei ungepruefter MP4 false. Damit ist sie aus `Einreihen`, `StarteNaechsten`, `Starten`
    und `-alle` ausgeschlossen (auch `-autostart -alle` startet keine Konvertierung).
  - **B07 (Paketzählung):** v3.83 erhoehte `GesamtPakete` nur bei gueltigem `stream_index` UND
    gueltigem PTS. v3.84 zaehlt jedes Paket mit `stream_index=` sofort; fehlende/ungueltige PTS
    (`pts=N/A`) erhoehen das 600er-Limit, liefern aber keinen PTS-Wert. Die Unvollstaendigkeits-
    pruefung (`Gesamt>=600 && VideoPts<600` oder `<24`) greift dadurch korrekt.
  - **B08 (Zeitlimit Nachanalyse):** Die gezielte PTS-Nachanalyse nutzte in v3.83 `Probe` mit
    60 s. v3.84 ruft `Helfer.Run` direkt mit `AnalyseZeitlimitMs` (180 s) auf. Ergebnis/Exit/Dauer/
    Stderr werden im Diagnoseprotokoll festgehalten, getrennt nach `nachanalyse_zeitlimit` und
    `nachanalyse_fehler`; zusaetzlich Codes `zu_wenige_video_pts`, `keine_kompatible_hauptvideospur`,
    `mehrere_hauptvideospuren`, `metadaten_rundenrate_fehlt`, `metadaten_timebase_fehlt`,
    `kein_eindeutiges_raster`, `muster_nicht_eindeutig`, `geprueft_ok`, `betroffen`. Ungepruefte
    Dateien werden im Protokoll mit Code als Warnung gefuehrt, nie als OK.
  - **B09 (Cache/Wiederimport):** v3.83 cached auch Analysen mit `Geprueft=false`; ein einmaliger
    Nachanalysefehler blieb dadurch fuer dieselbe Datei im Prozess dauerhaft. v3.84 cached nur
    `versuchErfolg && Befund.Geprueft`; ungepruefte Ergebnisse werden nicht in `_analyseCache`
    uebernommen. `HinzugefuegtUebernehmen` behandelt `altUngeprueft` wie ersetzbar: erneuter
    Import derselben unveraenderten Datei ersetzt den ungeprueften Job durch das neue Ergebnis
    (auch Status `Auswahl`). Schneller Pfad (ein ffprobe-Aufruf ohne Nachanalyse bei genuegend
    Video-PTS) bleibt erhalten.
  - **B10 (Konvertierbarkeit vor Status):** `IstInhaltlichKonvertierbar` + `KannGestartetWerden`
    (Spuren vorhanden, Auswahl bestaetigt, Hauptvideospur kompatibel/ausgewaehlt, bei MP4
    bestaetigter Rasterfehler). `Starten` prueft Inhaltlichkeit **vor** Status-/Fehler-Reset;
    `HinzugefuegtUebernehmen` reiht erst ein und setzt `Wartet` nur bei Erfolg, sonst `Auswahl`.
    Laufzeit-Konvertierungsfehler mit vollstaendigen Spuren bleiben beim naechsten Start
    wiederholbar; Analysefehler (`Spuren==null`) nie. `StarteNaechsten` setzt gesperrte Jobs nicht
    mehr auf `Wartet`, sondern laesst Fehlergrund/Status konsistent.
  - **B11 (CLI):** `-autostart` zusammen mit `-dateien` startete in v3.83 nicht (nur `-quelle`).
    v3.84: einmalige Freigabe `_autostartDateienAusstehend`; nach Importabschluss des
    Startstapels (und ggf. Hinweis-Dialog) wird `Starten()` aufgerufen, nicht bei spaeteren
    manuellen Zugaben. `-ueberschreiben`/`-behalten` bleiben reihenfolgebasiert (letzte Option
    gewinnt) und wurden in beiden Reihenfolgen geprueft; `-alle` bestaetigt nur kompatible
    Spuren, umgeht aber nie die Hauptspur-/MP4-Sperren.
- **Tests v3.84:**
  - **Automatisierte Regression `tests\ImportRegression.ps1` gegen Release: 13/13 PASS.**
    Enthalten: gueltige MKV inkl. Titelversion; beschaedigte MKV; beschaedigte MP4 mit/ohne Ziel;
    beschaedigte MKV mit Ziel; inkompatibler MPEG-2-Hauptcodec mit Ziel + `-autostart` (kein
    Prozessstart, Ziel unveraendert); nicht erreichbar; nicht unterstuetzt; ungepruefte MP4 mit
    wenigen Video-PTS + `-autostart -alle` (Status Auswahl, keine `_korrigiert.mp4`); echte
    Konvertierung `konvertieren.mkv -> konvertieren.mp4` per `-autostart -dateien` (Ausgabe
    erzeugt); `-ueberschreiben` ersetzt `ALT-ZIEL`; `-behalten` behaelt `ALT-ZIEL`;
    `-ueberschreiben -behalten` behaelt; `-behalten -ueberschreiben` ersetzt.
  - **Ungepruefte MP4 praktisch:** `tiny_12frames.mp4` (0,5 s, 12 Frames) → Liste: 1 Datei,
    Status **`Auswahl · 23,9-Hz ungeprüft`**; `clean_24.mp4` (2 s, geprueft unauffaellig) wurde
    abgewiesen/ohne Job wie vorgesehen.
  - **Fehlende PTS / Nachanalysefehler / Wiederimport (Fake-ffprobe-Proxy):** kombinierte Abfrage
    mit 600 Paketzeilen, davon 30 gueltige Video-PTS und 570 `pts=N/A` → `PTS-Nachanalyse`
    wurde ausgeloest (nur mit korrekter Paketzaehlung). Mit Marker schlug Nachanalyse mit Exit1
    fehl → `Geprueft=False, Code=nachanalyse_fehler`; derselbe unveraenderte Probe-Import ohne
    Marker → `Geprueft=True, Code=geprueft_ok`, kein dauerhafter Cache-Eintrag des Fehlers.
  - **Rastererkennung v3.84 (12 lokale Fixturen):** `b_raster2.mp4`, `Spaceballs_5min.mp4`,
    `multi_audio_bug.mkv` = 3 mit 23,9-Hz-Bug; `multi_audio_normal.mkv`, `normal.mkv`,
    `clean_24/25/30/50/60.mkv` = OK; `gut.mp4` ohne Job; `tiny_12frames.mkv` ungeprueft.
    Dialog nannte genau die drei betroffenen Dateien, „In Ordnung: 7“ (11 Jobs gesamt).
    Gegenueber v3.81 (3 betroffen) keine Regression; v3.81 zaehlte `tiny_12frames.mkv`
    faelschlich als OK.
  - **NAS v3.84 (Release, `-dateien`, minimiert):**
    - Einzeln Zieldatei: ffprobe Exit0 nach **57.068 s**, `Zeitpruefung Geprueft=True Code=geprueft_ok`,
      1 neu, keine PTS-Nachabfrage, Titel 1 Datei/0 Fehler; Gesamt 58.024 s inkl. Prozessstart.
    - Mehrfach Zieldatei + `The Gallerist (2026).mkv`: Zieldatei Exit0 nach **26.314 s** (keine
      Nachabfrage), Gallerist Exit0 nach 335 ms + PTS-Nachanalyse 393 ms (beide `geprueft_ok`),
      2 neu, Titel „2 Dateien eingelesen“; Gesamt 27.798 s.
    - **Geschwindigkeitsvergleich v3.83:** Einzeln v3.83 33.031 s, v3.84 57.068 s (hoehere
      NAS-Antwortzeit in diesem Lauf; identischer Code-Pfad mit genau einem ffprobe-Aufruf und
      ohne Nachabfrage). Mehrfach v3.83 Ziel 31.010 s / gesamt 32.177 s, v3.84 Ziel 26.314 s /
      gesamt 27.798 s (schneller). Keine strukturelle Verlangsamung durch v3.84; Netzwerkzeiten
      schwanken (bisher gemessen 26–72 s fuer dieselbe Zieldatei).
  - **Praktisch / offen:** Fehlerhafte Datei waehrend laufender Konvertierung per Drag & Drop
    sowie echter Explorer-Drag ueber NAS fuer v3.84 wurden wegen Abbruchs des GUI-Tests durch den
    Nutzer nicht abgeschlossen; kein Erfolg behauptet. Die automatisierte Konvertierung, der
    lokale Explorer-Drag (v3.83) und der NAS-Import per `-dateien` belegen die jeweiligen Pfade.
    Manuelle Abnahme durch den Nutzer offen.
- **Build v3.84:** `dist\mkv2mp4_v3.84.exe` = `1Ausgabe\mkv2mp4_v3.84.exe`, SHA-256
  `C20A9B3C29633C41EF334FC51F5A2682F2A455A8D3EC31B072222D0F084C1D0B`, Dateiversion 3.84.0.0,
  `mp4fpsmod.exe` daneben. Testbuild `dist\test\mkv2mp4_v3.84_test.exe` (Zwischenstand).

### v3.83 - MKV-IMPORT-FIX-001A: Importkorrektur und Regressionsschutz (2026-12-27)

- **Ausgang:** v3.82 (`87b20fa`). **A01-Befund:** Die kombinierte Abfrage las `%+#600` Pakete ueber
  ALLE Spuren. Bei mehreren Audio-/Datenspuren enthielt die Video-PTS-Stichprobe entsprechend
  weniger Pakete; bei zu wenigen Paketen lieferte `ErmittleZeitBefund` bisher `null`, was die
  Statusspalte als „OK“ anzeigte. Das war eine Regression der 23,9-Hz-Erkennung gegenueber v3.81
  (dort gezielte Videospur-Abfrage mit 600 Paketen).
- **Korrektur A01:**
  - `ZeitBefund.Geprueft` (dreiwertig: Betroffen / geprueft kein Bug / nicht abschliessend
    pruefbar). `ErmittleZeitBefund(datei, spuren, roh)` prueft die Video-PTS-Anzahl: Wurden in
    der kombinierten Abfrage 600 Gesamtpakete erreicht und davon < 600 Video-Pakete ODER < 24
    Video-Pakete geladen, folgt eine gezielte Nachabfrage nur der Videospur
    (`-select_streams <idx> -read_intervals %+#600 -show_entries packet=pts`). Schlaegt sie fehl
    oder bleiben < 24 Video-PTS: `Geprueft=false`.
  - Statusspalte: „23,9-Hz-Bug“ / „OK“ nur bei `Geprueft=true` / „23,9-Hz ungeprüft“ sonst.
    Tooltip „23,9-Hz-Prüfung nicht abschließend möglich …“. Bug-Hinweis-Dialog zaehlt nur
    ausdruecklich gepruefte unauffaellige Dateien als „In Ordnung“, nie ungepruefte.
  - Beschleunigung bleibt: Einkanalige Video-Dateien (u. a. die NAS-Zieldatei) brauchen keine
    Nachabfrage; nur Mehrspur-Dateien mit unvollstaendiger Video-Stichprobe zahlen die gezielte
    Zusatzabfrage.
- **Vergleichstests v3.81 vs. v3.83 (lokale Fixturen, `-dateien`):**
  - 12 Dateien: `b_raster2.mp4` (Rasterfehler), `Spaceballs_5min.mp4` (Rasterfehler),
    `multi_audio_bug.mkv` (Rasterfehler + 3 Audiospuren), `multi_audio_normal.mkv` (sauber,
    3 Audiospuren), `normal.mkv`, `gut.mp4` (unauffaellige MP4), `clean_24/25/30/50/60.mkv`,
    `tiny_12frames.mkv` (12 Video-Pakete). v3.81: 11 Jobs, **3 mit 23,9-Hz-Bug**; v3.83:
    11 Jobs, **3 mit 23,9-Hz-Bug** (b_raster2, multi_audio_bug, Spaceballs_5min).
  - 10er-Teilmenge ohne Spaceballs: v3.81 Dialog „b_raster2.mp4, multi_audio_bug.mkv“,
    „In Ordnung: 8“ (zaehlte `tiny_12frames.mkv` faelschlich als OK). v3.83: dieselben 2
    betroffen, „In Ordnung: 7“; `tiny_12frames.mkv` = **„Wartet · 23,9-Hz ungeprüft“**.
    `clean_24/25/30/50/60` und `multi_audio_normal` = OK; `gut.mp4` bleibt ohne Job.
  - `PTS-Nachanalyse Videospur 0: Erfolg=True` im Diagnoseprotokoll fuer die Mehrspur-/langen
    Dateien; die einspurige NAS-Zieldatei hatte keine Nachabfrage.
- **Korrektur A02:**
  - `HinzugefuegtUebernehmen` waehrend laufendem Konvertierungsvorgang: Fehler-Jobs
    (`Status=Fehler` oder `Spuren=null`) bleiben Fehler, Fehlertext/Hinweis bleiben erhalten,
    sie werden NICHT auf Wartet gesetzt und NICHT eingereiht. Nicht konvertierbare gueltige
    Dateien werden Status `Auswahl` (kein Einreihen). Nur konvertierbare, bestaetigte Dateien
    kommen in die Warteschlange; Analyse-Hinweise werden nicht mehr ueberschrieben.
  - Neue Sperren `HatKonvertierbareHauptspur` (Hauptvideo muss nicht angehaengt, kompatibel und
    ausgewaehlt sein) und `KannGestartetWerden` (Spuren vorhanden, Auswahl bestaetigt, nicht
    Fehler/Fertig/Vorhanden/Abgebrochen/aktiv). `Einreihen` und `StarteNaechsten` pruefen beides
    defensiv; ohne kompatible Hauptvideospur bleibt ein Job `Auswahl` und wird nie gestartet.
  - `ErzeugeJob`: beschaedigte MP4 (`spuren==null`) wird als Fehler-Job mit Grund aufgenommen
    (vorher faelschlich wie „unauffaellige MP4“ verworfen); intakte unauffaellige MP4 bleibt
    ohne Job. Nicht konvertierbare Dateien erhalten `Auswahl` statt `Vorhanden`; `Vorhanden`
    nur noch fuer tatsaechlich konvertierbare Dateien.
  - `Starten`: Ueberschreibabfrage schliesst Fehler-Jobs, Jobs ohne Spuren, unbestaetigte und
    nicht konvertierbare Jobs aus – auch bei vorhandener Ziel-MP4. Bestehender Quellenschutz
    unveraendert.
- **Tests v3.83:**
  - **Automatisierte Regression `tests\ImportRegression.ps1` gegen Release: 7/7 PASS**
    (gueltige MKV inkl. Titelversion, beschaedigte MKV, beschaedigte MP4 mit vorhandenem Ziel,
    beschaedigte MKV mit vorhandenem Ziel, inkompatibler Hauptcodec MPEG-2 mit vorhandenem Ziel,
    nicht erreichbar, nicht unterstuetzt). Ziele mit Inhalt `ALT-ZIEL` blieben unveraendert,
    `-autostart` startete keine Konvertierung fehlerhafter/inkompatibler Quellen.
  - Praktisch mit `-autostart` (Release, minimiert): `broken.mkv` = Fehler, `broken.mp4` =
    Fehler, `inkompatibel_mpeg2.mkv` = **„Auswahl · 23,9-Hz ungeprüft“**, Fehlerzaehler2,
    **keine Ueberschreibabfrage**, vorhandene Ziel-Dateien unveraendert (22/31 Bytes), 0 aktiv.
  - **Tatsaechlicher Explorer-Drag-and-Drop v3.83:** markierte lokale `neu_waehrend_lauf.mkv`
    per Haupt-Maustaste in das Fenster gezogen -> nach ca. 0,15 s als „Wartet · OK“ in der Liste,
    Titel „1 Datei eingelesen“; Testfenster danach beendet.
  - **NAS erneut v3.83:** Zieldatei `The Only Living Boy in New York (2017).mkv` einzeln,
    ffprobe Exit0 nach **33.031 ms**, 1 neu, Titel 1 Datei / 0 Fehler; keine PTS-Nachabfrage.
    **Mehrfachimport:** Zieldatei + `The Gallerist (2026).mkv` gemeinsam: Zieldatei Exit0 nach
    31.010 ms (keine Nachabfrage), Gallerist Exit0 nach 205 ms (PTS-Nachanalyse Erfolg), beide
    neu, 2 Dateien in der Liste, Titel „2 Dateien eingelesen“, 0 abgewiesen; Gesamt bis
    Importabschluss 32,177 s inkl. Prozessstart.
  - **Nicht abgeschlossen/offen:** Fehlerdatei waehrend laufender Konvertierung praktisch
    hinzufuegen (Code/Guards umgesetzt, praktischer GUI-Test nicht erfolgreich abgeschlossen);
    praktischer Explorer-Drop ueber NAS in v3.83 (NAS-Import per `-dateien` belegt);
    manuelle Abnahme durch den Nutzer. Zeitlimit v3.82 geprueft, fuer v3.83 nicht erneut
    praktisch (gleicher Code/Override).
- **Build v3.83:** `dist\mkv2mp4_v3.83.exe` = `1Ausgabe\mkv2mp4_v3.83.exe`, SHA-256
  `85FB765458927AFA44C16092EB10D0FBDCC99943DB6AA707370060958A809F4F`, Dateiversion 3.83.0.0,
  `mp4fpsmod.exe` daneben.

### v3.82 - MKV-IMPORT-FIX-001: Zuverlässiger Dateiimport, Fehlererkennung, Versions-Titel (2026-12-27)

- **Ausgang:** v3.81 (`7ff91bd`). **Ziel/beanstandete Datei:** `The Only Living Boy in New York (2017).mkv`
  auf der NAS-Freigabe (read-only untersucht, Original unverändert).
- **Messung A01 (ffprobe direkt, alle Aufrufe Exit 0):**
  - Datei erreichbar: 830.956.144 Bytes (792,5 MiB), Metadaten in 45 ms.
  - Inhalt: **eine Videospur** h264, 1328x720, 24/1 fps, Dauer 5286,291667 s, mittlere Bitrate
    1.255.276 bit/s, `time_base=1/90000`; keine Audiospur, keine Kapitel; PTS-Stichprobe 600
    Pakete gültig (Vielfache von 3750 Ticks, kein groberes Raster als 24 fps). **Nicht beschädigt.**
  - Einzelaufrufe der alten v3.81-Kette: Streams/Format 37.591 ms, Kapitel 22.348 ms,
    Zeitkopf 25.820 ms, PTS600 22.103 ms = **107.862 ms Summe** (jeder Einzelaufruf < 60 s,
    deshalb kein Fehler, aber scheinbar „passiert nichts“). Ursache sind die hohen
    Netzwerkantwortzeiten pro neuem ffprobe-Prozess, kein Container-/Codecfehler.
- **Korrektur v3.82:**
  - `AnalysiereVoll`: **eine kombinierte ffprobe-Abfrage** liefert Spuren, Formatdauer, Kapitel
    und PTS-Stichprobe (`packet=stream_index,pts`, gefiltert nach Videospur). `Spur` trägt
    `RFrameRate/AvgFrameRate/TimeBase/Angehaengt`; `ErmittleZeitBefund` arbeitet ohne weitere
    ffprobe-Prozesse auf diesen Rohdaten. Messung kombinierte Abfrage an der Zieldatei:
    60,669 s direkt, 54,474 s im Release-Lauf, 71,718 s im Testlauf (Netzwerkschwankung).
  - **Zeitlimit:** `AnalyseZeitlimitMs` = 180.000 ms nur für die kombinierte Analyseabfrage
    (Sicherheitsreserve über dem Messwert; keine globale Erhöhung). Testoverride per Umgebung
    `MKV2MP4_ANALYSE_TIMEOUT_MS` (nur für Tests, Mindestwert 100 ms). Bei Überschreitung:
    klare Meldung „Analysezeit überschritten …“, Job als Fehler, nie Konvertierung.
  - **Fehlerkategorien** (`AnalysiereFehlertext`): Zeitlimit; nicht erreichbar/nicht lesbar
    (No such file/permission/network/I/O); beschädigt **nur** bei eindeutigen ffprobe-
    Container-/Datenfehlern (Invalid data/EBML/moov/truncating); sonst technischer Analysefehler
    mit ffprobe-Code. Keine unbelegte Beschädigungsbehauptung. `Auswertung`: Analysefehler hat
    Vorrang vor Status „Vorhanden“ bei existierender Zieldatei.
  - **Inkompatible, aber lesbare Dateien:** Hauptvideospur wird auch bei nicht MP4-fähigem Codec
    als lesbar akzeptiert und in der Liste dargestellt; `AuswahlBestaetigt=false`, Tooltip
    „Nicht MP4-kompatibel – Konvertierung gesperrt: …“, Start reiht sie nicht zur Konvertierung
    ein. Leere/keine Hauptvideospur bleibt Fehler „Keine Hauptvideospur …“.
  - **Sichtbare Fehlermeldung:** Importstatus nennt Anzahl und ersten abgewiesenen Pfad mit Grund
    sowie ersten Fehler-Job mit Dateiname und Fehlertext; Protokoll je Pfad. Fehlerisolierung
    pro Datei und sofortige Einzelübernahme aus v3.81 bleiben erhalten.
  - **Titelzeile:** `Texte.FensterTitel()` = `Titel + " – v" + Helfer.ProgrammVersion()` (aus
    Assembly-Version, keine zweite Versionsnummer). Hauptfenster initial und nach jedem
    `StatistikAktualisieren`: `MKV → MP4 Converter – v3.82` (mit bisherigem Zähleranhang).
    Übrige Oberfläche unverändert.
- **Tests v3.82 (Testbuild + Release):**
  - Release `dist\mkv2mp4_v3.82.exe`, Testfall Zieldatei einzeln per `-dateien`: Exit0,
    54.474 ms, 16.806 Bytes Stdout, `Uebernommen (neu=1)`, Liste: Datei 792,5 MB,
    Status „Wartet · OK“, Fehler 0. Screenshot: `1Ausgabe\MKV-IMPORT-FIX-001-v3.82.png`
    (Titelzeile `MKV → MP4 Converter – v3.82 — 1 Datei eingelesen - 0 MP4-Dateien umgewandelt`).
  - Testbuild v3.81→v3.82 Zieldatei einzeln: 71.718 ms, Exit0, neu1.
  - Zeitlimit-Test (Override 100 ms, Zieldatei): ffprobe Exit -1 nach 123 ms, Meldung
    „Zeitlimit 100 ms überschritten - Prozess beendet.“ → Kategorie Analysezeit, Job als Fehler
    aufgenommen, nicht konvertierbar.
  - Beschädigte lokale `kaputt.mkv` (Text statt Matroska): ffprobe Exit1 nach 32–46 ms,
    „EBML header parsing failed … Invalid data found“ → Kategorie beschädigt, Fehler-Job mit
    Grund, Liste zeigt „Fehler“, Fehlerzähler1.
  - Nicht erreichbare Datei (`fehlt.mkv`, lokaler Pfad): sofort abgewiesen „nicht erreichbar“,
    Status/Protokoll, 0 neue Jobs. `notiz.txt`: abgewiesen Endung.
  - Automatisierte Regression `tests\ImportRegression.ps1` gegen Release: **4/4 PASS**
    (gültige MKV inkl. Titelversion, beschädigte MKV, nicht erreichbar, nicht unterstützt),
    ExitCode 0.
  - Release mit Zieldatei **gemeinsam mit `The Gallerist (2026).mkv`** (`-dateien "Ziel;Gallerist"`):
    Zieldatei Exit0 nach 44.446 ms, Gallerist Exit0 nach 178 ms, beide neu, Import
    „2 abgelegt, 2 neu, 0 abgewiesen“, 0 Fehler.
  - **Offen/nicht für v3.82 wiederholt:** praktischer Explorer-Drag & Drop mit der Hand
    (v3.81 getestet; OnDrop/DateienHinzufuegen unverändert, v3.82 per `-dateien`),
    Fehlerdatei während laufender Konvertierung, Fehler bei bereits vorhandener MP4-Zieldatei
    praktisch, manuelle Abnahme durch den Nutzer.
- **Build v3.82:** `dist\mkv2mp4_v3.82.exe` = `1Ausgabe\mkv2mp4_v3.82.exe`, SHA-256
  `F1D1909D6D4D199707C52D9A7DC8E7F020152F85A1F3428B26271961D2CE5F78`, Dateiversion 3.82.0.0,
  `mp4fpsmod.exe` daneben. Testbuild `dist\test\mkv2mp4_v3.82_test.exe`, SHA-256
  `1A634F12DA423EB2D2259F6B70DDC5E3A0D76C7757E3EF390D1C8F08C1A983E6`.

### v3.81 - MKV-DND-FIX-001: Zuverlässiges Drag & Drop (2026-12-27)

- **Ausgang:** v3.78 (`255f9e3`). Die uncommitteten Zwischenbauten v3.79/v3.80 (Topmost-Experimente)
  sind verworfen; v3.81 enthält **keine** Topmost-Manipulation. Ein Diff-Backup der uncommitteten
  v3.80 lag unter `%TEMP%\mkv2mp4_v380_uncommitted_backup.patch` (temporär, nicht im Repo).
- **Diagnose `-dndlog`:** optionales Sofortprotokoll `log\dnd_diagnose.log` neben der EXE
  (`DndDiagnose`), protokolliert DragOver/OnDrop/Pfade/Arbeit/Übernahme mit Zeitstempeln. Ohne
  `-dndlog` keine Datei. Keine Registry-/Zonen-/Sicherheitsänderungen.
- **Befunde (Testbuild v3.81, echte Explorer-Drops per SendInput, Maus linkshändig → primäre
  Zieh-Taste rechts):**
  - Lokal 1 Datei: 1 Pfad angenommen, 1 neu, Zeit ca. 0,2 s nach Drop.
  - Lokal 3 markierte Dateien: 3 Pfade angenommen, 3 neu, sofort einzeln in der Liste; nach
    ca. 2,6 s Gesamtstand 4.
  - Mischung 3 (`kaputt.mkv`, `lokal_drei.mkv`, `notiz.txt`): 2 neu (`kaputt.mkv` als Fehler-Job
    mit Grund, `lokal_drei.mkv` gültig), 1 abgewiesen (`notiz.txt`, nicht unterstützte Endung),
    Status/Protokoll melden die Abweisung; keine stillen Verluste.
  - Wiederholungs-Drop derselben 3: 0 neu, 1 aktualisiert (Fehler-Job erneut analysiert),
    1 bereits vorhanden, 1 abgewiesen; Liste bleibt bei 6.
  - NAS `\\NAS\NAS-Share\VU_avi`, 3 markiert (`The Gallerist (2026).mkv`,
    `The Only Living Boy in New York (2017).mkv`, `Gregs Tagebuch … (2026).mkv`): OnDrop erhielt
    alle 3 UNC-Pfade; `The Gallerist` war nach ca. 1,2 s in der Liste, die weitere Analyse des
    zweiten großen NAS-Files zog sich (ffprobe-Prozesse mit langen Wartezeiten). Der Testprozess
    wurde vor Abschluss vom Nutzer geschlossen; **NASTest mit genau 2 Dateien, 10 Dateien und
    mehrere Drops hintereinander sind für v3.81 offen**. Für v3.78 war ein automatisierter
    Mehrfach-Drop derselben zwei NAS-Dateien erfolgreich (2 Dateien eingelesen).
  - **Windows-Sicherheitsdialog:** Bei einem Drag vom UNC-Pfad (3 Dateien inkl. `Gregs Tagebuch …`)
    zeigte der Explorer (pid 22456, „Windows-Sicherheit“) die Attachment-Manager-Warnung
    „Durch diese Dateien entstehen möglicherweise Risiken …“. Das ist eine Windows-Abfrage der
    Sicherheitszone für UNC-IP-Pfade, keine App-Eigenheit; keine automatische Bestätigung, keine
    Umgehung eingebaut. Ob sie bei den zwei Dateien des Nutzers erscheint, ist nicht abschließend
    geklärt.
  - Frühere Deutungen (maximierter Explorer, Dauer-Topmost, „muss ins Textfeld“) waren nicht
    tragfähig und sind verworfen.
- **Code v3.81:**
  - `OnDragOver`: nur Format-/Effektprüfung (`GetDataPresent(FileDrop)` → Copy), kein `GetData`
    und keine Dateisystemzugriffe pro DragOver.
  - `OnDrop`: `GetData` in try/catch; leere/ungültige Daten sichtbar melden; sofort Protokoll
    „Drag & Drop angenommen: n Pfad(e)“ und Status „n Datei(en)/Ordner werden geprüft …“; Übergabe
    an `DateienHinzufuegen` (Hintergrund).
  - `DateienHinzufuegenArbeit`: klassifiziert jeden Pfad (Ordner/Datei/nicht erreichbar/nicht
    unterstützt), analysiert jede gültige Datei einzeln mit try/catch, übernimmt sie sofort nach
    der Analyse per UI-Dispatcher in die Liste (`HinzugefuegtUebernehmen` einzeln, ohne Einzel-
    Status/Dialog), sammelt Zähler und zeigt am Ende einmal `ImportAbschluss` (Status mit neu,
    aktualisiert, bereits vorhanden, abgewiesen; Protokoll je Abweisung; ein einmaliger
    Bug-Hinweis-Dialog). Netzwerk/ffprobe bleiben außerhalb des UI-Threads; `_einleseId`,
    `_scanCts`, Analyse-Cache, Quellenschutz und Abbruch unverändert erhalten.
- **Build v3.81:** `dist\mkv2mp4_v3.81.exe` = `1Ausgabe\mkv2mp4_v3.81.exe`, SHA-256
  `ACDA19A1464BC2B64EB1A0C420B8DDF25F1EEDAB85BD09C1D969CCB987CC585C`, `mp4fpsmod.exe` daneben.
  Testbuild `dist\test\mkv2mp4_v3.81_test.exe` (SHA-256 `C91FFE529B5432B5A371E20C1028A2115FE9C2942014A3EFDA8BCB311C21AFCA`).
- **Offen:** Manuelle Abnahme durch den Nutzer; vollständige NAS-Matrix (2, 10, gemischt, mehrere
  Drops, nach Abbruch, verschiedene Fensterbereiche) für v3.81; Klärung/Umfang des Windows-
  Sicherheitsdialogs bei UNC-Drops. Kein Erfolg behauptet für nicht geprüfte Szenarien.

### v3.74 - 23,9-Hz-Bug: Erkennung, Hinweis, Korrektur per mp4fpsmod; MP4 als Quelle (Auftrag 2026-12-26)

**Anlass:** Spaceballs (1987).mp4 (Kodi/Fire-TV-Cube; Testdatei = lokale Kopie, identisch mit der
NAS-Datei): 23,976 fps Inhalt, aber PTS im 30-fps-Raster (33,3/66,7 ms);
`r_frame_rate=30/1`, `avg_frame_rate=1384060/57727`. Kodi liest 30,000 fps, kein Whitelist-Modus
(23,976/24,00) → Rückfall auf 60 Hz → Ruckeln. Vorgabe: Reparatur **ohne Neukodierung**; bei Erfolg
in mkv2mp4 integrieren.

**Reparaturweg (getestet am 5-Minuten-Abschnitt, nicht am ganzen Film):**
- `mp4fpsmod` v0.29 x64 (GitHub nu774/mp4fpsmod, Release-Asset `mp4fpsmod_0.29.zip`), in
  `tools\mp4fpsmod.exe` abgelegt (+ `mp4fpsmod_COPYING.txt`, `mp4fpsmod_README.txt`).
- Aufruf: `mp4fpsmod -r 0:<p>/<q> [-d <delayMs>] -o <ziel> <quelle>` – **ohne `-c`**.
- **`-c` (DTS-Kompression) verworfen:** Ergebnis `r=24000/1001`, aber `avg=17452800/727727`
  (23,9826), Dauer 303,2196 s; mit `-d` sogar `r_frame_rate=48000/1001`. Ohne `-c`: r = avg =
  24000/1001, PTS- **und** DTS-Schritte exakt 1001, Dauer 7272×1001/24000 = 303,303 s.
- **A/V-Versatz:** mp4fpsmod setzt Video auf 0 und ignoriert Edit-Listen. Original-Relation
  (Video beginnt 0,1 s nach Audio) wird über `-d` = (Audio-Start − Video-Start) erhalten:
  Original −100 ms, 5-Min-Abschnitt −107 ms (Audio-PTS danach −5136 in 1/48000 = −0,107 s).
  `-d` positiv wäre die falsche Richtung (Audio nach Video).
- **Testdatei 5-Min-Abschnitt** (`%TEMP%\mkv2mp4_fix\abschnitt\Spaceballs_5min.mp4`,
  Stream Copy ab Minute 10, 7272 Frames, 54,3 MB):
  - vorher: r=30/1, avg=8080/337, TB 1/90000, PTS-Schritte 3000/6000, Video-Start 0,106667 s,
    VHash `f84865ae948b61b…`, AHash `4184e6e6c1970a4…`.
  - nachher (`-r 0:24000/1001 -d -107`, ohne -c): r=avg=24000/1001, TB 1/24000, 7272 eindeutige
    PTS, PTS/DTS-Schritte 1001 (7271×), DTS monoton, DTS ≤ PTS, Dauer 303,303 s; VHash/AHash
    identisch; Anzeigereihenfolge (framemd5 nach PTS) 0 Abweichungen.
  - Laufzeit 1,7 s für 54 MB (ohne -c; Ausgabe 54.375.020 Bytes).

**Umsetzung in `src/WpfMain.cs` + `build.ps1`:**
- Quellen `.mkv` **und** `.mp4` (Filter, Auswahl, Drag & Drop, Ordnerrekursion). MP4-Quellen nur
  bei erkanntem Rasterfehler; Ziel `<Name>_korrigiert.mp4` (nie in-place); unauffällige MP4 → kein
  Job. MKV-Ziel unverändert `<Name>.mp4`.
- `ErmittleZeitBefund` (Header + 600-PTS-Stichprobe; Feinraster ≥ 10 % Häufigkeit; avg nahe
  üblicher Rate, nächstgelegene innerhalb 1 %; Raster/avg ≥ 1,05; ≥ 98 % Vielfache des Feinrasters;
  genau eine Hauptvideospur). Befund im Analyse-Cache/`AnalyseLauf`.
- Hinweis nach Einlesen: Statuszeile mit Namen (bis 3), Zähler „· n mit 23,9-Hz-Bug“, Tooltip,
  Protokoll je Datei.
- Korrektur: `LaufeMp4FpsMod` (Prozess, Abbruch, stdout/stderr asynchron) + `AudioVersatzMs`
  (ffprobe `stream=start_time`). MP4-Quelle direkt; MKV-Quelle: ffmpeg-Remux in temporäre
  `…part.roh.mp4` (ohne faststart), dann mp4fpsmod, Zwischendatei löschen. „Zeitstempel korrigiert“
  im Protokoll. `mp4fpsmod.exe` wird über `Helfer.FindTool` gesucht (EXE-Ordner, PATH).
- `build.ps1` kopiert `tools\mp4fpsmod.exe` nach `dist\` (bzw. `dist\test\`), ohne `-Test` auch
  nach `1Ausgabe\`. Version 3.74.

**Integrationstests (Testbuild 3.74, `it1`–`it3` unter `%TEMP%\mkv2mp4_fix`):**
- **it1** MP4-Quelle (5-Min-Abschnitt) → `Spaceballs_5min_korrigiert.mp4`: erkannt (Log
  `mkv2mp4_2026-12-26_17-43-35.log`), Ziel r=avg=24000/1001, TB 1/24000, 7272 PTS, Schritte 1001,
  DTS monoton/≤ PTS, VHash/AHash identisch, Anzeigereihenfolge identisch; Start Video 0, Audio
  −5136/48000 (Offset erhalten).
- **it2** MKV-Quelle (5-Min-Abschnitt als MKV, r=avg=8080/337, TB 1/1000) → `Spaceballs_5min.mp4`:
  erkannt, ffmpeg-Remux + mp4fpsmod (Log `…_17-43-40.log`), Ziel r=avg=24000/1001, 7272 PTS,
  Schritte 1001, DTS monoton/≤ PTS, Hashes identisch, Anzeigereihenfolge identisch.
- **it3** kleine Tests: `b_raster2.mp4` (12 s, B-Frames, PTS 3000/6000) → `b_raster2_korrigiert.mp4`
  r=avg=24000/1001, 1001-Schritte, Hashes/Reihenfolge identisch; `normal.mkv` → `normal.mp4` ohne
  Befund/Korrektur (TB 1/16000, Raster wie Quelle); `gut.mp4` (unauffällig) ignoriert (Log
  `…_17-43-44.log`: 2 Dateien eingelesen).
- **Release-Build:** `dist\mkv2mp4_v3.74.exe` und `1Ausgabe\mkv2mp4_v3.74.exe`, SHA-256
  `8D01A8A5B585D77FD2D59A7A18060D83107E041FA4D9B12CE66D4624C521D81F`; `mp4fpsmod.exe` liegt jeweils
  daneben. Der ganze 1,1-GB-Film wurde nicht durch die App gejagt (Vorgabe: nur 5-Minuten-Abschnitt).

**Grenzen / offen:** Test nur am 5-Minuten-Abschnitt, nicht am ganzen Film und nicht in Kodi
(Display-Modus 23,976 Hz) geprüft. `mp4fpsmod` verändert bei kleinen Clips die Audio-Dauer leicht
(12,000 → 12,032 s; Audio-Hash/Pakete gleich); beim 5-Min-Abschnitt blieb die Audio-Dauer gleich.
Mehr als eine Hauptvideospur oder mehrere Audio-/Untertitelspuren mit mp4fpsmod nicht getestet
(nur Spaceballs-Struktur: 1 Video + 1 Audio). Erkennung nur Stichprobe (600 Pakete). mp4fpsmod
v0.29 ist 64-Bit (Windows x64); mkv2mp4 selbst bleibt AnyCPU/32-Bit-fähig, benötigt für die
Korrektur aber ein 64-Bit-Windows. Kein GitHub-Release ohne Freigabe.

### v3.76 — Fortschrittsanzeige bei der Zeitstempel-Korrektur (Nutzervorgabe 2026-12-26)

- `LaufeMp4FpsMod` liest **stderr** von mp4fpsmod zeilenweise und wertet „Writing chunk i/N“ aus
  (Lesephase 2 %, Schreibphase 98 % des mp4fpsmod-Anteils); Abbruchprüfung pro Zeile; Fortschritt
  über `MeldeFortschritt` (setzt `j.Prozent`, `StatistikAktualisieren`). Erste Fassung v3.75 las
  stdout – dort kommt nichts an (gemessen: stdout 0 Zeilen, stderr 579 Zeilen bei 12-s-Datei;
  UIA-Test v3.75 zeigte nur 0 % → 50 %). v3.75 war nur Testbuild, Release ist 3.76.
- Aufteilung: MP4-Quelle 0–50 % mp4fpsmod; MKV mit Korrektur ffmpeg 0–25 % (`StarteFfmpeg`-
  Parameter `fortschrittMax`), mp4fpsmod 25–50 %; MKV ohne Korrektur ffmpeg 0–50 %; danach
  Paketprüfung 50–100 % wie bisher. Bei Exitcode 0 wird der Bereichsendwert gemeldet.
- Fehlerdiagnose: Statuszeilen von mp4fpsmod („Reading…“, „Done reading“, „Operation completed…“)
  werden nicht als Fehler übernommen; nur echte Fehlerzeilen landen in `stderr`.
- Beleg: UIA-Test v3.76 (LblProzent, Testbuild, 5-Min-Abschnitt it1p) zeigte 0 → 12 → 23 → 32 →
  40 → 47 → 50 → 70 % → Reset (Log `dist\test\log\mkv2mp4_2026-12-26_17-51-53.log`). Release 3.76:
  `dist\mkv2mp4_v3.76.exe` = `1Ausgabe\mkv2mp4_v3.76.exe`, SHA-256
  `00B2E3DE52BBDA4C0BA9E6AC4324FBF98219479380E2D5715F5F4A93A5383DB2`, `mp4fpsmod.exe` daneben;
  Release-Test it1r2: r=avg=24000/1001, TB 1/24000, Dauer 303,303 (Log
  `dist\log\mkv2mp4_2026-12-26_17-52-27.log`).

### v3.78 — Hinweis-Dialog nach dem Einlesen + Statusspalte OK / 23,9-Hz-Bug (Nutzervorgabe 2026-12-26)

- **`BugHinweisDialog`** (in `EinlesenUebernehmen` und `HinzugefuegtUebernehmen`): nach dem Einlesen
  erscheint vor jeder weiteren Handlung ein modaler Dialog (MeldungDialog Modus 2, OK) „23,9-Hz-Bug
  erkannt“ mit Liste der betroffenen Dateien (bis 15 Namen + „… und n weitere“), „In Ordnung (kein
  Bug): m Datei(en)“ und Hinweis auf Korrektur ohne Neukodierung (Stream Copy). Auch bei
  `-autostart` blockiert der Dialog bis OK. Protokoll: „Hinweis angezeigt: n Datei(en) mit
  23,9-Hz-Bug, m in Ordnung“.
- **Statusspalte je Datei:** `Job.StatusText` hängt bei jedem Job mit Spuren (Analyse ok) „ · OK“
  an, bei erkanntem Rasterfehler „ · 23,9-Hz-Bug“ (z. B. „Bereit · OK“, „Bereit · 23,9-Hz-Bug“).
  Im Dialog zählen Jobs ohne Befund (`Befund == null`, `Spuren != null`) als „In Ordnung (kein
  Bug): m Datei(en)“. Texte `BugKurz`, `OkKurz`, `BugDialogTitel`, `BugDialogText` DE/EN. Erste
  Fassung v3.77 zeigte „In Ordnung“ nicht (Befund-null ausgeschlossen) – korrigiert in v3.78.
- Testergebnis v3.77/v3.78: Dialog „23,9-Hz-Bug erkannt“ mit Text und OK gelesen (UIA/cua);
  it1e (5-Min-Abschnitt): OK geklickt, Lauf lief, Ziel r=avg=24000/1001, TB 1/24000, Dauer 303,303 s.
  it3e (v3.78: b_raster2.mp4 + normal.mkv + gut.mp4): Dialog nennt „b_raster2.mp4“ und „In Ordnung
  (kein Bug): 1 Datei(en).“ (normal.mkv; gut.mp4 ohne Job); nach OK: b_raster2_korrigiert.mp4
  r=avg=24000/1001, TB 1/24000, Dauer 12,008 s; normal.mp4 erzeugt. Release 3.78:
  `dist\mkv2mp4_v3.78.exe` = `1Ausgabe\mkv2mp4_v3.78.exe`,
  SHA-256 `C1609E26CE9131ECA51E11A6844C9C2DD6562DCBD321A85156ECFB01A97B5142`, `mp4fpsmod.exe` daneben.

### v3.03 — behobene Befunde

1. `.gitignore`: `dist/` komplett ignoriert; `dist` aus dem Index entfernt; EXE am Release.
2. Gesamtfortschritt: Prozent-Update ruft `StatistikAktualisieren()` über den Dispatcher.
3. Start nach Abbruch/Fehler: alle offenen Jobs werden eingereiht, Zieldatei vorher gelöscht.
4. Untertitel: per ffprobe gezählt, „Fertig (ohne UT)" + Statuszeile; kein stilles Verwerfen.
5. Pause-Text: „Pausiert – laufende Dateien laufen zu Ende".
6. Kopfzeile „MP4 – Zieldateien (n)"; `j.Status = j.Status` durch `StatusAuffrischen()` ersetzt.

### v3.04 — Zweisprachigkeit

- Klasse `Texte` mit allen sichtbaren Texten als DE/EN-Paare; XAML-Platzhalter `$…$` werden in
  `XamlBauen()` ersetzt.
- Sprache: `CurrentUICulture` (deutsch → Deutsch, sonst Englisch), Übersteuerung `-sprache de|en`.
- Zahlenformat der Größen folgt der Sprache (13,2 MB / 13.2 MB).
- `README.md`, `HANDOVER.md`, `AGENT_STATUS.md` zweisprachig; Release-Titel nur `v<version>`.

### v3.05 — Logo

- Kopfzeile: Titel links, Logo (`src\logo.png`, 36×36) rechts; als Ressource eingebettet
  (`/resource:src\logo.png,Mkv2Mp4.logo.png`, geladen in `LogoLaden()`).
- EXE-Icon: `src\app.ico` (16–256 px) aus `1Bilder\MKV zu MP4 Konverter-Icon.png` über
  `tools\make-icon.ps1`, per `/win32icon` eingebettet.
- `build.ps1` kopiert jede Version zusätzlich nach `1Ausgabe\` (Release-Ablage).

### v3.06 — Fehlergrund und weitere Videospuren

- Fehler zeigen ihren Grund: sofort in der Statuszeile, dauerhaft als Tooltip an der Statuszelle
  (`Hinweis` am `Job`).
- Zweite und weitere Videospuren werden gezählt (`PruefeKompatibel` → `out weitereVideo`) und als
  „Fertig (1. Video)" plus Statuszeilen-Hinweis gemeldet, statt still verworfen.
- Abschluss nennt Sammelzahlen und den ersten Fehler mit Grund.

### v3.07 — Duplikat-Sanierung veröffentlicht

- Acht produktive Befunde aus MKV-MP4-DUP-001 behoben: `Helfer.Werte`, `Probe`,
  `SetzeStatus`, `Knoepfe(LaufZustand)`, `MaxSlots`, `Zaehlen`, `Helfer.Klemme/Prozent`,
  Entfernen von `Texte.UtHinweis`.
- jscpd (gleiche Einstellungen): Produktivcode 0 Klone / 0 Zeilen; gesamt 14 Klone (6,07 %),
  Rest ausschließlich in `legacy/` (unverändert).
- EXE `mkv2mp4_v3.07.exe`, 596.992 B, SHA-256
  `1CDBF746A802E0E40D0F41F1521363128CD5E3703986802D7CBD242E47761098`.

### v3.08 / v3.09 / v3.10 / v3.11 — Netzwerk, Drag und Drop, Ablage, Liste (unveröffentlicht)
- Drag und Drop: Ordner oder Datei irgendwo ins Fenster ziehen (Preview-Events am Fenster, damit
  auch die Quellzeile kein Verbotsschild zeigt); Drop setzt die Quelle und liest sofort ein.
- Unterordner im Quellbaum: MP4 entsteht neben jeder MKV, kein `MP4`-Unterordner mehr.
- Zielordner ist optional; wenn gesetzt, liegen alle MP4 flach darin (kein Spiegeln der Struktur).
- Zähler in Titelleiste und Kopfzeile (mittig): „x MKV-Dateien eingelesen - y MP4-Dateien
  umgewandelt"; wird bei jedem Statistik-Update fortgeschrieben.
- Einlesen überspringt unzugängliche Unterordner (NAS) und nennt die Anzahl in der Statuszeile.
- Fertige Dateien verschwinden aus der Liste (Zähler und Abschluss bleiben korrekt); Fehler
  bleiben sichtbar.
- Nach dem Remux steht die Anzeige auf 100 %, Status „Prüfung: <Datei>"; auf Netzwerkzielen
  entfällt der `+faststart`-Umschreibedurchlauf (Ursache für „ewig 99 %").
- Belege: UNC-Quelle `<NAS-Quelle>` eingelesen und konvertiert;
  Testbaum mit Unterordner → MP4 neben MKV, kein `MP4`-Ordner; Ziel gesetzt → flach; Titel und
  Zähler per UI Automation gelesen; Lauf mit 3 Dateien (2 fertig, 1 DTS-Fehler) → Liste 1 Zeile,
  Zähler „3 eingelesen - 2 umgewandelt", Abschluss „2 von 3"; Lauf mit 1 Datei → Liste 0 Zeilen.
- Befund beim NAS-Lauf: kein Hänger, sondern SMB-I/O — Titel stieg von 3 auf 4 MP4 in 30 s.
- v3.11: Vorhandene MP4 stehen auf 0 % (Status „Vorhanden", nicht 100 %); beim Start fragt ein
  Dialog „… bereits als MP4 vorhanden. Sollen sie überschrieben werden?" (Ja/Nein/Abbrechen);
  CLI-Entscheidung mit `-ueberschreiben` bzw. `-behalten`. Belege: Lauf 1 erzeugt 2 MP4
  (2 umgewandelt, Liste 0); Lauf 2 mit `-behalten` → „2 Datei(en) sind bereits als MP4 vorhanden
  - nichts zu tun", 0 umgewandelt; Lauf 3 mit `-ueberschreiben` → 2 umgewandelt, MP4 mit neuer
  Zeit (12:47:03), Liste 0.

### v3.12 — vollständige Spurübernahme und Spurauswahl (FIX-003)

- Alle Videospuren, alle Tonspuren und MP4-fähige Untertitel (mov_text/tx3g) werden übernommen;
  Sprach-/Titel-/Default-Kennzeichnungen, Kapitel und Metadaten bleiben erhalten.
- Spurauswahldialog (WPF) mit Auswahl, Spur, Sprache, Codec, Details (Auflösung/FPS, Kanäle) und
  Kompatibilitätsgrund; inkompatible Spuren rot und nicht wählbar; Hinweis, dass Audio/Untertitel
  für die ganze Datei gelten; Bestätigung vor Verlust; Buttons im Hauptfenster-Stil (gemeinsames
  `XamlStil.Btn`).
- „Spuren auswählen …" im Hauptfenster; Dialoge laufen seriell vor dem Start (keine Überlappung).
- Fortschritt: 100 % erst nach bestandener Prüfung, während der Prüfung 99 % + „Prüfung: …".
- Belege: 2 Videos + 3 Tonspuren (ger/eng/fre) + 2 Untertitel + 2 Kapitel + Titel → MP4 mit 2
  Videos, 3 Tonspuren, Default auf `eng` erhalten, Kapitel und Titel erhalten, Untertitel gemeldet;
  MD5 aller fünf Elementarströme Quelle = Ziel; Videopakete 240 → 240 je Spur.
- Audit: Produktivcode 0 Klone (jscpd, gleiche Einstellungen).

### v3.12 — Abschlussprüfung FIX-004

- GUI-Tests per UI-Automation (freigegeben): Spur abwählen, Verlustbestätigung „Nein" (Dialog
  bleibt offen) und „Ja" (Konvertierung mit abgewählter Spur), Dialog „Abbrechen" (Datei bleibt
  in der Liste, keine MP4).
- Gefundene und behobene Fehler: `ShowDialog() == true` galt bei `Close()` nie als bestätigt
  (Dialog wirkte nicht); Dauerprüfung schlug bei bewusst verworfenen, längeren Spuren fehl
  (jetzt nur ohne verworfene Spuren); Dialog bestätigte ohne laufenden Prozess keine Konvertierung.
- Codec-Tests mit ffmpeg 9.1: AC3, E-AC3 und **DTS** lassen sich per Stream Copy in MP4 schreiben
  (MD5 identisch), DTS war zuvor fälschlich gesperrt und ist jetzt erlaubt. TrueHD nur mit
  `-strict -2` (experimentell) → bleibt gesperrt. DTS-HD lässt sich mit dem vorhandenen Encoder
  nicht erzeugen (kein Profil), ist aber als `dts` abgedeckt.
- Standardspuren: Quelle mit Default auf Englisch → Ziel behält Englisch; Quelle ohne Default →
  MP4 setzt die erste Spur (technische Grenze, dokumentiert).
- Parallelität: Datei mit Untertiteln bleibt „Auswahl", kompatible Dateien (inkl. DTS) laufen
  weiter (2 von 3 umgewandelt, 1 Zeile wartet).
- Audit: Produktivcode 0 Klone.

### v3.12 — Abschluss-QS FIX-005

- Prüfung je ausgewählter Spur: Videopakete **und** Tonpakete einzeln (Quelle = Ziel), Dauer je
  Spur wenn der Container sie liefert, sonst Containerdauer nur ohne verworfene Spuren.
- Negativtest: ffmpeg-Attrappe liefert eine 6-s-MP4 statt 10 s → App meldet „Dauer weicht ab:
  10,023 → 6,014" bzw. bei verworfenen Untertiteln „Pakete weichen ab (Video 1): 240 → 144",
  Zieldatei wird gelöscht.
- GUI: Video 2 abgewählt (Verlusttext vollständig ausgelesen, „Nein" → Dialog bleibt, „Ja" →
  MP4 mit 1 Video/3 Tonspuren); beide Videos abgewählt → „Mindestens eine Videospur muss
  ausgewählt bleiben.", Dialog bleibt offen.
- Verlusttext (Wortlaut): „Folgende Inhalte entfallen: Video 2 (abgewählt), Untertitel 1/2
  (Codec subrip passt nicht in MP4 …) – Trotzdem fortfahren?"
- DTS-HD: mit dem vorhandenen Encoder nicht erzeugbar → **ungeprüft** (Codec ist `dts`, durch
  DTS-Test abgedeckt).
- Audit: Produktivcode 0 Klone; Test-Build 618,5 KB, SHA-256
  `7152B0A7664BD29D44088175A9B8725F93F9BAC8A22EC9AD23941BBE6FFC8C2E`.

### v3.13 — Ziel bei Drag und Drop

- Beim Ziehen eines Ordners/einer Datei wird das Ziel-Feld auf den Quellordner gesetzt.
- Ablage: `<Ziel>\<relativer Pfad der MKV>`; bei Ziel = Quelle liegt die MP4 neben der MKV,
  Unterordner bleiben erhalten (kein `MP4`-Unterordner).
- Test mit Ziel = Quelle und Unterordner: `a.mp4` neben `a.mkv`, `staffel2\b.mp4` neben
  `staffel2\b.mkv`; Ziel-Feld per UI Automation als Pfad gelesen.

### v3.14 — Start reagierte nicht bei timed_id3-Datenströmen

- Ursache: TV-Aufnahmen enthalten oft eine `data`-Spur (`timed_id3`). Sie wurde als inkompatibel
  gewertet, alle Dateien warteten auf den Spurauswahldialog, „Start" tat nichts.
- Datenströme sind jetzt „ignorierbar": kein Dialogblocker, Hinweis in der Statuszeile
  („N Datenstrom/Datenströme nicht übernommen"), im Dialog weiterhin sichtbar.
- `-quelle` (und ein auf die EXE gezogener Ordner) liest beim Start sofort ein und setzt das Ziel.
- Beleg: `<lokaler Ordner>\mkv2mp4` (4 Quellfolgen mit timed_id3) → „4 MKV-Datei(en)
  eingelesen", Ziel gesetzt, Wartend 4, keine Auswahlblockade.

### v3.15 — Windows-Dateiauswahl (UI-006)

- „Durchsuchen …" (Quelle) öffnet `OpenFileDialog` im Explorer-Stil, Filter MKV, Mehrfachauswahl;
  Abbrechen ändert nichts.
- Auswahl wird **hinzugefügt**, nicht ersetzt; Duplikate werden übersprungen.
- Zuletzt verwendeter Ordner in `%APPDATA%\mkv2mp4\lastdir.txt`, beim Öffnen vorausgewählt.
- Belege: einzeln 1, drei 3, Duplikate 2 Dateien; Start danach 3/3 konvertiert; Dialog-Screenshots
  (Standardordner und gespeicherter Ordner `!rar\mkv2mp4`).
- Offen: Speichern des Ordners nach einer echten Auswahl (Klick) nicht automatisiert geprüft;
  Strg-/Shift-Mehrfachauswahl im Dialog nicht durchgeklickt (Dialogfunktion des Systems).

### v3.16 — Netzwerk-Stillstand bei der Prüfung

- Ursache: Die Paketprüfung startete je Spur einen eigenen ffprobe-Lauf über Quelle und Ziel.
  Auf `Z:` (Netzlaufwerk) wurden die Dateien dadurch mehrfach komplett durchs Netz gelesen —
  die Anzeige blieb bei 99 % „stehen".
- Jetzt ein ffprobe-Durchlauf je Datei für alle Spuren (`AllePakete`); bei 2 Spuren 2 statt 4
  vollständige Lesevorgänge.
- Neuer Zeilenstatus „Prüfung" (blau), damit die Phase sichtbar ist.
- Belege: 3 Dateien 3/3; Negativtest weiterhin „Pakete weichen ab (Video 1): 240 → 144".

### v3.17 — Abbruch setzt vollständig zurück (FIX-007) + Dialogstil

- Abbruch beendet ffmpeg **und** ffprobe (`Helfer.Prozesse`), wartet auf deren Ende, entfernt nur
  angefangene Zieldateien und baut die Liste aus `_alleJobs` neu auf (auch bereits ausgeblendete).
- Alle Fortschritte/Zähler auf 0; Status „Bereit"/„Vorhanden"; `_laufId` entwertet verspätete
  Meldungen des alten Laufs.
- Überschreib-/Verlust-/Hinweis-Dialoge als `MeldungDialog` im Hauptfenster-Stil (XamlStil.Btn).
- Belege: Abbruch bei 72 % (3 parallel) → alle Zähler 0, 0 %, 0 Prozesse, keine MP4; 5 s später
  unverändert; Abbruch während Prüfung (99 %) → MP4 (3,44 GB) erhalten, Zähler 0; Abbruch pausiert
  → 0; nach 2 fertigen Dateien → 2 MP4 erhalten, dritte unvollständige gelöscht; 3 Start-Abbruch-
  Zyklen jeweils 0; 2. Start → 3/3, 100 %.
- Audit: Produktivcode 0 Klone.
- Offen: Drag und Drop muss der Nutzer praktisch ziehen (keine Maus-Automation durch den Agenten).

### v3.18 — Abbruchsicherheit und echter Fortschritt (FIX-008)

- Fortschritt je Datei: 0–90 % Remux; während der Paketprüfung animierte Aktivitätsanzeige
  (`IsIndeterminate`) mit Status „Prüfung"; 100 % und Fertig im selben Schritt.
- Abbruch entfernt jetzt auch bei Status „Prüfung" die ungeprüfte MP4; fertige und nicht
  überschriebene Dateien bleiben unberührt; Löschfehler werden gemeldet
  („N Datei(en) konnten nicht gelöscht werden (z. B. …)").
- Fremde ffmpeg/ffprobe-Prozesse werden nicht beendet (nur die eigenen aus `Helfer.Prozesse`/
  `_prozesse`).
- Messungen: lokal 3,44 GB — Remux bis 90 % in 5,1 s, Prüfung 7,8 s, 100 %+Fertig im selben
  Messpunkt (40-ms-Poll). NAS 658 MB — Remux 44,3 s, Prüfung 23,6 s, MKV unverändert.
- Belege: Abbruch bei 35 % → 0/0/0/0, MP4 entfernt; Abbruch bei 90 % (Prüfung) → MP4 entfernt,
  Zähler 0; Löschfehler (ReadOnly) → Meldung, Datei bleibt; fremder ffmpeg lief nach Abbruch
  weiter; Überschreiben bestätigt + Abbruch → Datei weg (akzeptiert); Regression 3/3.
- Audit: Produktivcode 0 Klone.

### v3.19 — durchgehender Fortschritt inklusive Prüfung (FIX-009)

- Fortschritt je Datei: 0–50 % Remux aus `out_time_us` **und** `total_size` (Maximum beider
  Anteile; deckt das Nachschreiben gepufferter Daten auf SMB ab), 50–70 % Quellprüfung,
  70–100 % Zielprüfung. Beide Prüfungen lesen die Pakete als Strom (`-show_packets`, `pos`) und
  melden den echten Anteil über die Dateiposition; Pakete werden gezählt, nicht gesammelt.
- Nur noch **zwei** ffprobe-Kopfabfragen je Datei (`DateiInfo`: Index, Typ, Codec, Dauer plus
  Containerdauer) statt sechs Einzelabfragen; Prüfumfang unverändert (Dauer, Spurzahl, Codecs,
  Paketanzahl je ausgewählter Spur). `Unbestimmt` nur noch für die kurze Kopfabfrage.
- Fortschritt monoton (`MeldeFortschritt`), Gesamtwert im selben Takt; 100 % und Fertig im
  selben Schritt (gemessen: 0 ms Abstand bei 10-ms-Raster).
- Messungen (gleiche Datei, 243 MB auf SMB): v3.18 Ende 29,8 s mit 8,4 s Halt bei 90 %;
  v3.19 Ende 31,5 s (anderes Testfile), längster Halt 1,4 s, keine Rück Sprünge; v3.19 auf
  243 MB: Ende 17,4 s. Lokal 1,17 GB: v3.18 2,3 s (Sprung 0→68), v3.19 2,8 s in Stufen
  0/30/50/61/70/100.
- Belege: 3 parallel 6,5 s monoton; Abbruch bei 20 % (Remux) und 58 % (Prüfung) → Zähler 0,
  0 %, keine MP4, 0 Prozesse, 5 s später unverändert; nach 2 fertigen Dateien → 2 MP4 erhalten,
  dritte entfernt; Negativtest Dauer (1800,023 → 6,014 s) und Pakete (54000 → 21600) erkannt,
  MP4 gelöscht; Mehrspurdatei 2×Video + 3×Audio Pakete 240/432 unverändert; MKV-Zeitstempel
  unverändert.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.19.0.0, `1Ausgabe\mkv2mp4_v3.19.exe` (648.192 B, SHA-256
  `4012B757491A64BAD0C12F9719FA7BB830461E5CF2C0B6940141B16CE081D804`); lokaler Commit,
  nicht gepusht.

### v3.20 — Versionsanzeige per Symbolklick (UI-010)

- Das Logo oben rechts ist jetzt ein `Button` mit rahmenlosem Template (optisch unverändert,
  Mauszeiger Hand, Tooltip mit Version). Klick öffnet ein `Popup` (abgerundet, gleicher Schatten
  wie die Buttons) unterhalb des Symbols mit „Version x.xx".
- Version aus der Assembly (`Assembly.GetName().Version`, Major + zweistelliger Minor), nicht fest
  hinterlegt. Popup schließt nach 2 s (`DispatcherTimer`); erneuter Klick startet die Zeit neu und
  öffnet kein zweites Fenster; beim Schließen des Hauptfensters wird es beendet.
- Belege: Klick → Popup vorhanden (1), nach 2,4 s weg; 5 schnelle Klicks → genau 1 Popup, danach
  weg; während einer laufenden Konvertierung 3× geklickt → Fortschritt lief weiter (8 → 20 → 32 %),
  Abschluss 3/3, 100 %; Screenshot `toast-320b.png`.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.20.0.0, `1Ausgabe\mkv2mp4_v3.20.exe` (651.776 B, SHA-256
  `2B66A4140DAF86C926475EB4133219216039CDAA286AB0AC8D89D245406E69DC`); lokaler Commit,
  nicht gepusht.

### v3.21 — Protokollfenster und dauerhaftes Protokoll (UI-011)

- `Protokoll` (threadsicher, `lock`): Tagesdatei `%LOCALAPPDATA%\mkv2mp4\logs\mkv2mp4-<Datum>.log`,
  Zeilen `yyyy-MM-dd HH:mm:ss.fff  OK|WARN|FEHLER|INFO  Text`; Ringpuffer 2000 Zeilen fürs Fenster,
  beim Start die letzten 500 Zeilen der Tagesdatei; 2 MB je Tagesdatei, 14 Tage Aufbewahrung.
- `ProtokollFenster`: eigenes, größenveränderbares Fenster im Programmstil, farbige Zeilen,
  „Kopieren"/„Speichern …"/„Schließen", Live-Anhängen über `Dispatcher.BeginInvoke`.
- Protokolliert: Start/Ende mit Version, Einlesen mit Quell-/Zielpfad, Spuren je Datei
  (inkl. inkompatibel/abgewählt als Warnung), Laufstart, Start/Ende je Konvertierung mit Dauer
  von Umwandlung und Prüfung, Prüfergebnis, Überschreibentscheidung, Pause/Fortsetzung, Abbruch,
  Fehler mit Ursache, Zusammenfassung je Lauf.
- Gemeinsamer Fensterkopf als `FensterStil.Kopf` (vorher 3× kopiert) — Audit 0 Klone.
- Belege: Protokollfenster 3 parallele Läufe live; Fehler rot (Pakete 54000 → 21600), Warnung
  orange (inkompatible Spur, Abbruch, Überschreiben); „Spurauswahl bestaetigt: inkompat.mkv:
  Video 1"; Kopieren 2091 Zeichen, Speichern 151 Zeilen; Neustart lädt Bestand (14 Starts);
  gesperrter Ordner → Hinweis im Fenster, Programm läuft weiter.
- Stand: Version 3.21.0.0, `1Ausgabe\mkv2mp4_v3.21.exe` (671.744 B, SHA-256
  `EEFFBEFA01D634F9185E4F0D167F4146079231BEE20796F751653198407CF344`); lokaler Commit,
  nicht gepusht.

### v3.22 — Protokoll portabel neben der EXE, Löschen beim Beenden

- Speicherort: `AppDomain.CurrentDomain.BaseDirectory` (Ordner der EXE), Datei `mkv2mp4.log`;
  kein `%LOCALAPPDATA%` mehr, keine Tagesdateien, keine Aufbewahrungsfrist.
- `Protokoll.Beenden` schreibt „Programm beendet", schließt die Datei und löscht sie (10 Versuche,
  100 ms Abstand). Der Fensterinhalt bleibt bis zum Schließen lesbar.
- Rest einer abgestürzten Sitzung wird beim Start weiterhin geladen (Diagnose) und weitergeführt.
- Belege: portable Kopie in `%TEMP%\portable` — Log lag während des Laufs daneben (2 Zeilen),
  nach dem Beenden fehlte es, Ordner enthielt nur die EXE; gesperrte `mkv2mp4.log` →
  „Protokoll nur im Fenster" + Warnzeile, Programm lief weiter; 3 parallele Läufe unverändert.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.22.0.0, `1Ausgabe\mkv2mp4_v3.22.exe` (671.744 B, SHA-256
  `28FD25FA4948FEC8FFE629B48E29DBF8CCDF87C89F76FC6DBF0888B7CBBD3617`); lokaler Commit,
  nicht gepusht.

### v3.23 — Portable Protokollhistorie + konsequente Portable-Dateiverwaltung (LOG-012/FIX-013)

- Protokolle liegen **direkt neben der EXE** (kein `Logs`-Unterordner): `mkv2mp4_<Datum>_<Zeit>.log`
  je Sitzung, Namenskollisionen über `_2`, `_3` (atomar via `FileMode.CreateNew`); beim Beenden
  wird geschlossen, nicht gelöscht.
- Größe: 5 MB je Datei, danach Fortsetzung `…_teil2.log`; Aufbewahrung 20 Dateien, älteste
  abgeschlossene werden entfernt, die aktive nie; Fehlschläge werden protokolliert.
- Fenster: Auswahlliste (neueste zuerst, aktive markiert), Live nur für die laufende Sitzung,
  zusätzlich „Löschen" mit Bestätigung; aktives Protokoll gesperrt.
- `lastdir.txt` liegt neben der EXE statt in `%APPDATA%\mkv2mp4`.
- Alle Pfade über `Helfer.ProgrammOrdner()` (`AppDomain.CurrentDomain.BaseDirectory`), unabhängig
  vom Arbeitsverzeichnis; Portable-Regel dauerhaft in `AGENTS.md` verankert.
- Belege: zwei Starts → zwei Dateien; Absturz → Datei bleibt ohne „Programm beendet"; 3 gleichzeitig
  → `.log`, `_2.log`, `_3.log`; Rotation bei 4 KB-Testbuild (Teil1 4045 B, Teil2 1881 B); 8 Starts →
  genau 6 Dateien (Testgrenze); Fensterliste/Löschen/Schutz; schreibgeschützter Ordner → Hinweis im
  Fenster, keine Ausweichdatei; Ordner verschoben → alles wandert mit; Dateizugriffsüberwachung
  (`FileSystemWatcher` auf `%APPDATA%`, `%LOCALAPPDATA%`, `%TEMP%`, Registry): kein Zugriff.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.23.0.0, `1Ausgabe\mkv2mp4_v3.23.exe` (681.472 B, SHA-256
  `3646360942A44327967611E7356585A2392EDF827EB256A30E2AC9BA08BE68E4`); lokaler Commit,
  nicht gepusht. Alte EXEs 3.04–3.20 liegen weiterhin unverändert in `1Ausgabe\!old`.

### v3.24 — Protokoll vereinfacht: eine Datei je abgeschlossenem Lauf (LOG-014)

- Auswahlliste und Löschen-Button entfernt; das Fenster zeigt nur das laufende Protokoll
  (Kopieren, Speichern …, Schließen) mit Hinweis „Wird beim Abschluss eines Laufs neben der EXE
  gespeichert."
- Während der Sitzung nur Puffer im Speicher; `Abschluss()` ruft `Protokoll.Speichern()`:
  Datei `mkv2mp4_<yyyy-MM-dd_HH-mm-ss>.log` (Abschlusszeit) neben der EXE, atomar via
  `FileMode.CreateNew` (Kollision → `_2`, `_3`), 5 MB je Datei mit `_teil2`, Aufbewahrung
  20 Dateien (älteste zuerst).
- `Abschluss()` hat einen Mehrfachaufruf-Schutz (mehrere Jobs enden gleichzeitig); die
  Speicherbestätigung geht nur an die Anzeige, nicht in den Puffer (sonst leere Folgedateien).
- Belege: 2 Läufe → 2 Dateien (1992/1863 B), je 3 Konvertierungen; zwei Instanzen gleichzeitig →
  `.log` + `_2.log` (961 B, identischer Zeitstempel); Rotation im 4-KB-Testbuild (4071 + 1564 B);
  Aufbewahrung im 6-Datei-Testbuild (8 Läufe → genau 6); schreibgeschützter Ordner → Warnzeile,
  keine Datei; Start aus fremdem Arbeitsverzeichnis; Zugriffsüberwachung: keine Datei außerhalb.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.24.0.0, `1Ausgabe\mkv2mp4_v3.24.exe` (673.280 B, SHA-256
  `91263DD4D7046C35FB9F212035B6B3C3AC98AC0B3C121F16193246E4724FB57B`); lokaler Commit,
  nicht gepusht.

### v3.25 — Protokoll: Datenspuren sind ein Hinweis, keine Warnung

- Ursache: „Nicht uebernommen" (Warnung) erschien auch für Datenspuren wie `timed_id3`, die keinen
  Wiedergabeinhalt tragen — wirkte wie ein Fehler.
- Spurzeile markiert solche Spuren jetzt als `[Datenspur]`; die Folgezeile ist eine **Info**:
  „Hinweis: … N Datenspur(en) (timed_id3) entfallen - ohne Wiedergabeinhalt, Bild und Ton bleiben
  unveraendert."
- Nur echte Inkompatibilität/Abwahl bleibt Warnung: „Spurauswahl: … N Spur(en) nicht MP4-faehig
  - bitte Spurauswahl pruefen."
- Belege: Originaldatei `S02E10` (timed_id3) → Info-Hinweis, keine Warnung; `inkompat.mkv` (mp2)
  → Warnung „Spurauswahl"; Release-EXE 3.25 geprüft.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.25.0.0, `1Ausgabe\mkv2mp4_v3.25.exe` (673.792 B, SHA-256
  `7E9F2ADD9A21E32AF76CB55B7C4D6AD381FDBEB33AD4804C1DA67233DC3DA294`); lokaler Commit,
  nicht gepusht.

### v3.26 — jede MP4 neben ihrer eigenen MKV (FIX-016)

- Ursache: `ErzeugeJob(f, ziel, quelle)` kombinierte das globale Zielfeld mit der Quelle; beim
  Hinzufügen über `DateienHinzufuegen` (Dateidialog, Drag & Drop, `-dateien`) landeten Dateien aus
  anderen Ordnern im globalen Zielordner.
- Fix: zentrale `ZielPfad()` = `Path.ChangeExtension(quelle, ".mp4")`; `ErzeugeJob(f)` setzt nur
  noch dieses Ziel. `DateienHinzufuegen` und `Einlesen` übergeben kein Ziel mehr; `OnDrop` reicht
  jetzt **alle** gedroppten Dateien und Ordner (rekursiv) an `DateienHinzufuegen` weiter, jede mit
  eigenem Ordner; `QuelleUebernehmen` entfällt.
- Zielfeld zeigt fest „MP4 wird neben der MKV gespeichert" (schreibgeschützt, Button aus);
  `-ziel` hat keine Wirkung mehr. `StatusPruefen` prüft die Quelle statt des Ziels.
- Zusatzfix: `Abschluss()` wird per `Dispatcher.BeginInvoke(Background)` aufgerufen, damit
  gleichzeitig endende Jobs vorher gezählt werden (vorher „1 von 2" bei zwei fertigen Dateien).
- Belege: A/B/C mit identischem Namen `film.mkv` → drei MP4 in A/B/C (auch 3 parallel, 5/5 mit
  Unterordner); manuelle Auswahl ergänzt B zu A → Ziele A und B, 2/2; Abbruch bei 50 % → 0/0/0 %,
  Neustart 3/3; NAS/UNC → MP4 auf dem NAS neben der MKV; Überschreiben 5/5, „Behalten" → nichts zu
  tun; Zielfeld/Button gesperrt; Log neben der EXE; keine externen Dateien (FileSystemWatcher).
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.26.0.0, `1Ausgabe\mkv2mp4_v3.26.exe` (673.792 B, SHA-256
  `7AD3BD91EBDB10EEB5DEAF1FC303DBE01A01E6368FDC85BD1BF0DFF8690B4DEC`); lokaler Commit,
  nicht gepusht.

### v3.27 — vollständige rekursive Ordnersuche (FIX-018)

- `SucheMkv(ordner, out hindernisse, out verknuepfungen)` (Zeile 1342): immer rekursiv, ohne
  Tiefenbegrenzung; `Kanonisch()` (1388) verhindert doppelte Pfade/Zyklen, Verknüpfungen
  (`FileAttributes.ReparsePoint`) werden nicht verfolgt; nicht lesbare Unterordner werden mit Pfad
  und Grund gesammelt und über `ProtokollSuche()` (1395) protokolliert (max. 10 Zeilen).
- Checkbox „Unterordner" entfällt (war immer an); `Einlesen` und `OnDrop` (1083) nutzen dieselbe
  Suche. Dateiauswahl bleibt dateigenau.
- Belege: 4 Ebenen (`e1\e2\e3\e4\deep.mkv`), Hauptordner ohne MKV, gleichnamige `film.mkv` in
  `s1`/`s2`, Junction auf die Wurzel (nicht verfolgt, keine Duplikate), gesperrter Ordner →
  „Ordner nicht lesbar: …gesperrt (Zugriff verweigert)"; 4/4, 3 parallel (3 gleichzeitig, 4.
  danach); UNC `<NAS-Quelle>` + `d` → 2/2, MP4 dort; Überschreiben 4/4; Log neben der EXE.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.27.0.0, `1Ausgabe\mkv2mp4_v3.27.exe` (673.792 B, SHA-256
  `51805E4741030E45DFF3AC8440157345AD27379DB784CE2D5CADE613F8ADB53B`); lokaler Commit,
  nicht gepusht.

### v3.28 — Live-Protokoll als vertikale Laufschrift + Dateidatum (UI-019)

- Linke Statusleiste ist jetzt ein Ticker (`Canvas` + `TextBlock`, `TickerFlaeche`): eine Zeile
  rollt von unten ein (0,25 s), bleibt lesbar stehen (2–8 s je nach Länge), rollt nach oben hinaus
  (0,25 s), dann die nächste. Quelle ist `Protokoll.NeueZeile` (dieselbe Protokollierung, keine
  zweite Logik); `SetzeStatus` speist denselben Ticker. Queue max. 6 Zeilen (ältere fallen weg,
  die laufende wird nie abgeschnitten); `TickerLeeren()` bei Laufstart und Abbruch. Rechte Anzeige
  unverändert.
- **Dateidatum:** Nach bestandener Prüfung werden Erstellungs- und Änderungszeit der MKV auf die
  MP4 gesetzt (`UebernehmeZeitstempel`, 1907), mit Protokollzeile; Fehler nur als Warnung.
- Belege: vertikale Bewegung (Top 994 → 971 → 958, Textwechsel), lange Dateinamen, 3 parallel,
  Fehlerzeile „Fehler bei 'quelle.mkv': Dauer weicht ab: 2,021 → 6", Pause/Fortsetzung,
  Abbruch → Ticker geleert, „Abgebrochen", danach „Abbruch abgeschlossen"; MP4-Datum = MKV-Datum
  (2019-05-06 07:08:09 / 2022-11-12 13:14:15); Log neben der EXE; keine Überlagerung rechts.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.28.0.0, `1Ausgabe\mkv2mp4_v3.28.exe` (676.864 B, SHA-256
  `C8DE84A94339C0B13723961197DD3057F5DD889E45F7FB6811C973A846C8E2CE`); lokaler Commit,
  nicht gepusht.

### v3.29 — Dateien während des Laufs, Restzeit/Tempo, Kontextmenü, Untertitel separat (FEATURE-021)

- **Paket 1:** `DateienHinzufuegen` nimmt auch während eines Laufs Dateien/Ordner an (Duplikatprüfung
  gegen `_alleJobs`, also auch fertige/ausgeblendete), hängt sie in die Warteschlange, erhöht
  `_anzahlGesamt`; Pause hält sie zurück, Abbruch setzt sie mit zurück. `OnDrop`/`Dateidialog` ohne
  Lauf-Sperre.
- **Paket 2/6:** `RestzeitAktualisieren` (1764) berechnet Bytes aus Dateigröße × Fortschritt
  (inkl. Prüfphase), glättet die Rate (EWMA 0,75/0,25, Messfenster ≥ 0,5 s) und zeigt „Restzeit:
  ca. mm:ss" sowie „Geschwindigkeit: xx MB/s"; unter 3 % bzw. ohne Messung „wird ermittelt …".
- **Paket 3/4:** Kontextmenü (`ListeKontextmenue` 2993, `ListeRechtsklick` 2976) mit
  „Dateiinformationen (MKV/MP4)" und „Im Explorer anzeigen (MKV/MP4)"; `DateiInfoZeigen` (3045)
  nutzt vorhandene Spurendaten, `ImExplorer` (3026) ruft `explorer.exe /select,` (auch UNC);
  `DateiInfoFenster` (3678). Doppelklick öffnet zusätzlich die Infos.
- **Paket 5:** Spalte „UT separat" im Spurdialog (`Spur.Extrahieren`, nur Untertitel), Extraktion per
  `-map 0:s:N -c copy -f srt|ass|sup|vtt` nach `<Basis>.<sprache>.<ext>` neben der MKV, Kollision →
  `.2`, vorhandene Dateien werden nie überschrieben; `dvd_subtitle` wird als nicht verlustfrei
  extrahierbar gemeldet. Ergebnis im Hinweis (`UtErgebnis`), Protokoll je Datei.
- **Tests:** 4 Dateien (3 × 1,99 GB + 1 klein) während des Laufs ergänzt → 4/4, Wartend 1;
  Restzeit „ca. 00:07"/„485,4 MB/s" bei 39 %, Abbruch → 0/0, keine MP4, keine Rest-Anzeige;
  Rekursion 3 Dateien in 4 Ebenen/Unterordnern; UT-Extraktion: `film.deu.srt` (subrip),
  `film.eng.srt`, `film.deu.ass` (ass), zweiter Lauf → `.2`-Dateien, Inhalt korrekt; Info-Fenster
  mit Größe/Laufzeit/Zeiten/Video/Audio; Explorer-Aufruf geprüft.
- **README/AGENTS korrigiert:** DTS ist erlaubt (TrueHD nicht), alle kompatiblen Videospuren werden
  übernommen, Untertitel optional separat; neue Funktionen dokumentiert.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.29.0.0, `1Ausgabe\mkv2mp4_v3.29.exe` (695.808 B, SHA-256
  `C9962D33F332000D4643541CCA48E445A174C07AB5ADA30C7BB6CE25765942D1`); lokaler Commit,
  nicht gepusht.

### v3.30 — QS der sechs Erweiterungen: gemessener Durchsatz, Restzeit, Menü (FIX-022)

- **Geschwindigkeit korrigiert:** nicht mehr aus Fortschritt × Dateigröße geschätzt, sondern aus
  den tatsächlich geschriebenen Bytes (ffmpeg `total_size`) und gelesenen Bytes (ffprobe `pos`)
  via `Interlocked`; Rate EWMA 0,85/0,15, Anzeige nur bei echten Messwerten.
- **Restzeit:** Arbeitsumfang je Datei = 4 × Größe (Remux lesen+schreiben, Quellscan, Zielscan),
  Fortschritt bildet die Phasen ab; Restzeit zusätzlich geglättet (0,7/0,3), „pausiert" bei Pause,
  leer nach Abbruch/Abschluss.
- **Kontextmenü:** Handler auf `PreviewMouseDown` (Rechtsklick) umgestellt, Menü per Dispatcher
  geöffnet; Doppelklick öffnet die Infos. Automatisierter Rechtsklick öffnet das Menü in dieser
  Umgebung weiterhin nicht (Fokus-/Maus-Simulation) – praktische Prüfung offen.
- **QS-Belege:** 4 Dateien während des Laufs (4/4), Duplikat während Pause abgelehnt, Fortsetzung
  2/3, Abbruch 0/0 mit erhaltener fertiger MP4; nachträglich hinzugefügte Datei mit vorhandener
  MP4 bleibt „Vorhanden", Datei unverändert; Negativtest „Dauer weicht ab: 2,021 → 6", MP4
  gelöscht; SMB 1,99 GB: 9–12 MB/s, Restzeit 11–13 min bei 9 %, Anzeige „wird ermittelt …" bis 3 %.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.30.0.0, `1Ausgabe\mkv2mp4_v3.30.exe` (696.320 B, SHA-256
  `F931B7AD9273CF669B25438B7F64552807B0B984C2E0B97E2C279C039E8E6F21`); lokaler Commit,
  nicht gepusht.

### v3.31 — korrekte Auftragszählung und Fortschritt (FIX-023)

- **Ursache:** `DateienHinzufuegen` setzte ohne laufenden Lauf `_anzahlGesamt = _jobs.Count`; nach
  einem abgeschlossenen Lauf (fertige Dateien ausgeblendet) wurde daraus 1, während `_anzahlFertig`
  bei 3 blieb → Gesamtfortschritt 300 % → 100 % bei aktiver Datei. Reproduziert mit 3 + 1 Datei.
- **Fix:** Gesamtzahl wächst kumulativ (`_anzahlGesamt += neu`); `StatistikAktualisieren` nimmt
  `gesamt = max(_anzahlGesamt, _anzahlFertig + _jobs.Count)` und zählt **erledigt** =
  fertig + vorhanden + fehlerhaft (nur aktive/wartende liefern Prozentwerte).
- **Ergebnis:** 4 Dateien (3 fertig + 1 neu) → 75 %, danach 92 %, Ende 4/4 100 %; 1 vorhanden +
  1 neu → 50 % vor Start, 100 % am Ende; nur fehlerhafte Datei → 100 % mit „Fehler: 1";
  Konsistenzlauf (4 Dateien, Hinzufügen während der Prüfung): 0 Verstöße, 0 Rücksprünge, 100 %
  nur am Ende; Abbruch → 0/0/0 %, Neustart mit Überschreiben → 2/2.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.31.0.0, `1Ausgabe\mkv2mp4_v3.31.exe` (696.320 B, SHA-256
  `526CEB36A3066FD0AAB3F0512914A4BB46915EF25E8ABFF810E6B4A62D690675`); lokaler Commit,
  nicht gepusht.

### v3.32 — Gesamtfortschritt als echter Mittelwert (FIX-023, ersetzt v3.31)

- **Vorgabe:** unterer Balken und Prozentanzeige zeigen Summe der individuellen Dateifortschritte /
  Anzahl aller Dateien. Wartend 0, aktiv/Prüfung eigener Wert, fertig 100, abrunden; keine
  99-%-Sperre, keine Sonderschätzung.
- **Ursache v3.31:** „Vorhanden" und „Fehler" wurden als 100 gewertet und gerundet; der untere Wert
  folgte nicht dem Mittel der Zeilenwerte, sondern einer kumulativen Zählung.
- **Fix:** neue `GesamtProzent()` — Mittel über `_alleJobs` (auch fertige, aus der Liste entfernte
  Dateien), Fertig = 100, sonst `j.Prozent`, `Math.Floor`; `StatistikAktualisieren` nutzt nur diesen
  Wert für Balken und Text; Doppelzählung in `DateienHinzufuegen` entfernt
  (`_anzahlGesamt = _alleJobs.Count`).
- **Logablage:** Protokolle jetzt in `log\` neben der EXE (Vorgabe des Nutzers 2026-11-29), Ordner
  wird bei Bedarf angelegt; `AGENTS.md` nachgezogen.
- **Belege:** Selbsttest 11 Fälle exakt — 0/30/75/90/99/100, Abrundung 98→99, Fehler→66,
  Vorhanden→33, Prüfung 50. Praxis: 3 parallele Konvertierungen 141 Proben, 0 Verstöße (unten nie
  100 bei Arbeit), Ende 100 %, Restzeit leer; Hinzufügen während des Laufs n=2 p=36 % → n=3 p=24 %
  (exakt das Mittel), danach Ende 3/3 100 %; Abbruch 0/0/0 %, keine MP4-Reste, Neustart Ende 2/2
  100 %; Fehlerfall Fertig 1 / Fehler 1 → 50 %; Vorhanden-Fall → 50 % (übersprungen nicht als
  erfolgreich). Logs landen in `1Ausgabe\log`, keiner mehr daneben.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.32.0.0, `1Ausgabe\mkv2mp4_v3.32.exe` (696.320 B, SHA-256
  `F75616D8E2950FF57821230DCC130EA8D49B815E2844C622960F50A8EFD9D605`); lokaler Commit
  `fdf673fb449f34daaebaea5cc68992bd6d7ad85a`, nicht gepusht.

### v3.33 — Entf entfernt markierte Zeilen aus der Liste (FEATURE-025)

- **Liste:** `SelectionMode='Extended'` (Mehrfachauswahl mit Strg/Umschalt).
- **Neu `ListeEntfernen`** (KeyDown der Dateiliste, nur `Key.Delete`, nur bei Fokus in der Liste):
  entfernt alle markierten, nicht in Umwandlung/Prüfung befindlichen Jobs aus `_jobs` und
  `_alleJobs`, filtert die Warteschlange, korrigiert `_bytesGesamt`, `_anzahlGesamt` und die
  MKV-Kopfzeile. Ohne Markierung keine Aktion; keine Rückfrage. Ausschließlich Listeneinträge —
  MKV, MP4 und Untertitel auf der Platte bleiben unberührt; erneutes Hinzufügen ist möglich, weil
  der Duplikatschutz auf `_alleJobs` prüft.
- **Startknopf:** in `StatistikAktualisieren` ausgegraut, wenn die Liste außerhalb eines Laufs
  leer ist.
- **Texte DE/EN:** „x Datei(en) aus der Liste entfernt.", „x Datei(en) laufen gerade und wurden
  nicht entfernt." (erscheinen in der Laufschrift, ggf. nach vorherigen Zeilen).
- **Belege:** einzeln 3→2 Zeilen; mehrere 3→1 (2 entfernt); vorhandene MP4 entfernt, `b.mp4` blieb;
  während des Laufs (4 Dateien, 3 aktiv, 1 wartend) wartende entfernt → 3 Zeilen, Wartend 0,
  Fortschritt 19 % → 27 %, Ende 3/3 100 %; aktive Zeile geschützt (Liste unverändert, Meldung);
  letzte Zeilen entfernt → 0 Zeilen, „0 Dateien / 0 B", MP4-Kopf (0), Start ausgegraut, 0 %,
  Restzeit leer; „Neu einlesen" bringt die Dateien zurück; alle physischen Dateien nach Größe und
  Änderungszeit unverändert. Fortschrittsformel aus v3.32 unverändert.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.33.0.0, `1Ausgabe\mkv2mp4_v3.33.exe` (698.368 B, SHA-256
  `A7071C1151DDC8FA9036A1415210B449EC48AF07DB059C1B5EF23D684ADDCF35`); lokaler Commit,
  nicht gepusht.

### v3.34 — Laufschrift öffnet das Protokoll (FEATURE-026)

- **XAML:** der Laufschrift-Canvas liegt jetzt in `TickerKlick` (Grid, Spalte 0, Hintergrund
  transparent) — volle Breite und Höhe der linken Statuszelle als Klickfläche, keine optische
  Änderung (Canvas bleibt 16 px hoch, zentriert, Clip unverändert).
- **Code:** `Cursor = Cursors.Hand`, `ToolTip = Texte.ProtokollOeffnenTip` („Protokoll öffnen" /
  „Open log"), `MouseLeftButtonUp → ProtokollOeffnen()` — dieselbe Funktion wie `BtnProtokoll`,
  inklusive Einzelinstanz und `Activate()`.
- **Belege:** Hit-Test auf der Fläche trifft (TextBlock), Cursor `Hand`, Tooltip „Protokoll öffnen";
  Klick im Leerlauf öffnet das Fenster (0 → 1), zweiter Klick bleibt bei 1; während eines Laufs
  (`laufend: True, aktiv: 3`) öffnet der Klick ebenfalls, zweiter Klick bleibt bei 1; Regression mit
  der Release-EXE: Protokollknopf öffnet, Lauf 3/3 = 100 %, Laufschrift unverändert.
- **Hinweis:** Der Klick wurde mit einem temporären Testhaken geprüft (echtes Fenster, echter
  Handler, Hit-Test, RaiseEvent), weil simulierte Mausnachrichten auf dem unsichtbaren Testdesktop
  von WPF nicht angenommen werden. Der Haken ist nicht im Repo/Release.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.34.0.0, `1Ausgabe\mkv2mp4_v3.34.exe` (698.880 B, SHA-256
  `4A9D0F6067E6F3CE7643AC946616B2A0EFD5A2F6055A34596EEFB00FB914B0FD`); **veröffentlicht**
  (Push auf `main`, Tag `v3.34`, GitHub-Release 462288086 am 29.11.2026).

### v3.35 — Aussagekräftige ffmpeg-Fehlerdiagnose (FIX-028)

- **Ursache:** `StarteFfmpeg` las ffmpeg-stderr und verwarf es; gemeldet wurde nur der Zahlenwert
  (`ffmpeg endete mit Code -1094995529`). Der Logeintrag existierte, nannte aber keine Ursache.
- **Neu:** `FfmpegAuswerten` wertet stderr aus (max. 5 Zeilen, je 300 Zeichen, Duplikate und
  „Last message repeated" entfernt), leitet einen verständlichen Grund nur aus tatsächlichen
  Meldungen ab (AAC/ADTS, MPEG-TS-Sync, kein Speicherplatz, Rechte, moov, Datei fehlt, ungültige
  Daten), ermittelt die betroffene Spur aus „stream #N" und protokolliert den Exitcode dezimal,
  hexadezimal und mit AVERROR-Namen. Unbekannte Codes bleiben ohne Namen.
- **Weitere Pfade:** ffprobe-Meldung im Log (Quelle nicht lesbar), Untertitel-Fehler mit Grund und
  Exitcode, fehlende Programme als Fehlereintrag.
- **Anzeige:** `j.Hinweis` = Kurzgrund (dauerhaft Tooltip der Statuszelle), Statuszeile/Laufschrift
  zeigt „Fehler: <Datei>: <Grund>" beim Auftreten.
- **Belege:** The Whisper (2026).mkv → „Ungültige AAC-Audiodaten – MP4-Erstellung fehlgeschlagen.",
  Spur „Audio 1 (aac)", Exitcode `-1094995529 (0xBEBBB1B7, AVERROR_INVALIDDATA)`, Originalmeldungen
  zu mpegts/ADTS/Bitstream-Filter; Quelle während des Laufs entfernt → „Quelldatei nicht gefunden.",
  `-2 (0xFFFFFFFE, AVERROR(ENOENT))`, ffmpeg-Meldungen, Laufschrift und Tooltip geprüft;
  3 parallele Fälle (Erfolg, fehlende Quelle, ungeeignete Datei) eindeutig je Datei zugeordnet.
  Fehlende Programme: Code/Logpfad (praktischer Test mit ersetzter Prozessumgebung nicht möglich,
  der Prozess startet damit nicht).
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.35.0.0, `1Ausgabe\mkv2mp4_v3.35.exe` (706.048 B, SHA-256
  `59EB509AB2F7860C516C300B84F9E6D3BD56EA7CA2FFB2439FFFEAD150088611`); lokaler Commit,
  nicht gepusht.

### v3.36 — Protokollfenster behaelt den Lauf, ffmpeg-Vollausgabe als Datei

- **Ursache:** `Protokoll.Speichern` leerte beim Abschluss den Puffer (`Puffer.Clear()`). Das
  Protokollfenster lud danach einen leeren Puffer und zeigte nur noch „Protokollfenster
  geoeffnet." — obwohl die Logdatei alle Fehlerzeilen enthielt.
- **Fix:** Der Puffer bleibt erhalten; `GespeichertBis` merkt sich, was schon in einer Logdatei
  steht (wird beim Abschneiden des Ringpuffers mitgezogen). Beim naechsten Speichern werden nur
  neue Zeilen geschrieben.
- **Zusatz:** Bei einer fehlgeschlagenen Umwandlung wird die vollstaendige ffmpeg-Ausgabe als
  `ffmpeg_<Datum>_<Zeit>_<Datei>.txt` im Ordner `log\` abgelegt (max. 256 KB) und im Protokoll
  verlinkt — fuer die externe Analyse.
- **Beleg:** Protokollfenster nach einem Lauf: 22 Zeilen (vorher 2), inklusive Fehlergrund,
  Exitcode, ffmpeg-Meldungen und Verweis auf die Analysedatei.
- Stand: Version 3.36.0.0, `1Ausgabe\mkv2mp4_v3.36.exe` (706.560 B, SHA-256
  `F0997DDD2D46213AC997E4A1D77AE1533F44ADF4E04FE4399602ACB848E50443`); lokaler Commit
  `2a46e57dd9bd2f34534cca111890087bbe9fbf1c`, nicht gepusht.

### v3.37 — Automatische Audio-Schnellprüfung (FEATURE-029)

- **Verfahren:** Nach dem Einlesen (und beim Hinzufügen) prüft `PruefeAudio` alle Tonspuren
  gemeinsam je Stichprobe mit `ffmpeg -ss <pos> -t 2 -i <datei> -map 0:a -vn -sn -dn
  -c:a pcm_s16le -f null -` (echte Dekodierung, keine Prüfdatei). Positionen 0, Dauer/2 und
  Dauer−2; Gesamtlimit 5 s je Datei, je Stichprobe höchstens 3 s, Prozess-Timeout mit Kill.
  Ergebnis zählt nicht als Konvertierungsfortschritt.
- **Erkennung:** Exitcode ≠ 0 **oder** eindeutige Fehlermuster in stderr (ADTS, „Invalid data",
  „could not find sync byte", „max resync size", „read_timestamp", „corrupt packet" …); Grund,
  Spur und Position aus FIX-028. Datei wird rot (Status Fehler, Tooltip) und beim Start
  übersprungen. Keine Auffälligkeit: Hinweis „keine Garantie auf Fehlerfreiheit". Ohne Tonspur:
  eigener Hinweis. Zeitlimit/Änderung: „nicht vollständig", keine rote Markierung.
- **Nur lokal:** `IstLokaleDatei` prüft UNC, `DriveType` (Fixed/Removable) und Reparse-Point;
  bei Unsicherheit wird übersprungen. Netzwerkverarbeitung unverändert.
- **Parallelität/Abbruch:** zwei Arbeiter, gemeinsame Warteschlange; Abbruch/Neues Einlesen/
  Schließen beenden Prüfprozesse (`AudioPruefungBeenden`).
- **Belege:** gut1 (1 Tonspur) 122 ms, gut3 (3 Tonspuren) 125 ms, 4K/127 MB drei Stichproben
  zusammen 289 ms; beschädigte TS-Audiospur bei 30 s erkannt („Beschädigter MPEG-TS-Datenstrom",
  Spur/Exitcode/ffmpeg-Zeilen im Protokoll), Status Fehler, von der Umwandlung ausgeschlossen;
  Datei ohne Tonspur → Hinweis; Z:-Datei → „übersprungen (kein lokaler Datenträger)"; Stapel mit
  4 Dateien 2 parallel; reguläre Konvertierung der übrigen 3 mit vollständiger Prüfung („Fertig").
  Zusätzlich gehärtet: `ErzeugeJob` stürzte bei inzwischen gelöschter Datei ab (`FileInfo.Length`)
  — existiert die Datei nicht mehr, wird sie übersprungen.
- Audit: Produktivcode 0 Klone.
- Stand: Version 3.37.0.0, `1Ausgabe\mkv2mp4_v3.37.exe`; lokaler Commit, nicht gepusht.

### v3.38 — Audio-Schnellprüfung: keine Fehlalarme mehr (Korrektur zu FEATURE-029)

- **Analyse der sechs Dateien (<lokaler Ordner>):** Alle sind MPEG-TS mit AAC und timed_id3.
  Die Dekodier-Stichproben treffen bei vier Dateien einzelne beschädigte AAC-Frames
  (decode_pce, scalefactor bands, reserved bit, „Decode error rate"). Ein echter Remux derselben
  Datei läuft jedoch fehlerfrei: Memories of Murder → `-c copy` nach %TEMP% **Exit 0**, 4,47 GB
  in 9 s, stderr leer. Die v3.37-Blockade war damit falsch: Einzelne Decodierfehler sind für
  Stream Copy unkritisch.
- **Korrektur:** Der Muxpfad (`-c copy -bsf:a aac_adtstoasc -f null -`) ist das Kriterium.
  Blockiert (rot) wird nur bei Exitcode ≠ 0. Exitcode 0 mit ADTS-/Sync-Meldungen → Hinweis im
  Protokoll („einzelne Audiodekodierfehler, für Stream Copy unkritisch, Umwandlung bleibt
  möglich"). „sample rate not set"/„Could not write header" beim frühen Sprung gilt als
  Prüf-Artefakt („nicht prüfbar"), nicht als Medienfehler. Decodier-Stichproben bleiben als
  Zusatzhinweis erhalten.
- **Belege (6 Originaldateien):** 2 × „ohne Auffälligkeiten" (Augen der Angst 252 ms, Shakma
  320 ms), 3 × Hinweis (Linn Wyler 223 ms, Marty Supreme 226 ms, Memories of Murder 303 ms),
  1 × nicht prüfbar (Bad Apples), keine rote Markierung; Remux einer betroffenen Datei vorher
  mit Exit 0 belegt.
- Audit: 0 Klone.
- Stand: Version 3.38.0.0, `1Ausgabe\mkv2mp4_v3.38.exe`; lokaler Commit, nicht gepusht.

### v3.39 — veralteter Status „Vorhanden" behoben

- **Ursache:** Drei Dateien standen auf „Vorhanden", obwohl ihre MP4 nicht mehr existierte; `Starten`
  übersprang sie, der Start bewirkte nichts (sah wie ein Hänger aus).
- **Fix:** `Starten` prüft jede Zeile mit Status „Vorhanden" gegen `File.Exists`; fehlt das Ziel,
  wird sie auf „Bereit" gesetzt, protokolliert und neu erzeugt. Test: 3 × Vorhanden, MP4 gelöscht,
  Start → 3/3 100 %.
- Stand: Version 3.39.0.0, `1Ausgabe\mkv2mp4_v3.39.exe`; lokaler Commit, nicht gepusht.

### v3.40 — Paketvergleich irrtuemlich als Fehler (Burning Bright)

- **Ursache:** `PruefePakete` verlangte identische Paketzahlen. Die Datei ist MPEG-TS mit
  gebuendelten Frames (87928 Quellpakete), beim Remux entstehen einzelne Pakete (127964 =
  25 fps × 5123 s). Dauer und Streams stimmten, die MP4 war in Ordnung; die Meldung
  „Pakete weichen ab (Video 1): 87928 → 127964" war ein Fehlalarm, der die MP4 loeschte.
- **Fix:** Nur **weniger** Pakete im Ziel gelten als Verlust; mehr Pakete werden als Buendelung
  protokolliert („Dauer gleich, kein Verlust"). Die Dauerpruefung (± 1 s) bleibt unveraendert.
- **Beleg:** Datei mit v3.40 umgewandelt → 100 %, MP4 1358 MB, Pruefung bestanden; Gegenprobe
  `ffprobe`: Quelle 87928 Pakete / 5123 s, Ziel 127964 Pakete (25 fps), Dauer identisch.
- Audit: 0 Klone.
- Stand: Version 3.40.0.0, `1Ausgabe\mkv2mp4_v3.40.exe`; lokaler Commit, nicht gepusht.

### v3.41 — Grundregel: Abspielbares wird umgewandelt

- **Vorgabe des Nutzers:** Eine MKV, die sich mit Bild und Ton abspielen lässt, muss umgewandelt
  werden. Prüfungen dürfen die Umwandlung nicht verhindern.
- **Änderung 1:** Die Audio-Schnellprüfung blockiert nicht mehr. Ein Befund wird als Warnung
  protokolliert und als Hinweis am Job (Tooltip) geführt; `Starten` überspringt keine Datei mehr
  wegen `AudioFehler`. Maßstab ist der Remux: Bricht er ab (wie bei Balls Up/Bad Apples,
  `sample rate not set`, Exit −22), erscheint der Fehler mit Grund.
- **Änderung 2:** Die abschließende Integritätsprüfung (`PruefePakete`) wirft keinen Fehler mehr.
  Abweichungen (Dauer, Paketzahl, Spuren) werden als Warnung protokolliert, die fertige MP4 bleibt
  erhalten.
- **Beleg:** Burning Bright (MPEG-TS, gebündelte Pakete) → „Fertig (Umwandlung 8.1 s,
  Prüfung 3.7 s)", MP4 1358 MB; gut1.mkv → Fertig; Lauf „2 von 2 Datei(en) fertig", 100 %.
- Audit: 0 Klone.
- Stand: Version 3.41.0.0, `1Ausgabe\mkv2mp4_v3.41.exe`; lokaler Commit, nicht gepusht.

### v3.42 — Uebersprungene Zeilen und Restbalken am Laufende

- **Befund:** Nach einem Lauf blieb die übersprungene Datei (Status „Vorhanden") in der Liste, und
  der Gesamtbalken zeigte 96 % (25 fertig von 26, Vorhandene zählen 0).
- **Fix 1:** `Abschluss` entfernt übersprungene Dateien aus der Liste (wie fertige); Zähler und
  Protokoll behalten sie („n vorhandene MP4 aus der Liste entfernt").
- **Fix 2:** `StatistikAktualisieren` setzt den Gesamtbalken auf 0 %, wenn kein Lauf läuft und
  keine aktiven/wartenden Aufträge mehr existieren — nach dem Lauf bleibt kein Restbalken stehen.
- **Beleg:** 3 Dateien (2 × Vorhanden, 1 neu) → Ende: „3 eingelesen - 1 MP4 umgewandelt",
  Fertig 1, Liste leer, **0 %**, Restzeit leer.
- Audit: 0 Klone.
- Stand: Version 3.42.0.0, `1Ausgabe\mkv2mp4_v3.42.exe`; lokaler Commit, nicht gepusht.

### v3.43 — vorhandene MP4 verschwinden sofort aus der Liste

- **Befund:** Bei 198 eingelesenen Dateien blieben die übersprungenen (Status „Vorhanden") bis zum
  Laufende in der Liste und waren weiter bedienbar (Entf, Kontextmenue).
- **Fix:** Nach der Überschreib-Abfrage mit „behalten" werden diese Einträge sofort aus `_jobs`
  entfernt (Protokoll: „n vorhandene MP4 aus der Liste entfernt (nicht umgewandelt)"), die
  Statistik aktualisiert. Sie werden nicht mehr angezeigt oder bearbeitet.
- **Beleg:** 3 Dateien, alle mit vorhandener MP4 → nach „Start" **0 Zeilen** in der Liste,
  0 %, Zähler „3 eingelesen - 0 MP4 umgewandelt".
- **Analyse der zwei Fehlerdateien (V H S Beyond, The Runner, Z:):** echte Defekte, kein
  Fehlalarm — AAC-Spur mit `sample_rate=0`/`channels=0` (ADTS `FFF1 4C00`, channel_config=0),
  241.433 bzw. 322.093 Audiopakete, **alle** vom Decoder abgelehnt (`Invalid data`, 100 %).
  Remux nach MP4, MKV und ADTS-Dump scheitern mit `sample rate not set` (Exit −22), Neukodierung
  mit Exit 69. Ohne Reparatur/neue Quelle nicht umwandelbar; das Programm meldet den Grund korrekt.
- Audit: 0 Klone.
- Stand: Version 3.43.0.0, `1Ausgabe\mkv2mp4_v3.43.exe`; lokaler Commit, nicht gepusht.

### v3.44 — Auditbefunde FIX-030 behoben

- **FIX-01 (AUD-001, P0):** Ausgabe in `j.Ziel + ".<pid>.mkv2mp4-part"` mit `-f mp4`, Prüfung auf
  der temporären Datei, danach `Bereitstellen` (atomar `File.Replace`, Fallback Move + Rollback).
  Bei Abbruch/Fehler bleibt die vorhandene MP4 unverändert; nur die eigene temp wird gelöscht.
  Nachweise: lokaler Abbruch (alte MP4 SHA-identisch, 116.421 B), Schreibfehler (SHA identisch),
  Netzwerk Z: (Abbruch SHA identisch, Überschreiben OK), neue Konvertierung, Neu+Abbruch.
- **FIX-02:** `Helfer.Run` mit 60-s-Timeout, `ZaehlePakete` mit `30 s + 0,3 s/MB`; Kill und Meldung.
- **FIX-03:** Einlesen/Suche/ffprobe im Hintergrund, Übernahme im UI-Thread (`EinlesenUebernehmen`),
  `_einleseId` gegen veraltete Läufe; 150 Dateien: UI-Antwort 7 ms während des Einlesens.
- **FIX-04:** `ffmpeg_*.txt` auf 20 Dateien begrenzt (44 → 20).
- **FIX-05:** `Job.AudioFehler`/`AudioPruefungOffen` entfernt.
- **FIX-06:** README DE/EN: 100 % je Datei, Gesamtbalken 0 % nach Lauf, Prüfung nicht blockierend.
- **FIX-07:** „Nichts zu tun" in Laufschrift und rechter Statuszeile (2 Vorhandene → 0 Zeilen, 0 %).
- **FIX-08:** Mux-Test entfernt, 3 statt 6 Prozesse je Audio-Prüfung; 110–125 ms gemessen.
- Auditdokumente berichtigt (Statistik 45/24/13/7/1, AUD-001 → P0, AUD-008 präzisiert),
  `MKV-MP4-FIX-030-CHECKLISTE.md` angelegt.
- Audit: 0 Klone.
- Stand: Version 3.44.0.0, `1Ausgabe\mkv2mp4_v3.44.exe`; lokaler Commit.

### v3.45 — Restkorrekturen aus dem Review von v3.44 (FIX-031)

- **AUD-001:** Überschreibfreigabe an die beim Start vorgefundene Zieldatei gebunden (Größe/mtime),
  zwischenzeitlich neue MP4 wird nicht ersetzt (Meldung, Ausgabe verworfen); Temp-/Sicherungsnamen
  mit PID + GUID, Sicherungen nie überschrieben; Abbruch/Lauf-ID vor dem Bereitstellen geprüft;
  `TempLoeschen` meldet Fehler. Nachweis: nachträglich erzeugte MP4 SHA-identisch, Überschreiben
  lokal und auf Z: erfolgreich.
- **AUD-002:** Wächter-Timer in `ZaehlePakete` (beendet ffprobe auch bei blockierendem stdout),
  `WaitForExit(5000)`, Timeout = „nicht vollständig"; `Helfer.Run` mit `timeoutMs`. Nachweis:
  hängender Prozess ohne stdout → Rückkehr nach 1505 ms, `code=-1`.
- **AUD-003:** `_einleseLaeuft` sperrt `Starten`; `_einleseId` verhindert Übernahme veralteter
  Läufe; `DateienHinzufuegen` analysiert im Hintergrund. 150 Dateien: Zähler 150, keine Blockade.
- **AUD-004:** Diagnose-Rotation unabhängig von der Log-Rotation, Endung `.txt` bei Kollision,
  Löschfehler protokolliert. Nachweis: 5 Logs + 45 Diagnosedateien → 20.
- Auditbericht: „Keine P0" korrigiert (AUD-001 ist P0, behoben).
- Stand: Version 3.45.0.0, `1Ausgabe\mkv2mp4_v3.45.exe`; lokaler Commit.

### v3.46 — Abschliessende Restkorrekturen (FIX-032)

- **AUD-003:** `_einleseLaeuft` wird in `Einlesen` aktiviert (fehlte) und bei Abschluss/Fehler
  zurueckgesetzt; `Starten` ist waehrend des Einlesens gesperrt. Nachweis: 150 Dateien, Start
  waehrend des Einlesens -> Aktiv 0/3; nach Abschluss -> 3/3.
- **AUD-002:** `ZaehlePakete` beendet den Prozessbaum (taskkill /F /T vor Kill); Timeout,
  Abbruch und Exitcode != 0 liefern `false`. Nachweis: haengender Prozess -> 978 ms, ok=false;
  Paket + Exitcode 3 -> ok=false.
- **AUD-001:** Ueberschreibfreigabe und Dateimerkmale werden vor jedem Lauf zurueckgesetzt.
- **AUD-004:** `ffmpeg_*.txt` auf 5 MB UTF-8 begrenzt (mit Hinweis), Rotation 20 bleibt.
  Nachweis: 6-MB-Ausgabe -> 5.242.880 B.
- Audit: 0 Klone.
- Stand: Version 3.46.0.0, `1Ausgabe\mkv2mp4_v3.46.exe`; lokaler Commit, gepusht.

### v3.47 — Forced Subtitles (FEATURE-033)

- **Erkennung:** ffprobe um `stream_disposition=forced`; `Spur.Forced`, `Spur.Konvertieren`;
  Bezeichnung „Untertitel 1 (forced)"; Default und Forced getrennt.
- **Übernahme:** Forced-Text (subrip/ass/ssa/webvtt) wird gezielt per `-c:s:<idx> mov_text`
  (nach `-c copy`) konvertiert und mit `-disposition:s:N forced` bzw. `default+forced` in die MP4
  geschrieben. Bildbasierte Forced (PGS/VobSub) bleiben inkompatibel; `Job.ForcedBild` löst vor dem
  Lauf einen Dialog aus (Ja = ohne umwandeln, Nein = überspringen, Abbrechen = kein Lauf).
- **Nachweise:** forced1 → mov_text, forced=1, deu, Text/Zeiten erhalten; mixed → nur die
  Forced-Spur übernommen, normal bleibt Hinweis; multi → 2 × mov_text, beide forced=1, deu/eng;
  ohne → keine Untertitel; bildbasiert (Testhaken): Dialog, Nein → keine MP4, Ja → MP4.
- **Einschränkungen:** PGS nicht erzeugbar (Praxis über Testhaken, nicht im Release); Kodi nicht
  praktisch geprüft; MP4-Muxer setzt die erste Untertitelspur auf default=1 (ffmpeg-Verhalten).
- Audit: 0 Klone.
- Stand: Version 3.47.0.0, `1Ausgabe\mkv2mp4_v3.47.exe`; lokaler Commit, gepusht.

### v3.48 — Forced Subtitles: zentrale Freigabe, Hinweise, Doku (FIX-034)

- **A03:** `ForcedPruefen` zentral in `StarteNaechsten` (Stapel, Spurauswahl, nachtraeglich
  hinzugefuegt); Entscheidung einmal je Lauf (Ja/Nein/Abbrechen), Warnhinweis bleibt am Job.
- **A01:** Spurtitel „forced/erzwungen" als Verdacht (`(forced?)`); bildbasierte Spuren ohne
  Track-Flag werden als „einzelne Forced-Einblendungen nicht abschliessend pruefbar" markiert.
  Einzelne Forced-Einblendungen in PGS/VobSub sind ohne OCR/Vollanalyse nicht erkennbar.
- **A02:** Text-Forced unveraendert; Default-Verhalten des MP4-Muxers dokumentiert (erste
  Untertitelspur immer default=1, auch bei `-disposition 0`).
- **A05:** RFC-Zuordnung korrigiert (RFC 9559 = Matroska, nicht ISOBMFF).
- **Offen:** echte PGS-Testdaten (kein Encoder/keine Quelle), Kodi-Wiedergabe.
- Stand: Version 3.48.0.0, `1Ausgabe\mkv2mp4_v3.48.exe`; lokaler Commit, gepusht.

### v3.49 — Forced Subtitles: Auslöser, Freigabe, Warnhinweise (FIX-035)

- **A01:** `ForcedBild` löst jetzt für **jede** inkompatible bildbasierte Untertitelspur aus
  (Track-Flag, Spurtitel-Verdacht oder nicht abschließend prüfbar). Der Dialog nennt den
  Nachweisstatus je Spur. Bewusst abgewählte Forced-Spuren werden im Protokoll dokumentiert.
- **A02:** `_forcedFreigabe` wird auch beim Spurauswahl-Direktstart zurückgesetzt; sie gilt für
  genau einen Lauf. Neu: `_forcedFrageOffen` verhindert, dass der Abschluss während der offenen
  Abfrage läuft (vorher fehlten Warnhinweis und Zählung „übersprungen“).
- **A03:** `HinweisAuswahl` hängt `Job.ForcedWarnung` an; Fertig- und Übersprungen-Zeilen nennen
  die ausgelassenen Forced-Spuren; übersprungene Dateien zählen nicht als fertig.
- **A04:** `forced_subs_only` untersucht (`pgssubdec.c`: Bit `0x40` je Composition Object,
  Option filtert nur die Palette, nicht die Frame-Ausgabe). Keine zuverlässige CLI-Erkennung ohne
  eigenen Decoder-Durchlauf → konservative Abfrage bleibt.
- **A05:** Echte PGS-Testdaten synthetisch erzeugt (normale + erzwungene Einblendung, MKV mit/ohne
  Track-Flag); Stapelstart, Spurauswahl, Nachzügler, „Nein“/„Ja“, zweiter Lauf und Text-Forced
  praktisch geprüft.
- Stand: Version 3.49.0.0, `1Ausgabe\mkv2mp4_v3.49.exe`; lokaler Commit, gepusht.

### AUDIT-002 (2026-12-04) — risikoorientiertes Vollaudit

- **Umfang:** 55 Prüfpunkte; 29 bestanden, 16 Befund, 9 teilweise, 1 nicht prüfbar (Kodi).
- **Befunde:** 14 eigenständige (5 × P2, 6 × P3, 3 × P4), kein P0/P1.
  - P2: Temp-Rest nach Abbruch; doppelte Einreihung über die Spurauswahl (Doppelstart,
    ungezählter Fehler); beschädigte Quelle als „Fertig“ ohne sichtbaren Hinweis; zweiter
    Forced-Dialog bei offener Abfrage; Direktstart während des Einlesens.
  - P3/P4: Prüf-Codec bei Konvertierung, UT-Extraktion-TOCTOU, Schließen mit zwei Klicks,
    Doku-Widersprüche, toter `Aufraeumen(Job)`, Timeout-Restrisiko, Quoting-/Log-Härtung,
    Wartbarkeit der 4.972-Zeilen-Datei.
- **AUDIT-001:** sieben von acht Befunden behoben; AUD-006 (README-Fortschritt) offen.
- **Vorbefunde V01–V04:** alle bestätigt (V01 P3, V02 P2, V03 P2, V04 P3).
- **Kontrollbuild:** isoliert in `%TEMP%`, 730.112 B, 3.49.0.0; `1Ausgabe` unverändert.
- **Duplikation:** 0 Klone.
- Dokumente: `MKV-MP4-AUDIT-002-CHECKLISTE.md`, `MKV-MP4-AUDIT-002.md`.
- Stand: Version 3.49.0.0, Auditdokumentation committet; **keine Codeänderung**.

### v3.50 — FIX-036: Befunde aus AUDIT-002

- **A01:** Temporäre Ausgabe an den Task gebunden (lokaler Pfad, eindeutiger Name); Löschung nach
  Abbruch unabhängig von `_laufId`; Prozessstart nach Abbruch verhindert. Untertitel-Extraktion
  schreibt in eine eigene Temp-Datei und stellt sie ohne Überschreiben bereit (`File.Move`,
  fortlaufende Nummerierung); Fehler löschen nur die eigene Temp.
- **A02:** `Einreihen()` mit Duplikatschutz; `StarteNaechsten` überspringt aktive/fertige Jobs;
  `SpurenWaehlen` ist während des Einlesens und für laufende Jobs gesperrt; `_forcedFrageOffen`
  verhindert verschachtelte Forced-Dialoge.
- **A03:** Prüfung erwartet bei konvertierten Untertiteln `mov_text`; Dauerprüfung nur über Video/
  Ton; Prüfbefund wird als Hinweis am Job und in der Abschlussmeldung („N mit Pruefwarnung“)
  sichtbar; bei vorhandener MP4 verhindert ein Prüfbefund den stillen Ersatz.
- **A04:** Forced-Abfrage gilt für **alle** inkompatiblen Untertitelspuren mit Forced-Flag oder
  Verdacht (nicht nur Bildformate); bildbasierte Spuren ohne Flag bleiben konservativ.
- **A05:** Inaktivitäts-Watchdog für den Remux (10 min ohne Fortschritt), 15-min-Limit für die
  Untertitel-Extraktion; Schließen während eines Laufs beendet die App nach dem Abbruch ohne
  zweiten Klick.
- **A06:** `Aufraeumen(Job)` entfernt; `Helfer.Q` maskiert Backslashes vor Quotes; Protokoll
  fortschreibt nur tatsächlich geschriebene Zeilen.
- **A07:** README DE/EN/RU, AGENTS.md (Release nur mit Freigabe), HANDOVER und AGENT_STATUS auf
  v3.50; Auditdokumente anonymisiert und A03.4/A07.2 korrigiert.
- **Nachweise:** 12er-Stapel ohne Doppelstart (12×1), Abbruch ohne Temp-Rest bei unveränderter
  MP4, beschädigte Quelle mit sichtbarer Prüfwarnung, Forced-SRT ohne falsche Codec-Warnung,
  PGS-Abfragen unverändert, Hänger-Test (Testbuild 5 s) mit Fehler statt Hänger.
- Stand: Version 3.50.0.0, `1Ausgabe\mkv2mp4_v3.50.exe`; Commit und Push auf `main`.

### v3.51 — FIX-037: Restkorrekturen aus FIX-036

- **A01:** `StarteNaechsten` bindet die Lauf-ID bei der Übergabe und übergibt sie an
  `Arbeite(j, lauf)`; alte Tasks werden keinem neuen Lauf zugeordnet. Die task-eigene Temp wird
  im `finally` unabhängig von der Lauf-ID entfernt; Prozessstart nach Abbruch wird vor
  `StarteFfmpeg` geprüft.
- **A02:** `Job.PruefWarnung` wird vor jedem Vorgang zurückgesetzt (Starten + Arbeite); nur das
  aktuelle Prüfergebnis wird angezeigt/gezählt. Zusätzlich: Fehler-Jobs mit vorhandener MP4
  erhalten die Überschreibfreigabe (erneute Verarbeitung nach Prüfbefund).
- **A03:** `StarteFfmpeg` begrenzt Prozessende (5 s) und stderr-Auswertung (2 s); die
  Untertitel-Extraktion nutzt `-progress` und einen Inaktivitäts-Watchdog (10 min) statt eines
  Gesamtlimits. Der Remux-Watchdog bleibt.
- **A04:** Risikoeinstufung von Agent A in `MKV-MP4-AUDIT-002.md` dokumentiert: AUD2-007 als
  **P0-Risiko** (potenzieller Datenverlust, kein reproduzierter Verlust), AUD2-002/003/005 als P1,
  übrige P2/P3/P4; Behebungsstand getrennt geführt.
- **Nachweise:** Abbruch während Remux + sofortiger Neustart (keine Temp, ein Start pro Lauf),
  erneute Verarbeitung nach Prüfbefund ohne alte Warnung, UT-Hänger (Testbuild 5 s) und
  Remux-Hänger, WM_CLOSE ohne zweiten Klick.
- Stand: Version 3.51.0.0, `1Ausgabe\mkv2mp4_v3.51.exe`; Commit und Push auf `main`.

### v3.52 — FIX-038: Task- und Überschreibsicherheit

- **A01:** `Arbeite` prüft die Gültigkeit **vor** der ersten Analyse und vor jeder Änderung
  gemeinsamer Job-Daten. `StarteFfmpeg`/`ExtrahiereUntertitel` starten und registrieren den Prozess
  im selben `_prozessLock`, das `Abbrechen` beim Beenden hält. Veraltete Tasks starten weder
  Analyse noch Prozess.
- **A02:** Dateimerkmale werden **vor** der Überschreibabfrage erfasst; die Freigabe gilt nur für
  die konkreten, abgefragten Zieldateien. Während der Abfrage neu entstandene oder veränderte
  MP4s werden ohne erneute Freigabe nicht ersetzt (Warnung im Protokoll).
- **Nachweise:** Verzögerter Task-Start (Testbuild 3 s) mit Abbruch/Neustart: ein Start, 0 Temp.
  Überschreibabfrage: neue ovB.mp4 und geänderte ovA.mp4 SHA-256 unverändert; reguläres
  Überschreiben funktioniert.
- Stand: Version 3.52.0.0, `1Ausgabe\mkv2mp4_v3.52.exe`; Commit und Push auf `main`.

### v3.53 — FIX-039: Task-Isolation und Überschreibfreigabe

- **A01:** `_laufLock` serialisiert Laufwechsel und Job-Daten-Änderungen. `Arbeite` setzt `j.Dauer`,
  `j.Temp`, `j.PruefWarnung`, Status und Hinweis nur bei gültigem Lauf unter dem Lock; Prozessstart
  bleibt unter `_prozessLock`; Bereitstellung läuft unter `_laufLock`.
- **A02:** `Job.UeberschreibLauf` bindet die Freigabe an den Lauf; `Bereitstellen(j, temp, lauf)`
  prüft Lauf und Merkmale. Stapelstart, Spurauswahl-Direktstart und Abbruch setzen frühere
  Freigaben zurück.
- **Nachweise:** Abbruch während Dauerermittlung und Prüfung (Testbuild 3 s) mit Neustart, 0 Temp,
  0 verwaiste Prozesse; Freigabeübernahme über die Spurauswahl verhindert (`gross.mp4` SHA-identisch);
  reguläres Überschreiben und Überschreibschutz weiterhin funktionsfähig.
- Stand: Version 3.53.0.0, `1Ausgabe\mkv2mp4_v3.53.exe`; Commit und Push auf `main`.

### v3.54 — FIX-040: Hintergrundtasks vollständig absichern

- **LaufKontext:** Jeder Lauf bündelt Prozesse, Abbruchflag und Tasks. `Starten`/Direktstart
  erzeugen ihn; `Arbeite` meldet sich an/ab. Alle FFmpeg-/FFprobe-Starts (`Helfer.Run`, `Probe`,
  `DauerErmitteln`, `SpurDauer`, `StarteFfmpeg`, `ExtrahiereUntertitel`, `ZaehlePakete`) laufen über
  `kontext.Starten`; nach Abbruch startet kein Prozess mehr.
- **Bereinigung:** `Abbrechen` wartet asynchron auf das Task-Ende; `AbbruchAbschliessen` setzt die
  UI erst danach zurück und gibt den Neustart frei. `OnClosing` schließt erst nach der Bereinigung.
- **Nachweise:** Abbruch während Dauerermittlung, Prüfung und unmittelbar vor ffprobe (Testhaken),
  jeweils mit Neustart; Programmende während Remux, Prüfung und hängender Untertitelextraktion;
  0 verbliebene Prozesse/Temp; Überschreibfreigabe unverändert.
- Stand: Version 3.54.0.0, `1Ausgabe\mkv2mp4_v3.54.exe`; Commit und Push auf `main`.

### v3.55 — FIX-041: LaufKontext korrekt abschließen

- **A01:** Task wird vor `Task.Run` am Kontext angemeldet; Abmeldung genau einmal im
  `Arbeite`-`finally` (auch bei frühen Returns/Ausnahmen) oder im Übergabe-catch.
- **A02:** `finally` löscht zuerst die Temp, stößt die UI-Arbeit per `BeginInvoke` an und meldet
  erst danach den Task ab. Keine Temp-Löschung mehr im UI-Thread.
- **A03:** `AbbruchWarten` prüft `IstBeendet` in 5-s-Intervallen und zeigt „Bereinigung läuft“;
  kein Erfolgs-Limit mehr. `AbbruchAbschliessen` gibt Neustart/Programmende erst bei beendetem
  Kontext frei. `_abbruchLaeuft` verhindert Mehrfachabschlüsse; `Abschluss` ist während des
  Abbruchs gesperrt.
- Stand: Version 3.55.0.0, `1Ausgabe\mkv2mp4_v3.55.exe`; Commit und Push auf `main`.

### v3.56 - FIX-042: beschädigte TS-Quellen umwandeln

- **Symptom:** Als `.mkv` benannte MPEG-TS-Quelle mit AAC brach mit `sample rate not set` ab.
- **Ursache:** AAC-Parameter erscheinen erst nach mehreren Sekunden (Voreinstellung 5 s); außerdem
  beschädigte TS-/AAC-Pakete, die den Muxer mit `Error parsing ADTS frame header!` beenden.
- **Änderung:** `StarteFfmpeg` nutzt `-analyzeduration 30M -probesize 20M -fflags +discardcorrupt`
  vor `-i`. Weiterhin `-c copy`, kein Neukodieren.
- **Nachweis:** Gemeldete Datei: `Fertig: 1`, `Fehler: 0`, MP4 mit h264 + AAC 48 kHz stereo;
  Prüfwarnung `Dauer weicht ab: 6096 ↔ 6446,666333` (Zeitstempelsprünge der Quelle). Regression
  `fix036a` unverändert grün.
- Stand: Version 3.56.0.0, `1Ausgabe\mkv2mp4_v3.56.exe`; Commit und Push auf `main`; kein Release.

### v3.57 - FIX-043: Dauerprüfung einseitig

- **Symptom:** Beim Überschreiben einer vorhandenen MP4 wurde die (vollständige) Ausgabe wegen
  `Dauer weicht ab: 6096 ↔ 6446,666333` als Fehler verworfen.
- **Ursache:** `PruefePakete` verglich die Dauer symmetrisch; die TS-Quelle gibt 6096 s an,
  ihre Zeitachse ist wegen Zeitstempelsprüngen 6446,67 s lang.
- **Änderung:** Nur eine kürzere Zieldauer bleibt eine Abweichung; eine längere wird als INFO
  protokolliert (`Zieldauer ueber Quellangabe … - kein Verlust`). Paketprüfung unverändert.
- **Nachweis:** Gemeldete Datei mit vorhandener MP4 + Überschreiben: `Fertig: 1`, `Fehler: 0`;
  `kaputt.mkv` weiterhin Prüfwarnung; Überschreibschutz bei echter Abkürzung unverändert.
- Stand: Version 3.57.0.0, `1Ausgabe\mkv2mp4_v3.57.exe`; Commit und Push auf `main`; kein Release.

### v3.58 - FIX-044: unvollständige Prüfungen ausweisen

- **Befund:** Die Quellpaketzählung endete bei der gemeldeten Datei nach 2,1 % (64,3 MB von 3,07 GB)
  mit `max resync size reached` — ffprobe lieferte aber Exitcode 0; stderr wurde nicht ausgewertet.
  Der Vergleich 3.139 → 143.014 Pakete galt dadurch fälschlich als „kein Verlust“.
- **Änderung:** `ZaehlePakete` wertet stderr aus und meldet die Zählung als unvollständig.
  `PruefePakete` unterscheidet nachgewiesene Abweichung (blockiert Ersetzen) von unvollständiger
  Prüfung (Hinweis, MP4 wird bereitgestellt). Dauerangabe-Meldung sachlich korrigiert
  („Dauerangabe der Quelle abweichend“), Paketmeldung „kein Paketverlust“.
- **Nachweis:** Gemeldete Datei mit und ohne vorhandene MP4: `Fertig: 1`, `Fehler: 0` mit Hinweis
  „Prüfung unvollständig“; `kaputt.mkv` weiterhin Prüfwarnung, Überschreibschutz unverändert;
  fehlerfreie MKV ohne Warnung; 12er-Stapel 12×1.
- Stand: Version 3.58.0.0, `1Ausgabe\mkv2mp4_v3.58.exe`; Commit und Push auf `main`; kein Release.

### v3.59 - FIX-045: Zieldatei unabhängig prüfen

- **Befund:** Bei unvollständiger Quellpaketzählung kehrte `PruefePakete` vorzeitig zurück; die
  Zieldatei wurde nicht geprüft.
- **Änderung:** Quellzählung darf scheitern, die Zielzählung läuft trotzdem vollständig. Vergleich
  nur bei zwei vollständigen Zählungen. Zielprüfung fehlgeschlagen → bestehender Integritätsschutz
  (blockiert Ersetzen). Unvollständige Quelle + vollständiges Ziel → Warnhinweis, MP4 wird
  bereitgestellt; INFO `Zieldatei vollstaendig gezaehlt (N Pakete) - Quellvergleich nicht moeglich`.
  Benutzerabbruch bleibt ein Abbruch (kein Prüfhinweis).
- **Nachweis:** Gemeldete Datei: Zielzählung 422.407 Pakete, `Fertig: 1`, `Fehler: 0` mit
  Prüfwarnung; Testbuild `AUDIT_ZIELFEHLER`: Fehler, vorhandene MP4 SHA-256-unverändert;
  fehlerfreie MKV ohne Warnung; `kaputt.mkv`-Schutz unverändert; 12er-Stapel 12×1.
- Stand: Version 3.59.0.0, `1Ausgabe\mkv2mp4_v3.59.exe`; Commit und Push auf `main`; kein Release.

### v3.60 — FEATURE-046: Externe Audiospuren

- **Dialog:** `SpurDialog` (`src/WpfMain.cs:5213`) um „Audiodateien hinzufügen …“ (nativer
  `OpenFileDialog`, Mehrfachauswahl), „Hinzugefügte Spur entfernen“, Herkunft/Sprache/Titel/
  Standard/Laufzeit/Versatz erweitert. Fremde Spuren sind über Dateiname und
  `Audio N [extern: Datei]` von den Hauptspuren getrennt; der Dialog arbeitet auf einer Kopie,
  „OK“ übernimmt, „Abbrechen“ verwirft alles. Der frühere Direktstart nach „OK“ ist entfernt.
- **Analyse:** `AnalysiereAudioDatei` (`src/WpfMain.cs:3994`) bestimmt Container und Audiospuren
  per ffprobe (nicht per Endung), inkl. Sprache, Titel, Kanälen, Bitrate, Laufzeit, Default und
  Kompatibilität. Dateien ohne Audiospur und die Videodatei selbst werden mit Meldung abgewiesen;
  Duplikate (Datei + Streamindex) werden nicht übernommen.
- **FFmpeg:** `ExterneEingaben` (`4155`) erzeugt je ausgewählter externer Spur eine eigene Eingabe
  mit optionalem `-itsoffset`; `Mapping` (`4136`) mappt über Eingabenummer und absoluten
  Streamindex; `Metadaten` (`4169`) setzt Sprache/Titel, `Dispositionen` die Standard-/Forced-Flags.
  Weiterhin `-c copy`, `-map_metadata 0 -map_chapters 0`, kein `-shortest`.
- **Prüfung:** `PruefePakete` (`4334`) liest alle Quellen (Hauptdatei + externe Dateien) und prüft
  Dauer, Codecs und Paketanzahlen je ausgewählter Spur in ihrer tatsächlichen Quelle; der
  Zeitversatz fließt in die erwartete Dauer ein. `ExternePruefen` (`4312`) erkennt vor der
  Verarbeitung entfernte oder seit der Auswahl geänderte Dateien mit Grund.
- **Praxis (Originaldateien des Auftraggebers, unveränderte Kopien):**
  `Affection.mkv` ist tatsächlich MP4 (`mov,mp4,…`) mit h264 1920×816, 24 fps, 5360,000 s, ohne
  Ton; `Affection_A.mkv` ist MP4 mit AAC stereo 44,1 kHz, deu, 5360,023 s. Ergebnis:
  `Affection.mp4`, 1.694.346.068 B, h264 + AAC, 5360,023 s, Sprache deu, beide default, Video- und
  Audio-MD5 Quelle = Ziel (`cd55adec…` bzw. `fd0e1e49…`), MP4-Datum = MKV-Datum. SHA-256 der
  Originale vor/nach identisch (`53D4223C…` / `FF31A4F9…`). 60-s-Dekodierlauf und ffplay 6 s ab
  120 s fehlerfrei; Startzeiten beider Spuren 0,000 s. Screenshots:
  `1Ausgabe\FEATURE-046-Spurdialog.png`, `1Ausgabe\FEATURE-046-Wiedergabe.png`.
- **Regression (kleine Testdateien):** MP3, MKA, audio-only MKV, AC3, zwei Zusatzdateien, MKV mit
  Untertiteln/Kapiteln + AAC, externe MKV mit Video + zwei Tonspuren, Behalten/Ersetzen, Entfernen,
  Duplikatschutz, Abbrechen/erneut Öffnen, kein Autostart, Titel/Sprache/Default, ±500 ms Versatz,
  8-s-Ton zu 5-s-Bild, PCM-WAV inkompatibel, fehlende und geänderte Datei, Abbruch ohne Rest,
  Überschreibschutz, zwei getrennte Jobs, aktive Datei gesperrt, reguläre Konvertierung ohne
  Zusatzdatei. Details: `MKV-MP4-FEATURE-046-CHECKLISTE.md`.
- **Duplikations-Audit:** jscpd 5.4.3 (C#, PowerShell, min-lines 4, min-tokens 60) — Produktivcode
  0 Klone; gesamt 5 Klone, ausschließlich zwischen `legacy/` und `src/` (41 Zeilen, 0,58 %), keine
  neuen Klone im Produktivcode.
- **Einschränkungen:** MP4 speichert keine Spurtitel (UI-Wert wird vom Muxer nicht geschrieben);
  eine einzelne Tonspur ist in MP4 immer Default (Standardwahl wirkt ab zwei Tonspuren); die
  visuelle Bild-Ton-Synchronität wurde nicht durch den Agenten beurteilt (Messwerte, Dauer,
  Paketanzahlen und bitidentische Streams liegen vor).
- **Hinweis EXE-Bestand:** Beim ersten Kompilierlauf wurde `1Ausgabe\mkv2mp4_v3.59.exe`
  versehentlich überschrieben. Sie wurde anschließend aus dem Ausgangscommit `24e2ec8` neu gebaut
  (739.328 B, gleiche Größe); 3.54–3.58 sind unverändert.
- Stand: Version 3.60.0.0, `1Ausgabe\mkv2mp4_v3.60.exe` (769.024 B, SHA-256
  `ACA77395D9A1C9D170D11284D42D64E237E09DBDF81A7F1793DBFFF357EF3929`); Commit und Push auf
  `main`; kein Tag, kein Release.

### v3.61 — FIX-047: Externe Audiospuren absichern

- **A01 Quellenschutz:** Ursache war, dass eine vorhandene Zieldatei nach Freigabe ersetzt wurde,
  ohne zu prüfen, ob sie Quelle desselben oder eines anderen Jobs ist. Neu:
  `Helfer.DateiIdentitaet` (`src/WpfMain.cs:1111`) vergleicht Datenträger-Seriennummer und
  Dateiindex (erkennt Hardlinks/Symlinks/Schreibweisen); `QuellkonfliktePruefen` (2610) sperrt
  betroffene Jobs vor jedem Start, `ZielKonflikt` (2569) prüft auch beim Spurdialog und bei
  nachträglich hinzugefügten Dateien. `LaufKontext.Schuetze/IstQuelle` (1175/1182) schützt alle
  Quellen während des Laufs; `Bereitstellen` (3485) verweigert das Ersetzen einer Quelle **vor**
  jeder Überschreibfreigabe. Dialog prüft eigene Zieldatei beim Hinzufügen und bei OK.
- **A02 Spurbezeichnungen:** Ursache war die Annahme, MP4 könne keine Spurtitel speichern; `title`
  wird von movenc ignoriert. Neu: `Metadaten` (4450) schreibt `handler_name`; `SpurTitel` (4262)
  und `HandlerName` (4255) lesen `title` bzw. eine nicht-generische MP4-`handler_name`.
  Nachweis: `titles.mp4` mit `KommentarDE`, `KommentarEN`, `ExtTitelNeu` (extern bearbeitet) und
  `VideoHandler`; `h.m4a` mit `HandlerX` wird als „Audio 1 (HandlerX)“ angezeigt und gespeichert.
- **A03 Dialog/Warteschlange:** Ursache war der modale Dialog mit verschachtelter
  Dispatcher-Schleife: Ein fertig werdender Job konnte den bearbeiteten Job aus der Warteschlange
  starten. Neu: `_spurenBearbeitet`, `WarteschlangeEntfernen` (2878), Entfernen vor dem Dialog,
  Wieder-Einreihen nach OK/Abbrechen, Sperre in `StarteNaechsten` (`Starten` springt bei offenem
  Dialog ab). Nachweis: A (1,5 GB) läuft, B-Dialog offen, A fertig → B bleibt „Wartet“, kein
  `b.mp4`; OK startet nicht (Lauf beendet); „Start“ konvertiert B. Aktive Datei gesperrt,
  Abbrechen verworfen, frischer Job ohne Autostart.
- **Regression:** Reale Kopien `Affection.mkv` + `Affection_A.mkv` → `Affection.mp4`, 5360,023 s,
  Video/Audio-MD5 identisch (`cd55adec…` / `fd0e1e49…`), deu, default. Drei interne + eine externe
  Tonspur verlustfrei; +500 ms (Audio-Start 0,479 s); Kapitel 2 und Forced `mov_text`
  (`forced=1`) erhalten; Sprach-Tags/default unverändert.
- **Duplikations-Audit:** jscpd 5.4.3 (C#, PowerShell, min-lines 4, min-tokens 60) —
  Produktivcode 0 Klone; keine neuen Duplikate.
- **Einschränkung:** Der Fall „externe Quelle wird erst während eines laufenden Ziel-Remux
  hinzugefügt“ wurde nicht in Echtzeit reproduziert; der Schutz in `Bereitstellen` ist vorhanden.
- **EXE-Bestand:** Beim ersten 3.61-Build wurde `1Ausgabe\mkv2mp4_v3.60.exe` überschrieben
  (build.ps1 nutzt `version.txt`). 3.60 wurde aus Commit `0eb44dc` neu gebaut, gleiche Größe
  769.024 B, SHA-256 `7E2CEA06…` (vorher `ACA77395…`); 3.54–3.59 unverändert.
- Stand: Version 3.61.0.0, `1Ausgabe\mkv2mp4_v3.61.exe` (775.680 B, SHA-256
  `1CA10A2FB3D929866A73801F8A27771B4937F7EBA2A46F41F6D4577459E67B90`); Checkliste
  `MKV-MP4-FIX-047-CHECKLISTE.md`; Commit und Push auf `main`; kein Tag, kein Release.

### v3.62 — FIX-048: Dynamischer Quellenschutz und sichere Buildablage

- **A01 Ursache:** Quellenschutz war ein Check-then-act: `IstQuelle` prüfte, danach konnte eine
  neue Quelle registriert werden, bevor `File.Replace` lief. Außerdem wurde eine im Spurdialog
  ausgewählte Datei erst bei OK registriert; während Auswahl/Analyse/Bestätigung konnte ein aktiver
  Job sie ersetzen. Ein aktives Ziel war nicht bekannt.
- **A01 Korrektur:** `LaufKontext` führt jetzt getrennte Mengen für feste Quellen, Reservierungen
  und aktive Ziele. `Reserviere` (1203) prüft aktive Ziele und reserviert ab der Dateiauswahl;
  `ReservierungFreigeben` (1217) / `ReservierungUebernehmen` (1230) verwalten die Sitzung;
  `ZielAnmelden/Abmelden` (1245/1257) markieren das Ziel eines laufenden Jobs.
  `BereitstellenGeschuetzt` (1299) prüft Quellen/Reservierungen und führt die Bereitstellung im
  **selben** kritischen Abschnitt aus; `Bereitstellen` (3634) nutzt diesen Pfad. `StarteNaechsten`
  blockiert Ziele, die reserviert sind oder von einem anderen Job erzeugt werden;
  `QuellkonfliktSetzen` (2710) prüft zusätzlich Reservierungen/aktive Ziele; `SpurenWaehlen`
  (5154) und `SpurDialog` (5683, `AudiodateienHinzufuegen` 5950) reservieren/freigeben/übernehmen.
  Keine Sperre während Remux/ffprobe; nur kurze Identitäts-/Rename-Operationen.
- **A01 Nachweis:** 10,2-GB-Remux (`big2.mkv` → `big2.mp4`, `-ueberschreiben`, 1 parallel). Während
  des Remux im B-Dialog `big2.mp4` als externe Quelle gewählt: abgewiesen mit „Diese Datei ist
  gerade Zieldatei eines laufenden Jobs …“, keine Zeile hinzugefügt. Danach A abgebrochen:
  `big2.mp4` SHA-256 vor/nach identisch (`FF31A4F9…`), keine Temp-Reste. Eine sichere Quelle
  (`safe.mka`) wurde im selben Dialog akzeptiert (2 Zeilen).
- **A02 Ursache:** `build.ps1` kopierte mit `Copy-Item -Force` in `1Ausgabe` und konnte vorhandene
  EXEs überschreiben; Kollisionen wurden erst nach dem Build bemerkt.
- **A02 Korrektur:** Kollisionsprüfung für `dist` **und** `1Ausgabe` vor jeder Änderung; Abbruch
  mit Pfad und Hinweis. `-Version` muss zu `version.txt` passen; EXE-Name und Assembly-Version
  werden geprüft. Kompilierung in eine temporäre Datei, atomarer Move erst nach Erfolg; `-Test`
  schreibt ausschließlich nach `dist\test\…_test.exe`, nie nach `1Ausgabe`. Regeln in `AGENTS.md`
  und README DE/EN/RU.
- **A02 Nachweise:**
  - Build mit vorhandener 3.61: Abbruch vor Schreibzugriff; alle `1Ausgabe`-Hashes unverändert.
  - Build mit vorhandener 3.62: Abbruch; alle Hashes unverändert.
  - `-Version 3.61` bei `version.txt` 3.62: Abbruch wegen Inkonsistenz; keine Änderung.
  - Testbuild 3.62: `dist\test\mkv2mp4_v3.62_test.exe`, `1Ausgabe` unverändert.
  - Release-Build 3.62: erfolgreich, 780.288 B; ältere EXEs 3.54–3.61 SHA-identisch.
- **Regression 3.62:** Reale Kopien `base.mkv` + `a1.mkv` → `base.mp4`, 5360,023 s, Video-/Audio-
  MD5 identisch; A02 `titles.mp4` mit `KommentarDE`, `KommentarEN`, `ExtTitel`; kein Autostart.
  A03-Warteschlange/Dialog aus v3.61 unverändert (Regression dort belegt).
- **Duplikations-Audit:** jscpd 5.4.3 — Produktivcode 0 Klone; Gesamtrepo 5 Klone ausschließlich
  `legacy/` ↔ `src/` (41 Zeilen, 0,53 %).
- Stand: Version 3.62.0.0, `1Ausgabe\mkv2mp4_v3.62.exe` (780.288 B, SHA-256
  `DB8BF53F38DE0A930A86F86599DB52E712CB8C1641F7040F8BB6E8CFE74C94C6`); Checkliste
  `MKV-MP4-FIX-048-CHECKLISTE.md`; Commit und Push auf `main`; kein Tag, kein Release.

### v3.63 — FIX-049: Stabile Datei- und Zielregistrierung

- **Ursache:** `LaufKontext` speicherte Reservierungen/Ziele unter der zum Anmeldezeitpunkt
  berechneten Datei-ID und berechnete die ID bei Freigabe/Abmeldung **neu**. Bei einer zunächst
  nicht vorhandenen MP4 war die Anmeldung ein Pfadschlüssel; nach der Erzeugung lieferte die
  Abmeldung eine Datei-ID und entfernte den Pfadeintrag nicht. Wurde eine reservierte Datei
  zwischen Auswahl und Freigabe ausgetauscht, traf die Freigabe die neue ID nicht. Beides hinterließ
  veraltete Einträge.
- **Korrektur:** Stabile Registrierungsobjekte `QuellReservierung` und `Zielregistrierung`;
  `QuellEintrag` hält Pfadschlüssel **und** Datei-ID. `Reserviere` (1277) gibt einen Token zurück,
  `ReservierungFreigeben`/`ReservierungUebernehmen` (1299/1305) arbeiten ausschließlich mit diesem
  Token. `ZielAnmelden` (1317) liefert einen Token, der an `Arbeite` übergeben und im `finally`
  über `ZielAbmelden` (1328) entfernt wird – unabhängig von zwischenzeitlicher Dateierzeugung oder
  -ersetzung. Trefferprüfung nutzt Datei-ID **oder** Pfad; `BereitstellenGeschuetzt` (1368) prüft beide.
- **Praktische Nachweise (Release 3.63):**
  - Reflection gegen die gebaute EXE: Reservierung vor/nach Dateiaustausch erkannt, per Token
    freigegeben; Übernahme entfernt Reservierung und schützt die Quelle; Ziel vor Neuanlage
    angemeldet, nach Neuanlage erkannt, nach Abmeldung entfernt; aktives Ziel als Quelle
    abgewiesen; Hardlink als Quelle erkannt.
  - GUI: vorhandene MP4 (`xbig2.mp4`) mit Freigabe ersetzt; danach als externe Quelle im Dialog
    akzeptiert (2 Zeilen), keine Meldung „laufender Job“.
  - GUI: `titles.mkv` + `ext.mka` verlustfrei (Video-/Audio-MD5 identisch), `handler_name`
    `KommentarDE`, `KommentarEN`, `ExtTitel`.
  - Der GUI-Test „Ziel war zunächst nicht vorhanden“ war im Testtreiber nicht stabil
    (Dialog-/Timing); die Registrierungssequenz wurde direkt über die gebaute Assembly geprüft.
- **Build:** Abgesichertes `build.ps1` unverändert; Testbuild 3.63 nach `dist\test`, Release 3.63
  nach `1Ausgabe`. 3.54–3.62 SHA-256-unverändert; 3.60 und 3.61 nicht neu gebaut.
- **Duplikations-Audit:** jscpd 5.4.3 — Produktivcode 0 Klone; Gesamtrepo 5 Klone ausschließlich
  `legacy/` ↔ `src/` (41 Zeilen, 0,53 %).
- Stand: Version 3.63.0.0, `1Ausgabe\mkv2mp4_v3.63.exe` (781.312 B, SHA-256
  `7D394FF60A913773DDB2C00A821BDCC1428310C9A6DD75AC0D471FBEB844B99E`); Checkliste
  `MKV-MP4-FIX-049-CHECKLISTE.md`; Commit und Push auf `main`; kein Tag, kein Release.

### v3.64 — FIX-050: Tonspurauswahl und Overlay-Hinweis

- **A01 Ursache:** Bei nicht markierter Datei setzte `SpurenWaehlen` nur die Laufschrift/Statuszeile
  („Bitte zuerst eine Datei …“); das war bei gefüllter Liste kaum sichtbar. Die Datei war eingelesen,
  aber nicht selektiert.
- **A01 Korrektur:** Neuer nicht modaler `Popup`-Hinweis direkt unter `BtnSpuren`; Text
  „Bitte wählen Sie zuerst eine Videodatei aus.“ / „Please select a video file first.“
  (`Texte.HinweisVideoWaehlen`, 282). Aufbau nutzt die vorhandene Overlay-Technik
  (`NeuesOverlay` 2602, `ZeigeOverlay` 2634, `ZeigeHinweis` 2667). `PreviewMouseMove` (1835)
  blendet ihn bei der nächsten Mausbewegung aus; erneuter Klick zeigt ihn erneut. Kein Dialog,
  kein OK, keine Fokus-/Modaländerung.
- **A02:** Buttonbeschriftung exakt „Tonspuren hinzufügen/ auswählen“ (EN „Add/ select audio
  tracks“), Breite 260 (`BtnSpuren`, 1518); Text bei 820 und 760 logisch vollständig sichtbar.
- **A03:** Spurauswahl, externe Dateien, Sprache/Titel/Default/Versatz, OK/Start-Trennung,
  Quellenschutz, Überschreibschutz und Warteschlange unverändert.
- **A04 Nachweise:** Keine Datei → Overlay; Datei eingelesen, nicht markiert → Overlay; Mausbewegung
  → sofort weg; erneuter Klick → wieder da; markierte Datei → Spurdialog; externe Spur
  `ext.mka` hinzugefügt und konvertiert; mehrfaches Abbrechen/Öffnen; Beschriftung bei 760 px
  vollständig. Screenshots `1Ausgabe\FIX-050-Button.png`, `FIX-050-Overlay.png`,
  `FIX-050-Button-760.png`. Englisch per UIA geprüft.
- **Duplikations-Audit:** jscpd 5.4.3 — Produktivcode 0 Klone; Gesamtrepo 5 Klone ausschließlich
  `legacy/` ↔ `src/`.
- Stand: Version 3.64.0.0, `1Ausgabe\mkv2mp4_v3.64.exe` (782.336 B, SHA-256
  `5A2D7F1D0028CA14376FBE40DBD8E0C2482594B67B6DDA5EF550483830BF469C`); Checkliste
  `MKV-MP4-FIX-050-CHECKLISTE.md`; Commit und Push auf `main`; kein Tag, kein Release.

### AUDIT-003 — Vollaudit v3.64 (2026-12-14)

- **Grundlagen:** `MKV-MP4-AUDIT-003.md` (Bericht), `MKV-MP4-AUDIT-003-CHECKLISTE.md` (50 Prüfpunkte:
  22 bestanden, 12 Befund, 14 teilweise, 2 nicht prüfbar). Ausgangscommit
  `0bc45f8f1b945ae57725546387408d953f15f901`; nur Doku geändert, kein Code/keine EXE/keine Version.
- **Befunde (17: 5× P2, 7× P3, 5× P4, kein P0/P1):**
  - P2: **AUD3-001** Zähl-Race bei parallelem Laufabschluss (3 fertige MP4, Log „2 von 3“);
    **AUD3-002** Ordnerscan nimmt `.mkvx`/`.mkv2` mit (Wildcard `*.mkv` unter .NET 4.8);
    **AUD3-010** Drop-Ordnersuche synchron im UI-Thread; **AUD3-011** synchrone Audio-/Dateiinfo-Analyse;
    **AUD3-012** verwaiste `ffprobe`-Prozesse beim Schließen während des Einlesens (praktisch belegt).
  - P3: **AUD3-003** „Fertig (ohne UT)“ trotz enthaltener/exportierter UT; **AUD3-004** Paralleleinstellung
    während des Laufs wirkungslos („Aktiv: 3/1“); **AUD3-005** verworfene Tonspuren ohne Job-Hinweis;
    **AUD3-006** erste UT im MP4 zusätzlich `default=1` (ffmpeg-Muxer); **AUD3-007** EN-Oberfläche im
    Spurdialog/Dateiinfo teilweise deutsch; **AUD3-008** sensible Angaben in `AGENT_STATUS.md`
    (Zeilen 80, 157, 378, 607); **AUD3-009** `HANDOVER.md` veraltet (v3.50/v3.07).
  - P4: **AUD3-013** toter Code/unvollständige UT-Prozessabmeldung; **AUD3-014** `TempLoeschen` ohne
    Retry; **AUD3-015** Add während Einlesen kann verworfen werden; **AUD3-016** `-autostart`-Flag bei
    ungültiger Quelle; **AUD3-017** Portable-/Schreibfehler-Randfälle.
- **Bestätigte Stärken:** Multi-Spur-Remux verlustfrei (Streamhashes Video/Audio identisch), Metadaten/
  Kapitel/Zeitstempel, Forced-SRT→mov_text, UT-Export ohne Überschreiben, externe Tonspuren ohne
  `-shortest`, Hardlink-Quellschutz, Schutz vorhandener MP4, Abbruch ohne Reste (alte MP4 byte-identisch),
  Pause/Fortsetzen/Neustart, Overlay/Button DE/EN, Build-Kollisionswächter.
- **Nachprüfung:** AUDIT-001 alle 8 behoben; AUDIT-002 13 behoben/dokumentiert, AUD2-009 teilweise
  wieder offen (HANDOVER), AUD2-014 dokumentiert.
- **Duplikation:** jscpd 5.4.3 — `src` 0 Klone; Gesamtrepo 5 Klone (46 Zeilen, 0,53 %) nur `legacy/`.
- **Messwerte:** Start 383 ms; 114,8 MB: Remux 0,4 s, Prüfung 0,3 s; 3 parallel × 114,8 MB: 1,41 s,
  max. 141 MB RAM; Audio-Prüfung 82–214 ms.
- **Unverändert:** 13 EXEs byte-identisch (SHA-256), Quellcode/Version unverändert; keine Actions,
  kein Tag/Release/Force-Push. Testreste in `%TEMP%\opencode\audit003` entfernt.

### v3.65 — FIX-051: Fehlerfreier Laufabschluss (AUD3-001)

- **Ursache:** `Arbeite` setzte `JobStatus.Fertig` im Hintergrund-Task, bevor Zeitstempel, UT-Extraktion
  und die UI-Finalisierung (Zählung, `_jobs.Remove`, Statistik) im Dispatcher liefen. `AktiveAnzahl()`
  und `Abschluss()` erkannten nur `Aktiv`/`Pruefung`; dadurch konnte der Abschluss geplant werden,
  bevor alle Jobs finalisiert waren (Log „2 von 3“ bei 3 fertigen MP4).
- **Korrektur (`src/WpfMain.cs`):** `LaufKontext` führt `_offeneFinalisierungen` mit
  `FinalisierungAnmelden()`/`FinalisierungAbmelden()`/`IstAllesFinalisiert`. Anmeldung vor `Task.Run`
  in `StarteNaechsten` (inkl. Fehlerpfad), Abmeldung im `finally` des Dispatcher-Callbacks erst nach
  Slots/Status/Zählung/`_jobs.Remove`/Statistik. Abschlussplanung in `StarteNaechsten` und
  `Abschluss()` nur bei `AktiveAnzahl()==0`, leerer Warteschlange und `IstAllesFinalisiert`.
  Mehrfachabschluss weiterhin über `_laeuft`-Guard; verspätete Callbacks alter Läufe fallen über
  `LaufAktuell(kontext)` heraus und melden nur ihren eigenen Kontext ab. Keine Sleeps, keine
  Prioritätsänderung, keine Änderung an Konvertierung/Quellschutz/Spurauswahl/Oberfläche/Buildskript.
- **Tests (Testbuild + Release-EXE):** 10×3 kurze Parallelkonvertierungen (Testbuild und Release):
  je 3 MP4, 3 Fertigmeldungen, genau 1 Abschluss „3 von 3“ (alle 20 Läufe OK). Kontrollierter
  Delay-Test (temporärer Testbuild mit 2,5 s Verzögerung nach `Fertig` für `slow.mkv`): alter Stand
  „2 von 3“ ohne slow-Fertigmeldung im Log; neuer Stand wartet, „3 von 3“, slow-Fertigmeldung vor
  Abschluss. UI-Test UT-Export + 2 schnelle Paralleljobs: „Untertitel gespeichert“ → „Fertig: ut.mkv“
  → genau einmal „3 von 3“; Logdatei nach SRT gespeichert. Gemischt 2 gute + 1 ohne Videospur:
  „2 von 3 Datei(en) fertig, 1 Fehler“. Pause/Fortsetzen (5/5), Abbruch (0 MP4, 0 Reste, 3× Bereit),
  Neustart (3/3) OK; keine verwaisten Prozesse/Temp-Dateien.
- **Duplikation:** Produktivcode (`src`) 0 Klone; Gesamtrepo 5 Klone (46 Zeilen, 0,52 %), nur `legacy/`.
- **EXE/Stand:** Version 3.65.0.0, `1Ausgabe\mkv2mp4_v3.65.exe` (782.848 B, SHA-256
  `168203FBA5D8899AE19E03C8973D2BC20ADB0F228D403FB7CA691112F7C8BBD6`); 13 vorher vorhandene EXEs
  SHA-256-identisch (inkl. `dist\test\mkv2mp4_v3.65_test.exe` unverändert); Auditbericht
  `MKV-MP4-AUDIT-003.md` um Nachtrag FIX-051 ergänzt. Kein Tag/Release/Force-Push.

### v3.66 — FIX-052: Unbeabsichtigten Autostart verhindern (AUD3-016)

- **Ursache:** Globales Bool `_startNachEinlesen` blieb bei ungültiger Quelle, Fehler oder ersetztem
  Scan stehen und löste bei irgendeinem späteren manuellen Einlesen `Starten()` aus.
- **Korrektur (`src/WpfMain.cs`):** `_startNachEinlesen` → `_autostartEinleseId` (0 = keine Freigabe).
  `Einlesen(bool mitMeldung, bool startNachEinlesen = false)` verwirft am Anfang jede frühere Freigabe
  und bindet eine neue nur bei gültiger Quelle an die neue Einlese-ID; `Loaded` ruft bei `-autostart`
  `Einlesen(false, true)`. `EinleseUebernehmen(..., id)` verbraucht die Freigabe einmalig und startet
  nur bei `_autostartEinleseId == id` und vorhandenen Jobs. Fehlerpfad in `EinleseArbeit`,
  `Abbrechen()` und `OnClosing()` löschen die Freigabe zusätzlich. Keine Änderung an Konvertierung,
  Spurauswahl, Oberfläche, Quellschutz oder Buildskript.
- **Tests (Testbuild 3.66, je 3 Läufe, 15/15 OK):** A ungültige Quelle mit `-autostart` → manuell:
  vor „Start“ 0 MP4/0 Logs, danach genau 1 Lauf „1 von 1“; B laufender 150-Dateien-Autostart-Scan
  durch manuellen Scan eines anderen Ordners ersetzt: vor „Start“ 0 MP4/0 Logs, danach „1 von 1“;
  C gültige Quelle mit `-autostart`: automatisch „1 von 1“; D manuelles Einlesen: vor „Start“
  0 MP4/0 Logs, danach „1 von 1“; E fehlgeschlagener Autostart-Scan (Zugriff verweigert) → manuell:
  vor „Start“ 0 MP4/0 Logs, danach „1 von 1“. Gegenprobe mit Alter EXE 3.65: reproduzierte den
  Fehler (1 MP4/Log vor „Start“). Release-EXE 3.66 Stichprobe A/C OK.
- **Duplikation:** `src` 0 Klone; Gesamtrepo 5 Klone (46 Zeilen, 0,52 %), nur `legacy/`.
- **EXE/Stand:** Version 3.66.0.0, `1Ausgabe\mkv2mp4_v3.66.exe` (782.848 B, SHA-256
  `F7FD7605154ED13042123D7F366A1879C2D18436E76C98A8622754F21B914CB2`); 15 vorher vorhandene EXEs
  SHA-256-identisch; neu zusätzlich `dist\test\mkv2mp4_v3.66_test.exe`; Auditbericht um Nachtrag
  FIX-052 ergänzt. Kein Tag/Release/Force-Push.

### v3.67 — FIX-053: Prozessbereinigung beim Programmende (AUD3-012)

- **Ursache:** `Helfer.Run` startete Analyse-`ffprobe`-Prozesse und registrierte sie erst danach in
  `Helfer.Prozesse`; `OnClosing` beendete diese Liste nicht, wenn kein Konvertierungslauf aktiv war.
  Beim Schließen während des Einlesens blieben `ffprobe` (und Kindprozesse) verwaist.
- **Korrektur (`src/WpfMain.cs`):** `Helfer` hat ein Stopp-Flag (`ProgrammendeEinleiten`,
  `ProgrammendeEingeleitet`); Start und Registrierung erfolgen ohne Laufkontext atomar unter
  `ProzessLock`, mit `ManualResetEventSlim` für das Ende der Liste. `OnClosing` stoppt die
  Audio-Schnellprüfung (`AudioPruefungStoppen`), leitet das Programmende ein und beendet die eigenen
  Prozesse samt Kindprozessen im Hintergrund (`AnalysenBeendenStarten`, `ProzessBaumBeenden`); das
  Fenster schließt erst nach vollständiger Bereinigung automatisch (`VersuchSchliessen`, Zustände
  `_schliessenBegonnen`/`_analyseBereinigungFertig`/`_analyseBereinigungLaeuft`). `AudioStichprobe`
  startet/registriert atomar unter `_pruefProzesse` nur ohne Stopp. `Starten`/`Einlesen` sind während
  des Schließens gesperrt; `Abbrechen()` nutzt für eigene Prozesse `ProzessBaumBeenden`. Keine
  fremden Prozesse, keine Änderung an Konvertierung/Oberfläche/Spurauswahl/Autostart/Buildskript.
- **Tests (Testbuild 3.67, langsame Test-`ffprobe` mit Kind):** Alter Stand 3.66 reproduzierte Waisen
  (App 31284, `ffprobe` 31368, Kind 31768; App 46 ms beendet, beide danach am Leben). Neuer Stand:
  5/5 Schließen während Analyse → Test-`ffprobe`+Kind vorher da, nachher weg, App beendet, je 1 Start;
  Dauern 201–279 ms (PIDs 25788/24620/10412, 7612/37764/29940, 3540/3184/27292, 9320/38668/37004,
  22140/40756/5928). Kontrollierter Start→Registrierungs-Übergang (Testcopy 400 ms im Lock): 0 Waisen
  (295/517 ms). Hintergrundbereinigung mit UI-Testverzögerung (Testcopy 900 ms): `Close()` 3 ms,
  UI-Titel 1 ms, Klick 28 ms, kein neuer Start, Ende nach 1955 ms ohne zweiten Klick. Fremder
  Test-`ffprobe` 4180 + Kind 33616 blieb unbeanstsprucht. Regulär: 3/3 konvertiert; Abbruch 2 großer
  Dateien (0 MP4/Reste) + Neustart 2/2; Schließen während Konvertierung ein Klick, 393 ms, 0 Reste.
  Release-EXE 3.67: Analyse-Schließen 207 ms, Testprozesse 28504/27784 danach weg; Konvertierung 1/1.
- **Duplikation:** `src` 0 Klone (7071 Zeilen); Gesamtrepo 5 Klone (46 Zeilen, 0,51 %), nur `legacy/`.
- **EXE/Stand:** Version 3.67.0.0, `1Ausgabe\mkv2mp4_v3.67.exe` (785.408 B, SHA-256
  `01B740995773D90DA0B20B3ED493251F1D0D887EC9F023D893C9EDD904E1352E`); 18 vorher vorhandene EXEs
  SHA-256-identisch; neu zusätzlich `dist\test\mkv2mp4_v3.67_test.exe`; Auditbericht um Nachtrag
  FIX-053 ergänzt. Kein Tag/Release/Force-Push.

### v3.68 — FIX-054: Prozessbereinigung vervollständigen (AUD3-012 Restrisiko)

- **Ursache:** Beim Schließen während laufender Konvertierung beendete `Abbrechen()` über
  `AudioPruefungBeenden()` den Elternprozess der Audio-Schnellprüfung mit `p.Kill()`, bevor die
  parallele Hintergrundbereinigung `ProzessBaumBeenden` ausführen konnte; deren `HasExited`-Prüfung
  ließ Kindprozesse zurück. Dateiauswahl/Drop konnten über `HinzugefuegtUebernehmen` außerdem
  `_pruefungStopp` zurücksetzen und die Audio-Prüfung während des Schließens neu starten.
- **Korrektur (`src/WpfMain.cs`):** `AudioPruefungBeenden()` beendet bei `_schliessenBegonnen` nur
  noch den Prüflauf und überlässt die Bäume der Hintergrundbereinigung; `Abbrechen()` überspringt
  beim Schließen die konkurrierende Helfer-Liste (Konvertierung weiter über `kontext.Abbrechen()`).
  `AudioStichprobe` nutzt bei Zeitlimit `ProzessBaumBeenden` statt `p.Kill()`. `OnDrop`,
  `DateienHinzufuegen`, `DateienWaehlen`, `OrdnerWaehlen`, `HinzugefuegtUebernehmen`,
  `AudioPruefungEinreihen` und `PruefArbeiterStarten` sind bei `_schliessenBegonnen` gesperrt,
  die Audio-Einreihung zusätzlich bei `_pruefungStopp`.
- **Tests:** Gegenprobe alter Stand 3.67 (Test-`ffmpeg` je mit Kind, Audio-Prüfung + Konvertierung):
  3/3 Audio-Kind verwaist (z. B. App 39792, Audio 18188/39292, Konv. 26188/25180 → Kind 39292
  blieb). Neuer Testbuild 3.68: 5/5 mit gleichzeitiger Konvertierung + Audio-Prüfung, alle 4
  eigenen Prozesse vorher da, nachher weg (App 25076/26632/33192/18524/22116; Bereinigung
  296/265/279/298/351 ms; je 1 Audio- und 1 Konv.-Start). Slow-Cleanup-Testcopy (900 ms):
  `Close()` 2 ms, UI-Titel 29 ms, Klick „Durchsuchen …“ 6 ms ohne Dialog, keine neuen Starts
  (je 1), Ende nach 1145 ms, alle 4 Prozesse weg (App 38496, Audio 664/5884, Konv. 6428/26372).
  Fremder Test-`ffmpeg` 38592/32988 blieb unbeanstsprucht. Schließen beim Einlesen weiter OK
  (SCAN1 4760/26868/17436, 228 ms; SCAN2 31088/24716/23488, 241 ms). Regulär 2/2, Abbruch+Neustart
  2/2. Release-EXE 3.68: Audio/Konv. App 31452, Audio 5504/12160, Konv. 13952/26056, 285 ms, je
  1 Start; Konvertierung 1/1.
- **Duplikation:** `src` 0 Klone (7089 Zeilen); Gesamtrepo 5 Klone (46 Zeilen, 0,51 %), nur `legacy/`.
- **EXE/Stand:** Version 3.68.0.0, `1Ausgabe\mkv2mp4_v3.68.exe` (785.408 B, SHA-256
  `6DB03AA0398F140588ED875AEC6415F005ABA78765A89531A8012D0831544C93`); 21 vorher vorhandene EXEs
  SHA-256-identisch; neu zusätzlich `dist\test\mkv2mp4_v3.68_test.exe`; Auditbericht um Nachtrag
  FIX-054 ergänzt. Kein Tag/Release/Force-Push.

### v3.69 — FIX-055: Dateierfassung und Einlesestabilität (AUD3-002, AUD3-010, AUD3-015)

- **AUD3-002 (Endung):** zentrale Prüfung `IstMkvDatei` (exakt `.mkv`, Gross/Klein egal) in
  `ErzeugeJob`, `DateienHinzufuegenArbeit`, `EinleseArbeit`, `HinzugefuegtUebernehmen` und
  `SucheMkv` (`GetFiles("*")` + Filter statt Wildcard `*.mkv`). Testordner `a.mkv`, `b.MKV`,
  `c.mkvx`, `d.mkv2`, `e.mkv.bak`, `f.mp4`: Ordnerscan, CLI `-dateien`-Liste und asynchroner
  Ordnerpfad ergeben nur `a.mkv`/`b.MKV`; Autostart „2 von 2“ (`a.mp4`,`b.mp4`; `f.mp4` unverändert).
  Release-EXE 3.69 ebenso geprüft.
- **AUD3-010 (asynchrones Drag-and-drop):** `OnDragOver` ohne Dateisystemzugriffe; `OnDrop` leitet
  Rohpfade an `DateienHinzufuegen(pfade, true)` weiter; Klassifikation, rekursive Suche, Analyse und
  Quellenanzeige vollständig in `DateienHinzufuegenArbeit` (Task.Run) mit `CancellationToken`/
  Einlese-ID; `SucheMkv` prüft Abbruch je Verzeichnis/Datei. Dabei aufgefundener WPF-Threadfehler
  (`DependencySource` desselben Threads wie `DependencyObject`) durch eingefrorene `Helfer`-Pinsel
  (`Pinsel(...).Freeze()`) behoben. Testcopy mit 120 ms je Verzeichnis: Scan 4035 ms, UI-Reaktion
  48 ms; Schliessen während Scan 3/3 (UI 24/24/27 ms, Ende 53/46/53 ms, 0 Restprozesse); Schliessen
  während asynchroner Ordnersuche (`-dateien` Ordner) 2/2 (UI 69/30 ms, Ende 72/52 ms).
- **AUD3-015 (konkurrierende Einlesevorgänge):** `_scanCts` + `_einleseId` entwerten alte Scans/
  Zugaben bei Neu-Einlesen, Abbruch und Schliessen; `DateienHinzufuegenArbeit` arbeitet mit
  Generation; `HinzugefuegtUebernehmen(..., id)` dedupliziert über `PfadSchluessel` und merkt
  Zugaben während laufendem Vollscan in `_zusatzPfade`; `EinlesenUebernehmen` führt Scanergebnis
  und diese Zugaben zusammen. `EinleseArbeit` fängt Ausnahmen, setzt `_einleseLaeuft`/Autostart
  zurück und meldet „Fehler beim Einlesen: …“. Tests je 3× (Slow-Testcopy): Datei während Scan
  (extra nach 42–50 ms, Scan nach 3424–3484 ms, final 3 stabil), Ordner während Scan (extra nach
  64–70 ms, Scan nach 3494–3532 ms, final 4 stabil), identische Datei (mehrfach in Liste 3/3 und
  zwei parallele Add-Aufrufe per Testcopy 3/3 → je 1 Zeile), Neu-Einlesen während Scan (BtnNeu
  29–76 ms, fast geladen 422–1126 ms, nach 4,5 s nur f1/f2, 2/2), Dateien während Konvertierung
  (12 grosse parallel 1 + Dateidialog: `.part` beim Hinzufügen da, „13 von 13“, 12+1 MP4, 0 Reste),
  kontrollierte ACL-Ausnahme mit `-autostart` 3/3 (Fehlermeldung, danach manuell ohne Autostart
  „1 von 1“), ungültige Quelle 3/3 OK.
- **Regression:** Pause/Fortsetzen „5 von 5“; Abbruch + Neustart „2 von 2“; Schliessen während
  Konvertierung ein Klick (379 ms, 0 Reste); FIX-051–054-Verhalten erhalten.
- **Duplikation:** `src` 0 Klone (7244 Zeilen); Gesamtrepo 5 Klone (46 Zeilen, 0,50 %), nur `legacy/`.
- **EXE/Stand:** Version 3.69.0.0, `1Ausgabe\mkv2mp4_v3.69.exe` (788.480 B, SHA-256
  `03900A26800896BB6783BAF8CCDC7150CD1F9F515A674133B8AD4967C1F70D15`); 24 vorher vorhandene EXEs
  SHA-256-identisch; fehlerhafter Zwischen-Testbuild entfernt; Auditbericht um Nachtrag FIX-055
  ergänzt. Kein Tag/Release/Force-Push.

### v3.70 - FIX-056: Analyse-Cache, asynchrone Audio-/Dateiinfo-Analyse (AUD3-011, AUD3-015-Rest)

- **A01 Mehrfachanalysen:** `AnalyseCacheEintrag`/`_analyseCache`/`_analyseInFlight` (1799 ff.);
  `ErzeugeJob` (2205) prüft Pfadschlüssel + Größe + MTimeUtc, führt gleichzeitige identische
  Anfragen per `Monitor.Wait`/`PulseAll` zusammen, liefert `Spur.Kopie()` (158); geänderte Dateien
  werden neu analysiert, `Analysiere` (4966) liefert die Containerdauer in derselben Abfrage
  (`:format=duration`, `Job.Dauer`). Tests: erneutes Hinzufügen einer erfassten Datei = 0 neue
  ffprobe-Starts, 1 Zeile; paralleler Ordnerscan + `-dateien` derselben Datei (1300 ms Delay) =
  1 Stream- + 1 Chapter-Start, 1 Zeile; geänderte MKV (3 s, 2 Audiospuren) = 1 neuer Stream-Start,
  sichtbarer Job ersetzt (2 Audiospuren), UI-Reaktion 53 ms.
- **A02 AUD3-015-Rest:** `_zusatzJobs` (2704) merkt auch historische, aus `_jobs` ausgeblendete
  `_alleJobs`-Einträge; `HinzugefuegtUebernehmen` (2486) ersetzt historische/geänderte Einträge
  durch die frische Analyse (keine Duplikate); `EinlesenUebernehmen` (2808) führt Scan- und
  Zusatzjobs zusammen; `AufUi` (2470) verschluckt echte Fehler nicht mehr. 3×: fertige Datei
  (MP4 vorhanden) aus Ordner A, neuer Scan Ordner B (1500 ms Delay), Zugabe während des Scans
  (nach 1,85–1,96 s sichtbar) → Endliste `v1.mkv,v2.mkv,v3.mkv`, 0 neue Stream-/Dauer-ffprobes
  für v1, `v1.mp4` unverändert; bewusstes Neu-Einlesen ohne Zugabe → nur `v2,v3`.
- **A03 externe Audiodateien:** `AudiodateienHinzufuegen` (6875) startet nur noch
  `AudioAnalyseArbeit` (6924) per `Task.Run`; Reservierung/`_analyseLaufend` unter `_analyseLock`;
  `AnalysiereAudioDatei` (5091) mit `CancellationToken` in `Helfer.Run` (1091: 150-ms-Poll,
  `ProzessBaumBeenden`); `_audioCache` je Größe/MTime; `AufDialogUi` (6858) wirft echte Fehler
  weiter; `ReservierungenAktualisieren` (7189) beachtet laufende Analysen; `Fortfahren` (7232)
  blockiert bei `_audioAnalyseAktiv`; `OnClosed` (7335) setzt `_dialogGeschlossen`, cancelt das
  CTS und gibt Reservierungen frei; `Text`-Meldungen für Analyse/Fehler/Unvollständig (446–455).
  Tests: Mehrfachauswahl a1.m4a+a2.mp3+a3.flac 3× (BtnOk sofort deaktiviert, „Audiodateien werden
  analysiert …“, 3 Spuren, 3 Stream-Analysen; MP4 mit 4 Audiospuren: ger/eng/spa, handler_name
  TestA1/TestA2/TestA3, Default 1/0/0, Versatz +250 ms → Start 0,22678 s, −120 ms → Dauer 1,88 s);
  fehlerhafte `defekt.mp3` 3× (Meldung „Audiodatei nicht lesbar …“, BtnOk frei, keine
  Teilübernahme; reparierte Datei → 1 Neuanalyse, „1 Audiospur hinzugefügt“); Abbruch während
  4-s-Analyse 3× (Dialog zu 133–155 ms, ffprobe weg 139–148 ms, 0 späte Übernahmen, erneutes
  Hinzufügen OK); Dialog schließen 3× (79–104 ms, ffprobe weg, 0 späte Übernahmen, App läuft);
  Programm schließen 3× (1310–1314 ms, 0 Reste); langsame Analyse 5,0 s (UI-Toggle 5,6 ms, OK
  deaktiviert, Mausklick blockiert); aktives Ziel `ziel.mp4` im Dialog abgewiesen, nach Job-Ende
  als externe Spur verwendbar (1 Analyse-Start).
- **A04 Dateiinformationen:** `DateiInfoZeigen` (6250) → `DateiInfoArbeit` (6279) per `Task.Run`;
  Info-Cache `_infoCache`; Job-Spuren + `Job.Dauer` ohne neue ffprobe; `_infoAnfrageId`,
  Auswahlvergleich und `_schliessenBegonnen` verwerfen veraltete Ergebnisse; Dateiänderung wird
  erkannt. Tests: MP4-Info mit 1600 ms Delay je ffprobe: 4301–4359 ms, korrekter Inhalt
  („Laufzeit: 00:00:02“, Video/Audio), UI-Reaktion (Protokollfenster) 149–162 ms, 1 Stream-Analyse
  (2 ffprobe, kein 3. für Dauer); 2. Aufruf 0 ffprobe, gleicher Inhalt; MKV-Info 0 ffprobe;
  Dateiwechsel während MKV-Neuanalyse → kein Info-Fenster; Programm schließen während Info-Analyse
  3× (262–338 ms, 0 Reste); fremder `ffprobe`-Prozess überlebte App-Schließen, 0 eigene Reste.
- **Regression FIX-051…055:** Regelbetrieb 2 + während Konvertierung hinzugefügte Datei →
  „3 von 3 Datei(en) fertig“, 0 `.part`, Quellen unverändert, Dateidatum übernommen; Autostart
  „1 von 1“; neue Einlese-Anforderung verwirft Autostart (manueller Start OK); Filter
  `gut.mkv,gross.MKV,tief.mkv`; Schließen während Konvertierung/Prüfung 438 ms, 0 Reste; Abbruch
  + Neustart „2 von 2“.
- **Duplikation:** jscpd 5.4.3 — `src` 1 Klon (14 Zeilen, 0,18 %, zweifache Aktualitätsprüfung in
  `DateiInfoArbeit` 6376–6389/6432–6445); Gesamtrepo 6 Klone (60 Zeilen, 0,61 %), davon 5 in
  `legacy/`. Der neue Klon in `WpfMain.cs` bleibt in 3.70 (Zusammenziehen für Folgeversion
  vorgemerkt).
- **Prüfgrenzen:** Kontrollierte ffprobe-Wrapper-Delays statt echter Netzwerkmedien; UI-Automation
  per UIA/Win32 in `%TEMP%`; `AufUi`-Fehlerpfad nur per Code geprüft (nicht provoziert).
- **EXE/Stand:** Version 3.70.0.0, `1Ausgabe\mkv2mp4_v3.70.exe` (801.280 B, SHA-256
  `FFEA3B3C6965B0DD5ED116C17551B9D3D1610A58093D58D6773EC3347A9A3F55`); 33 vorher vorhandene EXEs
  SHA-256-identisch; `dist\mkv2mp4_v3.70.exe` identisch; Release-Smoke mit externer Spur OK;
  Auditbericht um Nachtrag FIX-056 ergänzt. Kein Tag/Release/Force-Push.

### v3.71 - FIX-057: Cache-Konsistenz, Dateiänderungen, Info-Cache, sichere Reservierungsfreigabe (AUD3-011, AUD3-015)

- **A01 fehlerhafte Cache-Einträge:** Nur erfolgreiche Analysen werden gecacht
  (`AnalyseCacheEintrag` 1858, `_audioCache`); `AnalyseLauf` 1868 veröffentlicht Ergebnis/Fehler
  unter Lock, gleichzeitige Anfrager teilen es, spätere Versuche starten neu; `altFehler` 2679
  ersetzt Fehler-Jobs auch bei gleicher Größe/MTime. Tests: MKV-/Audio-Fehler injiziert →
  Wiederholung unverändert erfolgreich (MKV 1 Stream+Kapitel, Audio 1 Analyse, Spuren im Dialog),
  dritter MKV-Add 0 ffprobe; paralleler Scan+Add mit Fehler: 1 Fehlstart, 0 parallele
  Erfolgsstarts, danach erfolgreich; keine Fehler im Cache.
- **A02 Dateiänderung während Analyse:** `Helfer.DateiZustand`/`DateiNochUnveraendert` 1323/1338
  außerhalb der Cache-Sperre; Prüfung vor/nach MKV- und Audioanalyse; MKV verwirft und
  analysiert max. 2× (`AnalyseDateiGeaendert` 456), Audio verwirft und meldet
  (`AudioDateiGeaendert` 461), kein Cache. Tests: MKV während Versuch 1 geändert → 2 Stream-
  und 2 Kapitel-Starts, Job mit Version C (3 Audiospuren), danach Cache 0 Starts; zweimal
  geändert → nach 2 Versuchen Fehler, Folgeversuch erfolgreich (1 Audiospur); Audio während
  3200-ms-Delay ersetzt → Meldung „geändert oder entfernt“, 0 Spuren, danach 1 Analyse erfolgreich.
- **A03 Info-Cache:** `InfoCacheEintrag` 1889 nur physische Daten; `DateiInfoText` 6474 baut den
  Text je Anfrage aus aktuellen Job-Spuren; `DateiInfoArbeit` 6508 nutzt Job-Spuren/Cache/Analyse.
  Test: externe `ext.m4a` mit ger/Default/Versatz 250 → Info „Deutsch … [Standard] [Versatz
  250 ms]“, Sprachwechsel auf eng/Default aus/Versatz −75 → „Englisch … [Versatz -75 ms]“,
  Abwahl → „(abgewählt)“, Entfernen → ohne `ext.m4a`; stets 0 ffprobe. MP4-Info 2 ffprobe
  (2998 ms mit Delay), 2. Aufruf 0 ffprobe, gleicher Inhalt.
- **A04 Reservierungen/Analyseende:** `_dialogQuellen` 1843 + `QuellschutzSitzung` 1377;
  `AnalyseBeendetAufraeumen` 7315 gibt erst nach Task-/Prozessende frei; `OnClosed` 7566 nur
  ohne aktive Analyse sofort; Prüfungen in `Starten` 3674, `QuellkonfliktSetzen` 3496,
  `StarteNaechsten` 3848; `ReserviertBlockiert` 760/6316; `OnClosing` 6657 schließt modalen
  Spurdialog asynchron; `Helfer.Run` 1170 kein doppeltes taskkill beim Programmende. Test 3×:
  Dialog zu nach 99–101 ms, Zielstart-Klick 138–152 ms, Task-/Prozessende 311–605 ms; während
  der Analyse blockiert (0 Parts, `aud.mp4` unverändert, Protokoll „Ziel ist reservierte
  Quelle“), nach Prozessende Zielstart erfolgreich (`aud.mp4` neu, 0 Reste).
- **Reaktivität:** Audio-Slow 5089 ms/UI-Toggle 6,4 ms (FIX-056: 5020/5,6 ms); Info 4288 ms/UI
  150,6 ms (FIX-056: 4301–4359/149–162 ms). Weitere Regression: A01-Doppelt/Parallel/Geändert,
  Historie 3×, externe Mehrfachauswahl 3× (ger/eng/spa, Titel, Default, Versatz), Schutz aktives
  Ziel, Abbruch 3×, Fehler 3×, Dialog-Close 3× (76–94 ms), Info-Programm-Close 3× (199–277 ms),
  Fremdprozess, Autostart/Verfall, Filter, Add während Konvertierung („3 von 3“), Close
  Konvertierung 368 ms, Abbruch+Neustart „2 von 2“ – alle OK.
- **A05 Duplikation:** jscpd 5.4.3: `src` 0 Klone (8127 Zeilen); Gesamtrepo 5 Klone (46 Zeilen,
  0,46 %), nur `legacy/`; doppelte Prüfung durch `DateiNochUnveraendert` 1338,
  `DateiInfoGeaendertMelden` 6467, `DateiInfoText` 6474 ersetzt.
- **Prüfgrenzen/offen:** Wrapper-Delays statt Netzwerkmedien; UI-Automation in `%TEMP%`;
  Randfall Programm-Close während modaler Audioanalyse: 8× geprüft, 7× 0,26–1,36 s, 1× Nachlauf
  3,5–6,5 s (danach selbst beendet, 0 Waisen); kein dauerhafter Deadlock. Übrige Auditbefunde
  AUD3-003…009, 013, 014, 016, 017 bleiben offen.
- **EXE/Stand:** Version 3.71.0.0, `1Ausgabe\mkv2mp4_v3.71.exe` (803.328 B, SHA-256
  `9A12127BA4A78F59905D724FE608CB1F9A43D7D193565C64B98C6942DBB31ED9`); 35 vorher vorhandene EXEs
  SHA-256-identisch; `dist\mkv2mp4_v3.71.exe` identisch; Release-Smoke OK; Auditbericht
  (Nachtrag 17) und Checkliste ergänzt. Kein Tag/Release/Force-Push.

### v3.72 - FIX-058: Statusmeldungen, Ablaufsteuerung, Quellenschutz (AUD3-003, AUD3-004, AUD3-005)

- **A01 Quellenschutz:** gemeinsames `LaufKontext.SchutzLock` (1472) für alle Quellschutz-Daten;
  `QuellschutzSitzung.Reserviere` (1436) prüft aktives Ziel und reserviert unter demselben Lock;
  `StarteNaechsten` (3934) prüft Reservierungen/aktives Ziel und meldet das Ziel atomar an;
  `BereitstellenGeschuetzt` (1631) prüft zusätzlich `_dialogQuellen` (`Bereitstellen` 4539).
  Tests: Reservierung blockiert Zielstart 3× (Dialog zu 89–200 ms, Start 130–239 ms, Taskende
  343–608 ms; 0 Parts, Ziel-MP4 unverändert, Protokoll „reservierte Quelle“), danach Zielstart
  erfolgreich (MP4 neu, 0 Reste); aktives Ziel abgewiesen, danach 1 Analyse erfolgreich.
- **A02 AUD3-003:** Job-Eigenschaften `UtUebernommen`/`UtAbgewaehlt`/`UtExportOk`/`UtExportFehler`
  (816 ff.), `Texte.Status` (615), `Texte.Verworfen` (592), `HinweisAuswahl` (6076),
  `UntertitelExtrahieren` (4303), Finalisierung (4247), `AbschlussLinks` (565), Protokoll.
  Tests: `forced.mkv` → `mov_text` forced=1, „1 Untertitelspur(en) in MP4 übernommen.“, „1 mit
  übernommenen Untertiteln“, kein „ohne“; `plain.mkv` mit UT separat → `plain.ger.srt`, MP4 ohne
  UT, „1 Untertiteldatei(en) gespeichert“, „1 mit separat gespeicherten Untertiteln“, kein
  „ohne“; ohne Export → „1 Untertitelspur(en) nicht übernommen.“, „1 ohne Untertitelspur(en)“;
  Statuszelle per Reflection: „Fertig“, „Fertig (UT separat)“, „Fertig (ohne UT)“, „Fertig
  (Audio verworfen)“, „Fertig (Audio abgewählt)“, Kombi UT+Audio → „Fertig (Audio verworfen)“.
- **A03 AUD3-004:** `Knoepfe` (3511): `_cmbParallel` nur in `Bereit` aktiv; `StarteNaechsten`
  (3897): Guard `AktiveAnzahl() >= ParallelAnzahl()`. Tests: Parallelität 1/5 Dateien →
  gesperrt, „Aktiv: 1/1“, MaxAktiv 1, 0 Nennerabweichungen, Ende „0/1“, frei, 5/5 MP4;
  Parallelität 3/6 → „Aktiv: 3/3“, MaxAktiv 3, 0 Abweichungen, Ende „0/3“, frei, 6/6 MP4.
- **A04 AUD3-005:** Job-Eigenschaften `AudioInkompatibel`/`AudioAbgewaehlt` (824 ff.),
  `Texte.Status` „Fertig (Audio verworfen)“/„Fertig (Audio abgewählt)“, `Texte.Verworfen`
  getrennte Meldungen, `HinweisAuswahl`/Protokoll/Abschluss „mit verworfener Tonspur“. Tests:
  `pcm.mkv` mit `-alle` → 0 Audio, „nicht MP4-fähig und nicht übernommen“, „1 mit verworfener
  Tonspur“; bewusst abgewählt → 0 Audio, „bewusst abgewählt und nicht übernommen“, nicht als
  inkompatibel; `v1.mkv` normal → 1 Audio, keine Tonspur-Warnung.
- **Regression:** Externe Spuren 3× OK (4 Audiospuren, ger/eng/spa, Default 1/0/0, +250 ms →
  Start 0,22678 s, −120 ms → 1,88 s); Analyse-Cache (Doppelt 0 ffprobe/1 Zeile, parallel 1
  Stream+1 Kapitel, geändert 1 neuer Start/2 Audiospuren/UI 55 ms); Überschreibschutz (Frage,
  Nein → Sentinel bytegleich, 0 Zeilen, 0 Parts); aktives Ziel OK.
- **Duplikation:** jscpd 5.4.3: `src` 0 Klone (8263 Zeilen); Gesamtrepo 5 Klone (46 Zeilen,
  0,45 %), nur `legacy/`.
- **Prüfgrenzen/offen:** Kleine Testmedien, Wrapper-Delays; Statuszelle per Reflection und
  Protokoll; Export-Fehlerfall nur Code (`mov_text` nicht in MKV speicherbar); künstlicher
  WM_CLOSE-Randfall nicht erneut untersucht. Offen: AUD3-006…009, AUD3-013, AUD3-014, AUD3-017;
  AUD3-016 bleibt abgeschlossen.
- **EXE/Stand:** Version 3.72.0.0, `1Ausgabe\mkv2mp4_v3.72.exe` (807.424 B, SHA-256
  `C48A1FBCEF1CB8FE40C63BEF89DEE30FEC28477AFB6EDF78D1B23D51D4F8F9BE`); 37 vorher vorhandene EXEs
  SHA-256-identisch; `dist\mkv2mp4_v3.72.exe` identisch; Release-Smoke OK; Auditbericht
  (Nachtrag 18) und Checkliste ergänzt. Kein Tag/Release/Force-Push.

### v3.73 - FIX-059: Abschluss AUDIT-003 (AUD3-006, 007, 008, 009, 013, 014, 017, Quellenschutz-Restmangel)

- **Quellenschutz-Restmangel:** Ursache war `ReservierungUebernehmen`: bestätigte Reservierungen
  wanderten in `_dialogQuellen._quellen` und blieben nach späterem Entfernen der externen Spur
  dauerhaft als Quelle gesperrt. Neu: `LaufKontext.ReservierungUebernehmen(r, laufZiel = null)`
  entfernt den Token atomar unter `SchutzLock` und legt den Eintrag nur im laufenden Laufkontext ab
  (ohne laufenden Lauf Freigabe; Schutz zwischen Bestätigung und Start über `JobQuellen`/`Starten`/
  `QuellkonfliktSetzen`). `QuellschutzSitzung.Uebernehmen` reicht `_laufZiele` durch;
  `SpurDialog.Fortfahren` übernimmt nur Reservierungen ausgewählter externer Spuren und gibt die
  übrigen frei. Gemeinsames `SchutzLock`, Tokens, Dateiidentität und verzögerte Freigabe erhalten.
  Beleg: Codeprüfung. **Nicht praktisch geprüft** (Dialogtest auf Nutzeranweisung abgebrochen).
- **AUD3-006:** FFmpeg-9.1-Direktversuche (16 Kombinationen aus `forced.mkv`/`plain.mkv`,
  `-disposition:s:0 forced|0`, `-default_mode` ohne/passthrough/infer/infer_no_subs): erste
  `mov_text`-Spur stets `default=1`; Quelle war `default=0`. Keine einfache zuverlässige Lösung,
  keine Container-Manipulation; Einschränkung in Auditbericht, `HANDOVER.md`, hier und im
  Code-Kommentar `Dispositionen` dokumentiert. Nicht mit der App-EXE nachgestellt (keine
  GUI-Starts); die App übergibt die Quellflags unverändert wie zuvor.
- **AUD3-007:** Dynamische Texte als DE/EN-Paare in `Texte`: `KompatibelText`/`InkompatibelText`,
  Sprachnamen (German/English/…), `SpurTypName`/`SpurName`, `Kanaele`, Kompatibilitätsgründe,
  Dateiinfo-Labels/Marken, `AudioanalyseMeldung`, `DateiInfoMeldung`, `ProtokollFilter`,
  `UtZielNichtAnlegbar`/`UtKeinFreierName`/`UtKeineFortschrittsmeldung`,
  `ZielNichtErstellbar`/`ZielZwischenzeitlichGeaendert`/`SicherungOrt`/`ErsetzenFehlgeschlagen`,
  `ZielIstQuelleLauf` (Zusatz). `Spur.KompatibilitaetText`, `Helfer.SpracheName`, `Details`,
  `Bezeichnung`, `AnalysiereAudioDatei`, `IstKompatibel`, `DateiInfoText` nutzen sie. Beleg:
  Reflection an Dev- und Release-3.73-EXE (kein Fenster): EN-Ausgaben für Sprache, Typ, Gründe,
  Kanäle, Dateiinfo komplett englisch; DE wie zuvor. Keine UIA-Sichtprüfung (abgebrochen);
  Protokoll-/Logtexte bleiben deutsch.
- **AUD3-008:** `AGENT_STATUS.md` anonymisiert (`<NAS-Quelle>`, `<lokaler Ordner>`); weitere
  aktuelle Doku-Belege in `MKV-MP4-AUDIT-001.md`, `MKV-MP4-FIX-034-CHECKLISTE.md`,
  `MKV-MP4-FIX-050-CHECKLISTE.md` und die Fundstelle in AUD3-008 bereinigt. Keine Git-Historie
  umgeschrieben. Beleg: Mustersuche über die geänderten Dokumente.
- **AUD3-009:** `HANDOVER.md` auf v3.73 neu gefasst, DE/EN gleichwertig; veraltete Angaben
  (Version, Zielordner, Prüfung als Fehler, Untertitel nicht kopiert, nur erste Videospur) durch
  aktuellen Stand ersetzt; Verweis auf `AGENT_STATUS.md`.
- **AUD3-013:** Tote Elemente entfernt: `MainWindow._prozesse`/`_prozessLock`, `_fertigBytes`,
  CLI `-ziel` + Konstruktorparameter, `Protokoll.Fehler`, `ProtokollZeile.AusZeile`,
  `Texte.KeineDateiGewaehlt`, `Spur.Handler`, `Job.Temp`, `TempLoeschen(Job)`, Platzhalter
  `$BEREIT$`/`$INFOMKV$`/`$INFOHINT$`/`$EXP$`/`$EXPHINT$`. UT-finally nutzt
  `kontext.ProzessEntfernen(p)`. Beleg: `build.ps1` erfolgreich, Symbolsuche 0 Treffer (außer
  gewolltem `LaufKontext._prozesse`), Codeprüfung. Kein Laufzeittest der UT-Extraktion.
- **AUD3-014:** `TempLoeschen(string)` mit 5 Versuchen (100/200/300/400 ms) und Warnung nach dem
  letzten Fehlschlag. Reflection-Test: Handle 250 ms gesperrt → nach 312 ms gelöscht; dauerhaft
  gesperrt → Rückkehr nach 1025,7 ms, Datei bleibt, Warnung im Protokollpuffer.
- **AUD3-017:** `Helfer.ProgrammOrdner` ohne cwd-Fallback (leer = nicht bestimmbar);
  `LetzterOrdnerMerken`, `Protokoll.Speichern`, `Protokoll.SpeichereFfmpegAusgabe` melden
  Schreibfehler über `Protokoll.Schreibe(Warnung, …)` (DE/EN), keine Ausweichablage. Testhost im
  schreibgeschützten Ordner (ACL `WD,AD,WA` verweigert): alle drei Warnungen im Puffer, Rückgaben
  `null`, 0 Dateien im Test-/Arbeitsordner. Kein UIA-Test des Protokollfensters; der Fall
  „BaseDirectory und Assembly.Location leer“ nur per Code geprüft.
- **Prüfgrenzen:** GUI-Testautomatisierung auf ausdrückliche Nutzeranweisung abgebrochen – keine
  automatisierten Fensteröffnungen/-schließungen, keine UIA-/Win32-Tests, keine wiederholten
  Programmstarts. Daher in 3.73 keine praktische App-Regression (Remux, externe Spuren,
  Überschreibschutz, UT-Export, Parallelität, Cache) und kein Release-Smoke; die neuen Pfade
  (Quellenschutz-Übernahme/-Freigabe im Dialog, UT-Prozessabmeldung zur Laufzeit, englische
  Sichtprüfung, Portable-Hinweis im Protokollfenster) sind nicht praktisch in der laufenden App
  geprüft. AUDIT-003 fachlich abgeschlossen; AUD3-016 bleibt abgeschlossen.
- **Duplikation:** jscpd 5.4.3: `src` 0 Klone (8346 Zeilen, 54633 Tokens); Gesamtrepo 5 Klone
  (46 Zeilen, 0,45 %; 392 Tokens, 0,56 %), nur `legacy/`.
- **EXE/Stand:** Version 3.73.0.0, `1Ausgabe\mkv2mp4_v3.73.exe` 812.032 B, SHA-256
  `9A1CFDC1A2730B1DFD7F1FD8BBE81CC8A63D5B80F92D9530DD018241640003A5`; 39 vor Auftrag vorhandene
  EXEs SHA-256-identisch; `dist\mkv2mp4_v3.73.exe` identisch. Auditbericht (Nachtrag 19),
  Checkliste und `HANDOVER.md` aktualisiert. Kein Tag/Release/Force-Push, keine GitHub Actions.
  Details und Belege: `MKV-MP4-AUDIT-003.md` Nachtrag 19, Checkliste Nachtrag FIX-059.

### AUDIT-001 (2026-12-02)

- Risikoorientiertes Vollaudit gegen Version 3.43 / Commit `2856f19f…`; keine Produktcode-Änderung,
  keine Versionsanhebung.
- Dokumente: `MKV-MP4-AUDIT-001-CHECKLISTE.md` (alle Bereiche A01–A10) und
  `MKV-MP4-AUDIT-001.md` (Bericht, Befundregister, Messwerte, Quellen).
- Ergebnis: 8 Befunde — 1 × P1 (Überschreiben + Abbruch löscht vorhandene MP4, praktisch belegt),
  4 × P2 (ffprobe ohne Timeout, Einlesen im UI-Thread, `ffmpeg_*.txt` ohne Rotation, 6 Prozesse je
  Audio-Prüfung), 3 × P3 (totes Feld, README-Fortschritt, Status „Bereit"). Duplikations-Audit:
  0 Klone. Empfohlene Reihenfolge im Bericht.


### v3.14 - Prozess lief nach dem Schließen weiter

- Ursache: `MainWindow` erzeugt im Konstruktor ein Hilfsfenster per `XamlReader.Parse`. Dieses
  `Window` bleibt in `Application.Windows` registriert (Befund: zwei Einträge beim Schließen,
  einer davon unsichtbar). Dadurch greift `ShutdownMode.OnLastWindowClose` nie und der Prozess
  blieb nach dem Schließen unbegrenzt aktiv (gemessen: nach 120 s noch 7 Threads).
  `OnClosing` war dabei unverdächtig (`_laeuft = False`, keine Abbrechen-Sperre).
- Fix (4 Zeilen): `Closed += delegate { Application.Current.Shutdown(); };` in `MainWindow`
  neben `Closing += OnClosing`. Damit endet der Prozess nach dem Schließen zuverlässig.
- Verhalten beim Schließen unverändert: läuft eine Konvertierung, bricht der erste Klick ab
  (Fenster bleibt offen), der zweite schließt und beendet.
- Beleg: v3.14 ohne Auftrag gestartet, Fenster geschlossen → Prozess nach 0,5 s beendet
  (vorher: nach 120 s noch aktiv). Mit abgeschlossenem Auftrag (`-quelle`/`-ziel`/`-autostart`,
  30-s-Testdatei) geschlossen → Prozess beendet, kein ffmpeg-Rest, MP4 vorhanden.
  Testdateien in `%TEMP%\mkvtest`, danach entfernt.

### Belege (2026-11-27, Testdateien mit ffmpeg in einem Temp-Ordner)

- Gesamtfortschritt v3.03 (1,76-GB-Datei, Abfrage per UI Automation, 25 ms): 0 % → 45 % → 91 %
  → 99 % → 100 % während des Laufs. Gegenprobe v3.02: 0 % bis 100 %, kein Zwischenwert.
- Abbruch/Start: „vor Abbruch 42 % | Aktiv: 1/3"; Abbruch → „Abgebrochen", Zieldatei gelöscht;
  Start → „0 % | Aktiv: 1/3"; Ende „Fertig: 1", MP4 vorhanden.
- Paketzahlen (ffprobe -count_packets): test-mkv 480→480, test-ts 480→480, test-ut 480→480;
  Dauer jeweils ±0,5 s. Alle drei MP4 entstanden.
- Untertitel: Quelle test-ut.mkv hat `subrip,subtitle`; Oberfläche zeigt „Fertig (ohne UT)",
  Statuszeile „1 Datei(en) ohne Untertitelspur(en)".
- Pause: Statuszeile „Pausiert – laufende Dateien laufen zu Ende", Knopf „Fortsetzen".
- v3.04: Screenshot deutsch (Quelle/Ziel/Unterordner/Fortschritt/Status) und englisch
  (Source/Target/Subfolders/Progress/Status, „Done (no subs)", „13.2 MB"), beide 3 Dateien fertig.
- v3.05: Logo oben rechts (36×36) im Screenshot sichtbar, EXE-Icon per
  `ExtractAssociatedIcon` 32×32 ausgelesen; Fenster 1435×728 (175 %), 1 Datei umgewandelt.
- v3.06: Lauf mit 4 Dateien — `dts.mkv` → Status „Fehler", Statuszeile „Fehler bei 'dts.mkv':
  Tonspur-Codec 'dts' passt nicht in MP4", keine `dts.mp4`; `zwei-video.mkv` → „Fertig (1. Video)",
  Statuszeile „1 Datei(en) mit verworfener Videospur", Streams 3 → 2; Pakete normal/multi3/
  zwei-video je 240 → 240; multi3 mit 4 Streams unverändert.
- Mehrspur-Audio: MKV mit 3× AAC (ger/eng/fre) → MP4 mit 3 Tonspuren, Videopakete 240→240.
- Fenster bei 175 % Skalierung: 1435×728 physisch (Screenshot DPI-fähig).

### Repo

- <https://github.com/immerzu/mkv2mp4> (Branch main), Release v3.07 mit EXE als Asset.
- Vor dem Push geprüft: keine IP-, Benutzer- oder lokalen Pfadangaben in den Dateien.

### Offen

- Lauf über die echten Serienordner (Nutzer) und Spultest in Kodi.
- Untertitel werden nicht übernommen (MP4 kann kein PGS); nur Hinweis, kein Abbruch.
- Pause hält nur den Nachschub an; laufende Dateien laufen weiter.
- Testdateien nur in `%TEMP%` erzeugen, nie in Nutzer-Videoordnern.

---

## English

**State:** 2026-11-27, v3.07. **Harness:** OpenCode.

### Goal

Remux MKV files into MP4 losslessly (`-c copy`) so Kodi seeks without stutter. No re-encoding:
bitrate, resolution and frame rate stay unchanged.

### State

- WPF UI (`src/WpfMain.cs`), DPI-independent, window 820×380 logical.
- Bilingual: German for a German Windows display language, otherwise English; `-sprache de|en`.
- Separate source/target folders, subfolders, 1–3 parallel jobs, pause, cancel.
- Per-file progress from `ffmpeg -progress`; overall bar and counters update live.
- Verification per file: identical video packet count, duration within ±0.5 s.
- Subtitle tracks: hint per file ("Done (no subs)") and count in the status bar.
- "Start" resumes all open files after a cancel or error (no rescan).
- Build: `build.ps1` → `dist\mkv2mp4_v<version>.exe`; `dist/` is not versioned (release asset).

### v3.03 — fixed findings

1. `.gitignore`: `dist/` fully ignored; removed from the index; EXE attached to releases.
2. Overall progress: the percent update calls `StatistikAktualisieren()` via the dispatcher.
3. Start after cancel/error: all open jobs are queued, target file deleted beforehand.
4. Subtitles: counted via ffprobe, "Done (no subs)" + status bar; no silent dropping.
5. Pause text: "Paused – running files finish first".
6. Header "MP4 – output files (n)"; `j.Status = j.Status` replaced by `StatusAuffrischen()`.

### v3.04 — bilingual UI

- `Texte` class with every visible string as a DE/EN pair; XAML placeholders `$…$` are replaced in
  `XamlBauen()`.
- Language: `CurrentUICulture` (German → German, otherwise English); override `-sprache de|en`.
- Size number format follows the language (13,2 MB / 13.2 MB).
- `README.md`, `HANDOVER.md`, `AGENT_STATUS.md` bilingual; release title is only `v<version>`.

### v3.05 — logo

- Header row: title on the left, logo (`src\logo.png`, 36×36) on the right; embedded as a resource
  (`/resource:src\logo.png,Mkv2Mp4.logo.png`, loaded in `LogoLaden()`).
- EXE icon: `src\app.ico` (16–256 px) generated from `1Bilder\MKV zu MP4 Konverter-Icon.png` by
  `tools\make-icon.ps1`, embedded via `/win32icon`.
- `build.ps1` also copies every version to `1Ausgabe\` (release drop folder).

### v3.06 — error reason and extra video tracks

- Errors show their reason: immediately in the status bar, permanently as a tooltip on the status
  cell (`Hinweis` on `Job`).
- Second and further video tracks are counted (`PruefeKompatibel` → `out weitereVideo`) and
  reported as "Done (1st video)" plus a status bar hint instead of being dropped silently.
- The summary names the totals and the first error with its reason.

### v3.07 — duplicate clean-up released

- Eight productive findings from MKV-MP4-DUP-001 fixed: `Helfer.Werte`, `Probe`, `SetzeStatus`,
  `Knoepfe(LaufZustand)`, `MaxSlots`, `Zaehlen`, `Helfer.Klemme/Prozent`, removal of
  `Texte.UtHinweis`.
- jscpd (same settings): production code 0 clones / 0 lines; overall 14 clones (6.07 %), remaining
  ones only in `legacy/` (unchanged).
- EXE `mkv2mp4_v3.07.exe`, 596,992 B, SHA-256
  `1CDBF746A802E0E40D0F41F1521363128CD5E3703986802D7CBD242E47761098`.

### Evidence (2026-11-27, test files generated with ffmpeg in a temp folder)

- Overall progress v3.03 (1.76 GB file, polled via UI Automation, 25 ms): 0 % → 45 % → 91 % → 99 %
  → 100 % during the run. Control run v3.02: 0 % to 100 %, no intermediate value.
- Cancel/start: "before cancel 42 % | Active: 1/3"; cancel → "Cancelled", target deleted;
  start → "0 % | Active: 1/3"; end "Done: 1", MP4 present.
- Packet counts (`ffprobe -count_packets`): test-mkv 480→480, test-ts 480→480, test-ut 480→480;
  duration within ±0.5 s. All three MP4 files created.
- Subtitles: source test-ut.mkv has `subrip,subtitle`; UI shows "Done (no subs)", status bar
  "1 file(s) without subtitle tracks".
- Pause: status bar "Paused – running files finish first", button "Resume".
- v3.04: screenshots German (Quelle/Ziel/Unterordner/Fortschritt/Status) and English
  (Source/Target/Subfolders/Progress/Status, "Done (no subs)", "13.2 MB"), 3 files done in both.
- v3.05: logo top right (36×36) visible in the screenshot, EXE icon read back with
  `ExtractAssociatedIcon` (32×32); window 1435×728 (175 %), 1 file converted.
- v3.06: run with 4 files — `dts.mkv` → status "Error", status bar "Error in 'dts.mkv': audio
  codec 'dts' does not fit MP4", no `dts.mp4`; `zwei-video.mkv` → "Done (1st video)", status bar
  "1 file(s) with dropped video track", streams 3 → 2; packets normal/multi3/zwei-video 240 → 240
  each; multi3 keeps 4 streams.
- Multi-track audio: MKV with 3× AAC (ger/eng/fre) → MP4 with 3 audio tracks, video packets 240→240.
- Window at 175 % scaling: 1435×728 physical pixels (DPI-aware screenshot).


- v3.14: process kept running after closing (2nd window from `XamlReader.Parse` stayed registered).
  Fixed by an explicit `Application.Current.Shutdown()` on `Closed`. Measured: process gone after
  0.5 s (before: still alive after 120 s); after a completed job no leftover process or ffmpeg.

### Repo

- <https://github.com/immerzu/mkv2mp4> (branch main), release v3.07 with the EXE as asset.
- Checked before push: no IP addresses, user names or local paths in the files.

### Open

- Run over the real show folders (user) and a seek test in Kodi.
- Subtitles are not copied (MP4 cannot hold PGS); hint only, no abort.
- Pause only stops feeding; running files continue.
- Create test files in `%TEMP%` only, never in user video folders.
