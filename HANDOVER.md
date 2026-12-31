# mkv2mp4 – Übergabe / Handover (v3.95 / HARDENING-001A, 2026-12-31)

Maßgeblicher laufender Stand: `AGENT_STATUS.md`. Projektregeln: `AGENTS.md`. Bedienung und Build: `README.md`.
Dieses Dokument beschreibt Aufbau und Entscheidungen auf Stand **v3.95** (Basis v3.74; Nachträge
v3.81–v3.95 oben); ältere Versionsabschnitte in `AGENT_STATUS.md` sind historisch.

**Nachtrag v3.95 (HARDENING-001A, 2026-12-31):** Speicherbegrenzung des Protokollpuffers.
`DateiPuffer` hält höchstens 5000 noch nicht gespeicherte Zeilen und etwa 4 Mio. gezählte Zeichen;
ältere Zeilen werden verworfen und in `DateiVerworfen` gezählt. `Speichern` friert den Puffer ein
(Swap); bei einem Schreibfehler werden die eingefrorenen Zeilen wieder vorn eingefügt und erneut
begrenzt, sodass auch wiederholte Schreibfehler den Speicher nicht wachsen lassen. Verworfene
Zeilen erscheinen beim nächsten erfolgreichen Speichern als erste Logzeile:
`WARN  Protokoll gekuerzt: <N> aeltere Zeile(n) nicht gespeichert (Puffergrenze 5000 Zeilen / 4 MB).`
Fensterpuffer (2000 Zeilen), vollständige Speicherung bis zur Grenze (2500-Zeilen-Test) und
Dateirotation (20 Dateien, 5 MB) bleiben erhalten. Neue Tests: `puffer_grenze`, `puffer_zeichen`,
`schreibfehler_puffer` (rot gegen v3.94). Release v3.95 (EXE + portable ZIP) lokal, nicht
veröffentlicht; Regression 30/30 + 9/9, Portable 22/22, Hardening 15/15. Details in `AGENT_STATUS.md`.

**Nachtrag v3.94 (HARDENING-001, 2026-12-31):** Härtung ohne Verhaltensänderung im Normalfall.
Neue Tests `tests\HardeningRegression.ps1` + `tests\HardeningHarness.cs` (9 In-Prozess-Szenarien,
3 End-to-End). Befunde und Fixes: `Helfer.FindTool` prüft PATH-Einträge einzeln (Anführungszeichen
oder ungültige Zeichen brachen die Suche ab); `Helfer.LetzterOrdner` begrenzt `lastdir.txt` auf
64 KiB; `-dateien` trennt nicht mehr an `;`, wenn das ganze Argument als Datei/Ordner existiert
(`Program.ZerlegeDateien`); `Protokoll` führt einen getrennten `DateiPuffer` (die Logdatei enthält
alle Zeilen, nicht nur die letzten 2000); `SpeichereFfmpegAusgabe` kürzt den Namensanteil auf
48 Zeichen; `Helfer.ProgrammOrdnerAus` erhält die Laufwerkswurzel `C:\`. Bestehende Tests
unverändert (Defaults v3.93, Aufruf mit `-Exe`/`-Zip`): 30/30, 9/9, 22/22; Hardening 12/12.
Release v3.94 (EXE + portable ZIP) lokal, nicht veröffentlicht. Details in `AGENT_STATUS.md`.

**Nachtrag v3.93 (UI-SYMMETRIE-001, 2026-12-30):** Kopfzeilen-Logo entfernt (Nutzerentscheidung:
Das App-Icon oben links in der Titelleiste genügt). `BtnLogo`/`LogoBild` und die nur dafür genutzte
Logik (`ZeigeVersion`, Version-Toast, `Texte.VersionAnzeige`, `rechtsbuendig`-Parameter in
`ZeigeOverlay`) sind entfernt. `BtnProtokoll` steht rechtsbündig in Spalte 2 (120×28); alle vier
rechten Buttons bleiben gleich groß mit 8 DIP Abstand. `Helfer.Logo()` bleibt für `Window.Icon` und
die EXE-Icon-Ressource. Die Version steht weiter im Fenstertitel. Messung per UIA: alle vier
Buttons 210×49 px bei 175 %, x=1762, rechte Kante 1972, y=368/431/494/557 (14 px = 8 DIP Abstand),
kein Logo-Button im Baum. Screenshot `1Ausgabe\UI-SYMMETRIE-001-v3.93.png`. Regression
30/30 + 9/9, PortableRegression 22/22 bestanden. Release v3.93 (EXE + portable ZIP) lokal,
nicht veröffentlicht.

**Nachtrag v3.92 (UI-SYMMETRIE-001, 2026-12-30):** Rechte obere Buttonspalte vereinheitlicht.
`BtnProtokoll`, `BtnQuelle`, `BtnZiel` und `BtnNeu` sind jetzt 120×28 DIP (Stil `Btn`), rechtsbündig
mit 8 DIP Abstand untereinander; das Logo (36×36) steht links neben „Protokoll“ (8 DIP Abstand),
unten bündig. `BtnSpuren` bleibt 260×28. Nur XAML in `src/WpfMain.cs`; keine Logikänderung.
Gemessen per UIA an `dist\test\mkv2mp4_v3.92_test.exe`; Screenshots
`1Ausgabe\UI-SYMMETRIE-001-v3.92.png` (vorher: `…-vorher-v3.91.png`). Testbuild und Release-Build
erstellt; Regression 30/30 + 9/9, PortableRegression 22/22. Release v3.92 (EXE + portable ZIP)
lokal, nicht veröffentlicht.

**Nachtrag v3.91 (MKV-PORTABLE-FIX-001, 2026-12-28):** Vollständige portable Auslieferung.
`build.ps1` erzeugt bei Release-Builds zusätzlich `1Ausgabe\mkv2mp4_v3.91_portable.zip` (Ordner
`mkv2mp4_v3.91\` mit EXE, `ffmpeg.exe`, `ffprobe.exe`, `mp4fpsmod.exe`, `LIESMICH.txt`, `LIZENZEN\`).
FFmpeg 9.1-full_build von gyan.dev (GPLv3, Commit 74e4393595 / Tag n9.1) und mp4fpsmod 0.29;
Prüfsummen in `build.ps1`, Lizenztexte/Quellcodehinweise in `Lizenzen\`. Der Build prüft die
Pflichtkomponenten vor jeder Änderung, validiert Staging und ZIP und verschiebt EXE, Kopie und ZIP
erst danach; vorhandene EXE/ZIP werden nie überschrieben; `-Test` erzeugt kein ZIP. Keine Änderung
an `src/WpfMain.cs`, Benutzeroberfläche oder Konvertierungslogik; `Helfer.FindTool` nutzte bereits
zuerst das EXE-Verzeichnis (PATH nur Rückfall). Große FFmpeg-Binaries liegen lokal in `tools\bin\`
(gitignoriert, nicht versioniert). Test: `tests\PortableRegression.ps1` (entpackte ZIP, minimaler
PATH, unpassender PATH, MKV/TS, 23,9-Hz-Korrektur für MKV und MP4 über mitgeliefertes mp4fpsmod,
Ordner verschieben) bestanden; Regression 30/30 + 9/9. ZIP 186767424 Bytes (178,12 MB), SHA-256
`0DEA0F601E7D230C9550C732C9B29794079ED55FD3508F058FF8636CCEFE3C51`; EXE-SHA-256
`C748CCCD6F22D41CB845E9B8FBC7FA395CFBD1DBC814E02588ED877C198766B8`. Kein Tag/Release.

**Nachtrag v3.90 (MKV-FORMAT-001, 2026-12-27):** `.ts` (MPEG-Transportstrom) ist auf allen
Einlesewegen Quelle wie `.mkv`; einzige Codeänderung dafür ist `IstQuelldatei` (plus Textanpassungen
`MkvKopf`, `MkvFilter`, `KeineMkv`). Ziel ist `<Name>.mp4` neben der Quelle. Der bestehende,
formatneutrale Weg (ein ffprobe-Aufruf, `IstKompatibel`, Zeitprüfung, `StarteFfmpeg` mit
`-analyzeduration 30M -probesize 20M -fflags +discardcorrupt -c copy`, Paketprüfung, Quellenschutz)
wird unverändert genutzt. `timed_id3` ist eine ignorierbare Datenspur und wird nicht gemappt.
Inkompatible Codecs und Dateien ohne Tonspur bleiben Fehler mit Grund; `.m2ts`/`.mts` werden nicht
akzeptiert. Praktisch geprüft mit `The Well (2024).ts` und `Malnazidos (2020).ts` (H.264+AAC):
Paketzahlen, Rate, Auflösung, A/V-Versatz und Dekodier-MD5 gleich; Regression 30/30 + 9/9;
Release-EXE v3.90 (SHA-256 `9B0C43D3…0DE691D`), nicht veröffentlicht.

**Nachtrag v3.89 (MKV-IMPORT-FIX-002, 2026-12-27):** Videodateien ohne eigene Audiospur werden
beim Einlesen als roter Fehlerstatus **„Fehlerhaft – ohne Tonspur“** geführt
(`Job.OhneTonspur`, `Fehler="Ohne Tonspur"`), auch bei vorhandenem Ziel, unauffälliger MP4 oder
23,9-Hz-Befund. `HatKonvertierbareHauptspur` sperrt sie aus allen Startpfaden. Statusspalte auf
180 Breite angepasst, damit der Text vollständig sichtbar ist (erster v3.88-Build schnitt ihn ab
und wurde durch finale v3.89 ersetzt). Regression 20/20 + SameInstance 9/9; Screenshot
`1Ausgabe\MKV-IMPORT-FIX-002-v3.89.png`.

**Nachtrag v3.87 (MKV-IMPORT-FIX-001E, 2026-12-27):** Laufzugehörigkeit wird beim Auslösen
einer Zugabe als `Job.AusloeseLaufId` festgehalten; nur manuelle Zugaben mit genau der laufenden
Lauf-ID werden während des Auftrags ergänzt, vor dem Autostart ausgelöste bleiben `Wartet`.
`_laufJobs` begrenzt Abschluss/Aufräumen/Zusammenfassung auf die Teilnehmer; nicht teilnehmende
Dateien samt vorhandenem Ziel bleiben sichtbar. Vor der Verarbeitung wird die Hauptquelle per
`DateiZustand` gegen Analysegröße/mtime geprüft; geänderte oder nicht erreichbare Quellen werden
mit klarer Meldung als Fehler abgelehnt (kein Prozessstart, keine Ausgabe). SameInstance-Suite
auf 9 Szenarien erweitert (9/9 grün, v3.86 rot in drei neuen Fällen), ImportRegression 16/16.

**Nachtrag v3.86 (MKV-IMPORT-FIX-001D, 2026-12-27):** `ErzeugeJob` meldet mit
`out mp4NachweislichUnauffaellig` eindeutig, ob eine MP4 positiv als abgeschlossen unauffällig
geprüft wurde; nur dann entfernt der Import einen veralteten Listeneintrag. Nicht erreichbare
Dateien, Fehler und Abbrüche entfernen nie einen Eintrag; Cache-Treffer werden erneut gegen
Dateigröße/mtime geprüft. `-autostart` startet über `Job.StartimportZugehoerig` und
`Starten(nurStartimport:true)` ausschließlich die Jobs des Startimports; gleichzeitige manuelle
Zugaben und bei fehlgeschlagenem Startimport bleiben unangetastet. Deterministische Tests in
derselben Instanz: `tests\SameInstanceRegression.ps1` + `tests\SameInstanceHarness.cs` (5/5),
externe Regression 16/16.

**Nachtrag v3.85 (MKV-IMPORT-FIX-001C, 2026-12-27):** Wird eine zuvor ungeprüfte MP4 beim
erneuten Import nachweislich unauffällig, entfernt `VeraltetenEintragEntfernen` den veralteten
Listeneintrag (nie die Datei); bestätigte Spurauswahl und manuelle Spur-Einstellungen/externe
Spuren bleiben bei Wiederanalysen unveränderter Dateien erhalten. `SpurenWaehlen` setzt `Wartet`
erst nach bestandener Konvertierbarkeitsprüfung. `-alle` wird vor der Ermittlung vorhandener
Ziele angewandt (Hauptspur-, MP4- und Quellschutzsperren bleiben), Laufzeitfehler mit gültigen
Spuren sind auch bei vorhandenem Ziel wiederholbar. `-autostart` ist als lokales Argument strikt
an den Startimport gebunden; manuelle/spätere Zugaben erhalten keine Freigabe. Regressionstest:
16/16 PASS inkl. Fake-ffprobe, UI-Status und ffprobe-validierter Ausgaben.

**Nachtrag v3.84 (MKV-IMPORT-FIX-001B, 2026-12-27):** Ungeprüfte MP4-Dateien werden sichtbar als
`Auswahl · 23,9-Hz ungeprüft` aufgenommen und sind von allen Konvertierungspfaden ausgeschlossen;
nur nachweislich unauffällige MP4 wird übersprungen. Die Paketzählung erfasst jedes gelesene Paket
(auch `pts=N/A`), die gezielte PTS-Nachanalyse nutzt das 180-s-Importlimit, und ungeprüfte
Ergebnisse werden weder gecacht noch beim erneuten Import als aktuell behalten. Konvertierbarkeit
wird vor Status-/Warteschlangenänderungen geprüft; Fehler-Jobs bleiben Fehler und werden nie
eingereiht, laufende Konvertierungsfehler bleiben wiederholbar. `-autostart` wirkt jetzt auch mit
`-dateien`; `-ueberschreiben`/`-behalten` gelten in Reihenfolge (letzte Option gewinnt).
Details/Messwerte: `AGENT_STATUS.md` v3.84; automatisierte Regression `tests\ImportRegression.ps1`.

**Nachtrag v3.83 (MKV-IMPORT-FIX-001A, 2026-12-27):** 23,9-Hz-Erkennung ist dreiwertig
(`ZeitBefund.Geprueft`): Bei Mehrspurdateien wird die Video-PTS-Stichprobe gezielt nachgeholt, wenn
die kombinierte 600-Pakete-Abfrage zu wenige Video-Pakete liefert; nicht abschliessend pruefbare
Dateien zeigen `23,9-Hz ungeprüft` statt `OK` und zaehlen nicht als „In Ordnung“. Fehler-Jobs bleiben
auch beim Hinzufuegen waehrend eines Laufs Fehler und werden nie eingereiht; `HatKonvertierbareHauptspur`
und `KannGestartetWerden` sperren Einreihen/Start zusaetzlich. Beschaedigte MP4 wird als Fehler-Job
gemeldet, nicht wie eine unauffaellige MP4 verworfen; nicht konvertierbare Dateien erscheinen als
`Auswahl` und gelangen nicht in die Ueberschreibabfrage. Details/Messwerte: `AGENT_STATUS.md` v3.83.

**Nachtrag v3.82 (MKV-IMPORT-FIX-001, 2026-12-27):** Die Analyse einer Datei läuft in **einem**
kombinierten ffprobe-Aufruf (Spuren, Format, Kapitel, PTS-Stichprobe); Zeitlimit 180 s nur für
diesen Aufruf. Fehler werden in Zeitüberschreitung / nicht erreichbar / beschädigt (nur bei
eindeutigem ffprobe-Fehler) / technisch getrennt und mit Dateiname und Grund gemeldet; beschädigte
Dateien werden Fehler-Jobs und nie konvertiert, lesbare Dateien mit inkompatiblem Codec bleiben
mit Sperrhinweis in der Liste. Windows-Titelzeile enthält automatisch `– v<AssemblyVersion>`.
Details/Messwerte: `AGENT_STATUS.md`, Abschnitt v3.82. Regressionstest:
`tests\ImportRegression.ps1`.

**Nachtrag v3.81 (MKV-DND-FIX-001, 2026-12-27):** Drag & Drop wurde für mehrere markierte Dateien
gehärtet: `OnDragOver` prüft nur Format/Effekt, `OnDrop` liest Pfade geschützt aus und meldet sofort,
`DateienHinzufuegenArbeit` verarbeitet jeden Pfad/Datei einzeln mit Fehlerisolierung und übernimmt
jede Datei sofort nach der Analyse in die Liste; Abweisungen und Zählwerte stehen in Status und
Protokoll. Kein Topmost, keine Sicherheitszonen-/Registry-Änderung. Details, Testbelege und offene
NAS-Tests: `AGENT_STATUS.md`, Abschnitt v3.81.

## Deutsch

### Ziel

MKV-Dateien verlustfrei in MP4 umpacken (Remux, `-c copy`), damit Kodi beim Spulen nicht ruckelt.
Kein Neukodieren: Codecs, Bitrate, Auflösung und Bildrate bleiben unverändert. Zusätzlich lassen sich
externe Audiodateien hinzufügen und ihre Tonspuren per Stream Copy übernehmen.

Seit v3.74 sind auch `.mp4`-Quellen zulässig. Der **23,9-Hz-Bug** (Zeitstempel-Rasterfehler: Inhalt
z. B. mit 23,976 fps, Paket-Zeitstempel aber im 30-fps-Raster) wird beim Einlesen erkannt, nach dem
Einlesen angezeigt (Statuszeile mit Namen, Zähler, Tooltip, Protokoll) und beim Umpacken automatisch
mit `mp4fpsmod` korrigiert (Stream Copy, Videodaten bitgleich, Zielrate z. B. 24000/1001; kein
Neukodieren). MP4-Quellen werden nur bei Befund zur Reparatur aufgenommen: Ziel
`<Name>_korrigiert.mp4` neben der Quelle, Quelle unangetastet; unauffällige MP4 ergibt keinen Job.

### Stand (Basis v3.74; fortgeschrieben durch Nachträge oben)

- **Repo:** `https://github.com/immerzu/mkv2mp4`, Branch `main`. Jede Version wird committet und
  gepusht; ein Tag/Release (EXE-Upload) entsteht nur auf ausdrückliche Freigabe.
- **EXE-Ablage:** `dist\mkv2mp4_v<version>.exe` und `1Ausgabe\mkv2mp4_v<version>.exe`; beide Ordner
  sind nicht versioniert. Vorhandene nummerierte EXEs werden nie überschrieben.
- **Oberfläche:** WPF, DPI-unabhängig (`PerMonitorV2`), zweisprachig. Deutsch bei deutscher
  Windows-Anzeigesprache, sonst Englisch; übersteuerbar mit `-sprache de|en`. Alle Texte stehen als
  DE/EN-Paare in `Texte` (auch Spurdialog und Dateiinformationen).
- **Portable:** Das Verzeichnis der gestarteten EXE ist der einzige Speicherort für programmeigene
  Dateien: `lastdir.txt` direkt dort, Protokolle und ffmpeg-Diagnosen in `log\` (höchstens 20 Dateien,
  je 5 MB mit Fortsetzungsdatei). Keine Registry, kein `%APPDATA%`, kein `%TEMP%`, kein Ausweichen auf
  das Arbeitsverzeichnis. Schreibfehler erscheinen als verständlicher Hinweis im Fensterprotokoll.
- **Quelle/Ziel:** Jede MP4 liegt neben ihrer MKV (gleicher Name, Endung `.mp4`). Einen separaten
  Zielordner gibt es nicht. Ordner werden rekursiv ohne Tiefenbegrenzung gelesen; Verknüpfungen
  (Junction/Symlink) werden nicht verfolgt. Quellen dürfen `.mkv` oder `.mp4` sein; MP4-Quellen mit
  erkanntem Rasterfehler erhalten `<Name>_korrigiert.mp4` (nie in-place).
- **23,9-Hz-Bug (v3.74):** `ErmittleZeitBefund` prüft beim Einlesen (genau eine Hauptvideospur)
  `avg_frame_rate`/`time_base` und eine PTS-Stichprobe der ersten 600 Pakete: Feinraster = kleinster
  Abstand mit ≥ 10 % Häufigkeit; `avg` nahe einer üblichen Rate (nächstgelegene von 24000/1001, 24,
  25, 30000/1001, 30, 50, 60000/1001, 60 innerhalb 1 %); Raster/avg ≥ 1,05; ≥ 98 % der Abstände
  Vielfache des Feinrasters (Toleranz 0,15). Befund wird im Analyse-Cache mitgeführt. Hinweis:
  Statuszeile „– n Datei(en) mit 23,9-Hz-Bug: …“ (bis 3 Namen), Zähler „· n mit 23,9-Hz-Bug“,
  Tooltip, Protokoll; Statusspalte je Datei „· OK“ oder „· 23,9-Hz-Bug“. Nach dem Einlesen
  (auch bei `-autostart`, vor jeder weiteren Handlung) erscheint der modale Dialog
  `BugHinweisDialog` („23,9-Hz-Bug erkannt“, OK, Modus 2) mit der Liste der betroffenen Dateien
  (bis 15 + „… und n weitere“) und „In Ordnung (kein Bug): m Datei(en)“. Korrektur mit
  `mp4fpsmod -r 0:p/q [-d delayMs] -o ziel quelle` (**ohne -c**):
  MP4-Quelle direkt, MKV-Quelle erst ffmpeg-Remux in temporäre `…part.roh.mp4`, dann mp4fpsmod.
  `-d` = (Audio-Start − Video-Start) ms erhält den A/V-Versatz (Video wird auf 0 gesetzt).
  `mp4fpsmod.exe` v0.29 x64 liegt in `tools\` und wird von `build.ps1` neben die EXE kopiert;
  gesucht über `Helfer.FindTool` (EXE-Ordner, PATH). Fortschritt (v3.76): mp4fpsmod schreibt
  „Writing chunk i/N“ auf **stderr** (stdout leer) → zeilenweise lesen, `MeldeFortschritt`;
  MP4 0–50 %, MKV: ffmpeg 0–25 %, mp4fpsmod 25–50 %, sonst ffmpeg 0–50 %, Prüfung 50–100 %.
- **Einlesen:** `-quelle` liest beim Start ein; `-dateien` ergänzt Dateien, `-autostart` startet
  automatisch. Drag und Drop eines Ordners oder einer Datei setzt die Quelle und liest asynchron ein.
  Die Analyse läuft im Hintergrund; erfolgreiche unveränderte Analysen werden wiederverwendet
  (Cache), Änderungen an der Datei lösen eine neue Analyse aus.
- **Konvertierung:** 1–3 parallele Prozesse (Scheduler-Guard hält die gewählte Parallelität strikt
  ein; das Auswahlfeld ist während Lauf und Pause gesperrt). Fortschritt je Datei aus
  `ffmpeg -progress`, Gesamtbalken und Zähler laufen mit. Pause stoppt den Nachschub, laufende
  Dateien werden fertig. Abbruch beendet Prozesse, entfernt die eigene temporäre Ausgabe und lässt
  eine vorhandene MP4 unverändert. „Start“ setzt offene Dateien ohne Neu-Einlesen fort.
- **Spuren:** Alle kompatiblen Video- und Tonspuren sowie MP4-fähige Untertitel werden übernommen
  (Stream Copy); Sprach-, Titel-, Standard- und Forced-Kennzeichnungen werden übertragen. Nicht
  ausgewählte weitere Videospuren erscheinen als „Fertig (1. Video)“. Der Spurdialog zeigt Spuren,
  Kompatibilität und Gründe und erlaubt Auswahl, Sprache, Titel, Standard, Zeitversatz und separaten
  Untertitel-Export. Externe Audiodateien werden per Stream Copy und eigener Eingabe je ausgewählter
  Spur übernommen (kein `-shortest`, keine Laufzeitkorrektur).
- **Untertitel:** Nicht MP4-fähige Untertitel sind ein Hinweis, kein Abbruch. Sie können im
  Spurdialog einzeln als SRT/ASS/SUP neben der MKV gespeichert werden. Forced-Textuntertitel werden
  nach `mov_text` konvertiert und mit `forced=1` übernommen; bildbasierte Forced-Untertitel lösen die
  bestehende Warnung/Entscheidung aus. Statuszelle, Tooltip, Protokoll und Abschluss unterscheiden
  korrekt: in MP4 übernommen, separat gespeichert, tatsächlich nicht übernommen (abgewählt oder
  fehlgeschlagen). „Fertig (ohne UT)“ erscheint nur, wenn wirklich keine Untertitel übernommen oder
  exportiert wurden. **Bekannte FFmpeg-Einschränkung (AUD3-006):** Der MOV/MP4-Muxer setzt die erste
  `mov_text`-Spur zusätzlich auf `default=1`, auch wenn die Quelle `default=0` hat und
  `-disposition:s:0 0` bzw. `-default_mode` (`passthrough`, `infer`, `infer_no_subs`) gesetzt ist.
  Die App übergibt die Quellkennzeichnung korrekt; eine Änderung wäre Container-Manipulation und
  ist nicht Teil des Programms.
- **Tonspuren:** Nicht übernommene Tonspuren werden dauerhaft gemeldet: inkompatibel („nicht
  MP4-fähig und nicht übernommen“) getrennt von bewusst abgewählt („bewusst abgewählt und nicht
  übernommen“), in Statuszelle, Tooltip, Protokoll und Abschluss. Vollständig übernommene Tonspuren
  erzeugen keine Warnung.
- **Fehler und Prüfung:** Fehler nennen ihren Grund sofort in der Statuszeile und dauerhaft als
  Tooltip an der Statuszelle; die angefangene temporäre Ausgabe wird entfernt, eine vorhandene MP4
  bleibt erhalten. Die abschließende Paket-/Dauerprüfung blockiert nicht: Abweichungen sind eine
  Warnung im Protokoll, am Job und in der Abschlussmeldung (kein Fehler). Vorhandene MP4 werden ohne
  ausdrückliche Freigabe nie überschrieben; mit Freigabe nur, wenn die Zieldatei seit der Abfrage
  unverändert ist. Ersetzt wird atomar über eine temporäre Datei im Zielordner
  (`File.Replace`, Fallback für Netzlaufwerke).
- **Quellenschutz:** Keine Zieldatei darf eine Quelle desselben oder eines anderen Jobs sein.
  Prüfung über Dateiidentität (Datenträger + Dateiindex, erkennt Hardlinks/Symlinks und andere
  Schreibweisen) sowie normalisierten Pfad; Registrierungen nutzen stabile Tokens. Aktive Ziele und
  Quellenreservierungen aus dem Spurdialog sind gegenseitig exklusiv: gemeinsames
  `LaufKontext.SchutzLock` macht Prüfung und Registrierung atomar. Bestätigte externe Tonspuren
  werden in den laufenden Laufkontext übernommen und beim Job über dessen Quellen geschützt; wird
  eine bestätigte Spur später entfernt, bleibt sie nicht dauerhaft gesperrt.

### Architektur

Alles in `src/WpfMain.cs` (eine Datei, ca. 8.300 Zeilen):

- `Texte` – alle sichtbaren Texte als DE/EN-Paare; Sprache aus `CurrentUICulture`, übersteuerbar.
  Dynamische Texte (Spurname, Kompatibilitätsgründe, Sprach-, Dateiinfo- und Fehlermeldungen) liegen
  ebenfalls hier.
- `Spur` – eine Quelle-Spur (Typ, Codec, Sprache, Titel, Standard, Forced, Kompatibilität, Grund,
  externe Datei, Versatz, Auswahl, Untertitel-Export).
- `Job` – eine Datei mit `INotifyPropertyChanged`, Status, Hinweisen und Zählern (übernommene UT,
  Exporte, verworfene Tonspuren, weitere Videos).
- `Helfer` – `ffprobe`-Aufrufe, Sprach-/Größendarstellung, Prozessbaum-Beenden, Dateiidentität,
  Portable-Pfade (`ProgrammOrdner`, `LetzterOrdnerMerken`).
- `LaufKontext` – bündelt Prozesse, Tasks und Finalisierungen eines Laufs; hält Quellen,
  Reservierungen und Ziele unter dem gemeinsamen `SchutzLock`; `BereitstellenGeschuetzt` prüft den
  Quellenschutz atomar um das Bereitstellen.
- `QuellschutzSitzung` – vermittelt Reservierungen zwischen langlebigem Dialogkontext und laufendem
  Laufkontext (stabile Tokens, verzögerte Freigabe bis zum tatsächlichen Analyseende).
- `MainWindow` – XAML als Zeichenkette mit `$PLATZHALTER$`, ersetzt in `XamlBauen()`, dann
  `XamlReader.Parse`; Scheduler (`_warteschlange`, `_slots[3]`, `StarteNaechsten`), Analyse samt
  Cache, `StarteFfmpeg`/`Arbeite`, Untertitel-Extraktion, Prüfung, Abschluss, Dateiinformationen;
  seit v3.74 zusätzlich `ErmittleZeitBefund` (Rastererkennung), `LaufeMp4FpsMod` + `AudioVersatzMs`
  (Zeitstempelkorrektur), `ZeitBefund` (Job, Analyse-Cache, `AnalyseLauf`).
- `SpurDialog` – Spurauswahl und externe Audiodateien; analysiert im Hintergrund, reserviert
  Quellen und übernimmt nur ausgewählte Spuren in den Job.
- `Protokoll` – Ringpuffer fürs Fenster und Logdatei unter `log\` (Rotation 20 Dateien / 5 MB);
  Schreibfehler werden gemeldet.
- `build.ps1` – kompiliert mit `csc.exe` (.NET Framework 4.8), prüft Version und Kollisionen vor
  jeder Änderung, schreibt atomar nach `dist\` und kopiert nach `1Ausgabe\` (`-Test` nur nach
  `dist\test\`). `tools/make-icon.ps1` erzeugt `src\app.ico` aus der Logo-Vorlage.

### Entscheidungen (und warum)

1. **WPF statt WinForms.** WinForms ließ sich unter 175 % nicht zuverlässig skalieren.
2. **Remux statt Neukodierung.** Zweck des Programms; Kodierung kostet Qualität und Zeit.
3. **Vorhandene MP4 nicht ohne Freigabe überschreiben.** Status „Vorhanden“; Überschreiben nur
   nach Rückfrage und nur für die unveränderte Zieldatei.
4. **Pause = Nachschub stoppen.** Laufende Dateien laufen zu Ende; die Parallelität bleibt gesperrt
   und der Scheduler überschreitet sie nie.
5. **Prüfung nach jeder Datei, als Warnung.** Schutz vor kaputten Ausgaben, ohne eine
   lauffähige Ausgabe wegen kleiner Abweichungen zu verwerfen.
6. **Untertitel = Hinweis, kein Fehler.** Text-Forced wird nach `mov_text` konvertiert; alle anderen
   nicht MP4-fähigen Spuren bleiben Hinweis und können separat exportiert werden. Die erste
   `mov_text`-Spur erhält vom FFmpeg-Muxer zusätzlich `default=1` (dokumentierte Einschränkung).
7. **`dist/` und `1Ausgabe/` nicht versioniert.** Die EXE liegt am Release; der Quellcode bleibt
   allein im Repo.
8. **Sprache aus dem System, nicht per Umschalter.** Kein zusätzliches Bedienelement; `-sprache`
   nur als Übersteuerung für Tests und Support.
9. **Logo aus einer Vorlage.** PNG-Ressource für das Fenster, ICO in der EXE; beide stammen aus
   `1Bilder/`. Jede Version wird zusätzlich nach `1Ausgabe/` kopiert.
10. **Quellenschutz atomar.** Prüfung und Registrierung von Quellen, Reservierungen und Zielen
    laufen unter einem gemeinsamen Lock; Dateiidentität statt bloßem Pfadvergleich. Der Schutz
    bleibt während laufender Prozesse und Analysen erhalten und endet danach.
11. **Alle Spuren übernehmen, Verlust nur mit Zustimmung.** Dynamisches Mapping je ausgewählter
    Spur, Dispositionen und Metadaten werden übertragen. Audio/Untertitel gelten für die ganze
    Datei. Nicht übernommene oder abgewählte Spuren werden dauerhaft und getrennt gemeldet.
12. **Zeitstempel-Korrektur per `mp4fpsmod`, nicht per Neukodierung und nicht per `-r`/`setts` (v3.74).**
    `-r`/`-fps_mode` ändern bei `-c copy` nichts; ffmpeg-`setts` mit einfacher PTS-Rundung ist bei
    Spaceballs nicht eindeutig (B-Frames, 18 Kollisionen in 600 PTS). `mp4fpsmod` schreibt CTS/DTS
    korrekt (Anzeigereihenfolge/Hashes getestet identisch). **Ohne `-c`** (DTS-Kompression
    verfälscht avg_frame_rate, mit `-d` auch r_frame_rate). `-d` = (Audio-Start − Video-Start) ms.
    MP4-Quellen nur bei Befund, nie in-place; unauffällige Dateien bleiben unverändert.
13. **Bei Unsicherheit online recherchieren (Nutzerregel 2026-12-26).** Vor Behauptung/Umsetzung
    offizielle Doku, Issues, Foren prüfen und die Quelle festhalten; lokale Tests ergänzen das.

### Fallstricke (teuer gelernt)

- `ffprobe -of csv=p=0` liefert **Codec zuerst, Typ danach** (`h264,video`).
- Fortschritt nur über `-progress pipe:1`; `-stats` schreibt auf stderr.
- Screenshots/`GetWindowRect` brauchen eine **DPI-fähige** Shell (`SetProcessDPIAware()`); bei
  verdeckten Fenstern `PrintWindow` mit Flag 2 nutzen.
- `ProcessStartInfo.ArgumentList` gibt es im .NET Framework nicht; Argumente als String quoten.
- `UIAutomationClient` scheitert in **PowerShell 7**; mit `powershell.exe` (5.1) funktioniert es.
- ffmpeg bei Abbruch killen und die angefangene Zieldatei löschen; die temporäre Datei gehört immer
  zum Task (lokale Variable), nicht zum Job.
- Testdateien nie in Nutzer-Videoordnern anlegen; `%TEMP%` verwenden.
- ICO für `System.Drawing.Icon`/csc **klassisch als DIB** schreiben (32 bpp, bottom-up, AND-Maske);
  PNG-Einträge lehnt die Icon-Klasse ab. `byte[]` aus einer PowerShell-Funktion mit `,$arr`
  zurückgeben, sonst zerlegt PowerShell das Array in Einzelbytes.
- `ItemContainerStyle` mit `BasedOn='{StaticResource {x:Type ListViewItem}}'` lässt sich über
  `XamlReader.Parse` **nicht** auflösen; Tooltip direkt an die Zell-`TextBlock` binden.
- PowerShell-Variablen sind case-insensitiv; in Testskripten nicht `$a`/`$A` mischen.
- `-default_mode` beim MOV/MP4-Muxer ändert nichts daran, dass die erste `mov_text`-Spur
  `default=1` erhält (mit FFmpeg 9.1 praktisch belegt).
- `-r 24000/1001` (auch `-r:v:0`, `-fps_mode cfr`) mit `-c copy` ändert die PTS nicht.
  ffmpeg-`setts` mit `round((PTS−Start)/Framedauer)` kollidiert bei Spaceballs (18 Duplikate in
  600 PTS, weil die 30-fps-Rasterung die Frame-Indizes nicht eindeutig abbildet) → `mp4fpsmod`.
- `mp4fpsmod -c` (DTS-Kompression) verfälscht `avg_frame_rate` (23,9826 statt 24000/1001) und mit
  `-d` auch `r_frame_rate` (48000/1001) → immer ohne `-c`. `-d` positiv verzögert Audio nach hinten
  (falsche Richtung für Spaceballs); benötigt wird `-d` = Audio-Start − Video-Start (negativ).
- `mp4fpsmod` setzt Video auf 0 (Edit-Listen werden neu geschrieben); ohne `-d` geht der
  ursprüngliche A/V-Versatz (Spaceballs 0,1 s) verloren. Bei kleinen Clips ändert sich die
  Audio-Dauer leicht (12,000 → 12,032 s); Audio-Pakete/Hash bleiben gleich.
- `r_frame_rate`/`avg_frame_rate` allein erkennen den 23,9-Hz-Bug nicht (MKV mit ms-Rundung kann
  23,983/23,917 zeigen; eine gerasterte Datei kann 24000/1001 melden). Das PTS-Muster entscheidet.
  Toleranz der Standardrate 1 %, Wahl über die Nähe.

### Offene Punkte / Prüfgrenzen

- Erster Lauf über echte Serienordner (viele Dateien, Netzwerkpfad) und Spultest in Kodi.
- Pause-Semantik ist dokumentiert, mit sehr langen Dateien aber nicht praktisch geprüft.
- Bildbasierte Forced-Untertitel (PGS/VobSub) sind ohne passende Testmedien nur über Code und
  temporäre Hooks geprüft.
- AUDIT-003 ist mit v3.73 fachlich abgeschlossen; AUD3-006 bleibt als FFmpeg-Muxer-Einschränkung
  dokumentiert. Details und Belege stehen in `MKV-MP4-AUDIT-003.md` (Nachträge), der Checkliste und
  `AGENT_STATUS.md`.
- Kein Tag/Release ohne ausdrückliche Freigabe; keine GitHub Actions/Cloud-Builds (Kostensperre).

### Nächster Schritt

1. Bei Änderungen Version in `version.txt` anheben und `pwsh -NoProfile -File .\build.ps1` ausführen
   (vorhandene EXEs nie überschreiben).
2. Prüfung, Commit und regulärer Push nach `main`; CI-Auslöser vorher prüfen.
3. Release nur auf Freigabe: `gh release create v<version> --title "v<version>" --notes-file RELEASE_NOTES.md --target main`
   und `gh release upload v<version> dist\mkv2mp4_v<version>.exe`.

---

## English

The authoritative running status is `AGENT_STATUS.md` (German); project rules are in `AGENTS.md`;
usage and build instructions are in `README.md` (German/English/Russian). This document describes the
architecture and decisions as of **v3.74** (base); addenda for v3.81–v3.89 are in the German section.

### Goal

Remux MKV files into MP4 losslessly (`-c copy`) so Kodi can seek without stutter. No re-encoding:
codecs, bitrate, resolution and frame rate stay unchanged. External audio files can be added and
their tracks are copied as streams.

Since v3.74, `.mp4` sources are accepted as well. The **23.9 Hz bug** (timestamp grid defect:
e.g. 23.976 fps content with packet timestamps in a 30 fps grid) is detected on load, reported
after loading (status line with names, counter, tooltip, log) and corrected automatically while
remuxing via `mp4fpsmod` (stream copy, video data bit-identical, target rate e.g. 24000/1001, no
re-encoding). MP4 sources are only queued for repair when affected: output is
`<Name>_korrigiert.mp4` next to the source, the source is never touched; unaffected MP4 yields no
job.

### State (base v3.74; updated by the addenda above)

- **Repo:** `https://github.com/immerzu/mkv2mp4`, branch `main`. Every version is committed and
  pushed; a tag/release (EXE upload) is created only on explicit approval.
- **EXE locations:** `dist\mkv2mp4_v<version>.exe` and `1Ausgabe\mkv2mp4_v<version>.exe`; neither
  folder is versioned. Existing numbered EXEs are never overwritten.
- **UI:** WPF, DPI-independent (`PerMonitorV2`), bilingual. German for a German Windows display
  language, otherwise English; override with `-sprache de|en`. All visible strings are DE/EN pairs
  in `Texte`, including the track dialog and file information.
- **Portable:** The directory of the running EXE is the only place for program-owned files:
  `lastdir.txt` directly there, logs and ffmpeg diagnostics in `log\` (at most 20 files, 5 MB each
  with continuation files). No registry, no `%APPDATA%`, no `%TEMP%`, no falling back to the
  working directory. Write errors are reported as a clear message in the window's log.
- **Source/target:** Every MP4 is placed next to its MKV (same name, `.mp4`). There is no separate
  target folder. Folders are scanned recursively without a depth limit; junctions/symlinks are not
  followed. Sources may be `.mkv` or `.mp4`; affected MP4 sources produce `<Name>_korrigiert.mp4`
  (never in-place).
- **23.9 Hz bug (v3.74):** `ErmittleZeitBefund` checks `avg_frame_rate`/`time_base` and a PTS
  sample of the first 600 packets; see the German section for the criteria. The result is cached
  with the analysis and shown in status line, counter, tooltip and log. `LaufeMp4FpsMod` runs
  `mp4fpsmod -r 0:p/q [-d delayMs] -o target source` (**without `-c`**): directly on MP4 sources,
  after an ffmpeg remux to a temporary `…part.roh.mp4` for MKV sources. `-d` = (audio start − video
  start) ms preserves the A/V offset. `mp4fpsmod.exe` v0.29 x64 lives in `tools\` and is copied
  next to the EXE by `build.ps1`; found via `Helfer.FindTool` (EXE folder, PATH).
- **Loading:** `-quelle` loads at start; `-dateien` adds files, `-autostart` starts automatically.
  Drag and drop of a folder or file sets the source and loads asynchronously. Analysis runs in the
  background; successful unchanged analyses are cached and reused, file changes trigger a new
  analysis.
- **Conversion:** 1–3 parallel jobs (the scheduler enforces the selected limit strictly; the
  selector is locked while running or paused). Per-file progress comes from `ffmpeg -progress`;
  overall bar and counters follow. Pause stops feeding, running files finish. Cancel terminates
  processes, removes the own temporary output and keeps an existing MP4 untouched. Start resumes
  pending files without rescanning.
- **Tracks:** All compatible video and audio tracks and MP4-capable subtitles are copied as streams;
  language, title, default and forced flags are carried over. Further video tracks that were not
  selected are reported as "Done (1st video)". The track dialog shows tracks, compatibility and
  reasons and allows selection, language, title, default, time offset and separate subtitle export.
  External audio files are copied as streams with one input per selected track (no `-shortest`, no
  runtime correction).
- **Subtitles:** Subtitles that do not fit MP4 are a hint, not a failure. They can be saved
  separately as SRT/ASS/SUP next to the MKV. Forced text subtitles are converted to `mov_text` and
  included with `forced=1`; image-based forced subtitles trigger the existing warning/decision.
  Status cell, tooltip, log and summary correctly distinguish: included in MP4, saved separately,
  actually not included (deselected or failed). "Done (no subs)" appears only when no subtitle was
  included or exported at all. **Known FFmpeg limitation (AUD3-006):** the MOV/MP4 muxer also sets
  the first `mov_text` track to `default=1`, even if the source has `default=0` and
  `-disposition:s:0 0` or `-default_mode` (`passthrough`, `infer`, `infer_no_subs`) is used. The app
  passes the source flag correctly; changing it would require container manipulation, which is not
  part of the program.
- **Audio tracks:** Dropped audio tracks are reported permanently: incompatible ("not MP4-compatible
  and not copied") separately from deliberately deselected ("deliberately deselected and not
  copied"), in the status cell, tooltip, log and summary. Fully included audio produces no warning.
- **Errors and verification:** Errors show their reason immediately in the status bar and
  permanently as a tooltip on the status cell; the partial temporary output is deleted, an existing
  MP4 is kept. The final packet/duration check does not block: deviations are a warning in the log,
  on the job and in the final summary (not an error). Existing MP4 files are never overwritten
  without explicit approval; with approval only if the target is unchanged since the prompt. The
  target is replaced atomically via a temporary file in the target folder (`File.Replace`, fallback
  for network shares).
- **Source protection:** No target may be a source of the same or another job. Identity is checked
  via Windows file identity (volume + file index, covering hard links, symlinks and other spellings)
  and normalised path; registrations use stable tokens. Active targets and source reservations from
  the track dialog are mutually exclusive: the shared `LaufKontext.SchutzLock` makes check and
  registration atomic. Confirmed external audio tracks are handed over to the running context and
  protected through the job's sources; once a confirmed track is removed later, it is not locked
  permanently.

### Architecture

Everything is in `src/WpfMain.cs` (one file, about 8,300 lines):

- `Texte` – every visible string as a DE/EN pair; language from `CurrentUICulture`, overridable.
  Dynamic texts (track names, compatibility reasons, language, file info and error messages) live
  here too.
- `Spur` – one source track (type, codec, language, title, default, forced, compatibility, reason,
  external file, offset, selection, subtitle export).
- `Job` – one file with `INotifyPropertyChanged`, status, hints and counters (included subtitles,
  exports, dropped audio tracks, extra videos).
- `Helfer` – `ffprobe` calls, language/size formatting, process tree termination, file identity,
  portable paths (`ProgrammOrdner`, `LetzterOrdnerMerken`).
- `LaufKontext` – bundles processes, tasks and finalisations of a run; keeps sources, reservations
  and targets under the shared `SchutzLock`; `BereitstellenGeschuetzt` checks source protection
  atomically around publishing.
- `QuellschutzSitzung` – mediates reservations between the long-lived dialog context and the
  running context (stable tokens, delayed release until the analysis has really finished).
- `MainWindow` – XAML as a string with `$PLACEHOLDERS$` replaced by `XamlBauen()`, then parsed with
  `XamlReader.Parse`; scheduler (`_warteschlange`, `_slots[3]`, `StarteNaechsten`), analysis and
  cache, `StarteFfmpeg`/`Arbeite`, subtitle extraction, verification, summary, file information;
  since v3.74 also `ErmittleZeitBefund` (grid detection), `LaufeMp4FpsMod` + `AudioVersatzMs`
  (timestamp correction), `ZeitBefund` (job, analysis cache and `AnalyseLauf`).
- `SpurDialog` – track selection and external audio files; analyses in the background, reserves
  sources and hands only selected tracks over to the job.
- `Protokoll` – ring buffer for the window and log file under `log\` (rotation 20 files / 5 MB);
  write errors are reported.
- `build.ps1` – compiles with `csc.exe` (.NET Framework 4.8), checks version and collisions before
  any change, writes atomically to `dist\` and copies to `1Ausgabe\` (`-Test` only to `dist\test\`).
  `tools/make-icon.ps1` creates `src\app.ico` from the logo template.

### Decisions (and why)

1. **WPF instead of WinForms.** WinForms did not scale reliably at 175 %.
2. **Remux instead of re-encoding.** That is the purpose; encoding costs quality and time.
3. **Never overwrite existing MP4 files without approval.** Status "Present"; overwrite only after
   confirmation and only for the unchanged target.
4. **Pause = stop feeding.** Running files finish; the parallelism selector stays locked and the
   scheduler never exceeds the selected limit.
5. **Verification after every file, as a warning.** Protects against broken output without throwing
   away a playable result because of small deviations.
6. **Subtitles = hint, not an error.** Forced text is converted to `mov_text`; all other
   incompatible tracks remain hints and can be exported separately. The FFmpeg muxer additionally
   sets the first `mov_text` track to `default=1` (documented limitation).
7. **`dist/` and `1Ausgabe/` are not versioned.** The EXE is kept at the release; only source code
   lives in the repo.
8. **Language from the system, not a switch.** No extra control; `-sprache` is a test/support
   override only.
9. **Logo from one template.** PNG resource for the window, ICO inside the EXE; both come from
   `1Bilder/`. Every version is also copied to `1Ausgabe/`.
10. **Source protection is atomic.** Checking and registering sources, reservations and targets
    share one lock; file identity is used instead of plain path comparison. Protection lasts while
    processes and analyses run and ends afterwards.
11. **Keep all tracks, lose only with consent.** Dynamic mapping per selected track, dispositions
    and metadata are carried over. Audio/subtitles apply to the whole file. Tracks not copied or
    deselected are reported permanently and separately.
12. **Timestamp correction via `mp4fpsmod`, not re-encoding, not `-r`/`setts` (v3.74).** `-r`/
    `-fps_mode` do nothing with `-c copy`; ffmpeg `setts` with simple PTS rounding is not unique
    for Spaceballs (B-frames, 18 collisions in 600 PTS). `mp4fpsmod` writes CTS/DTS correctly
    (display order/hashes tested identical). **Without `-c`** (DTS compression distorts
    avg_frame_rate and, with `-d`, r_frame_rate). `-d` = (audio start − video start) ms. MP4
    sources only when affected, never in-place; unaffected files stay unchanged.
13. **Research online when unsure (user rule 2026-12-26).** Check official docs, issues and forums
    before claiming or implementing, and record the source; local tests complement this.

### Pitfalls (learned the hard way)

- `ffprobe -of csv=p=0` returns **codec first, type second** (`h264,video`).
- Progress only via `-progress pipe:1`; `-stats` writes to stderr.
- Screenshots/`GetWindowRect` need a **DPI-aware** shell (`SetProcessDPIAware()`); for covered
  windows use `PrintWindow` with flag 2.
- `ProcessStartInfo.ArgumentList` does not exist in the .NET Framework; quote a single string.
- `UIAutomationClient` fails in **PowerShell 7**; use `powershell.exe` (5.1).
- Kill ffmpeg on cancel and delete the partial target; the temporary file belongs to the task (local
  variable), not to the job.
- Never create test files in user video folders; use `%TEMP%`.
- ICO for `System.Drawing.Icon`/csc must be DIB (32 bpp, bottom-up, AND mask); the icon class
  rejects PNG entries. Return `byte[]` from a PowerShell function with `,$arr`.
- `ItemContainerStyle` with `BasedOn='{StaticResource {x:Type ListViewItem}}'` cannot be resolved
  through `XamlReader.Parse`; bind the tooltip directly to the cell `TextBlock`.
- PowerShell variables are case-insensitive; do not mix `$a`/`$A` in test scripts.
- The MOV/MP4 muxer's `-default_mode` does not prevent the first `mov_text` track from getting
  `default=1` (verified with FFmpeg 9.1).
- `-r 24000/1001` (also `-r:v:0`, `-fps_mode cfr`) with `-c copy` does not change PTS. ffmpeg
  `setts` with `round((PTS−start)/frame)` collides on Spaceballs (18 duplicates in 600 PTS; the
  30 fps grid does not map uniquely to frame indices) → use `mp4fpsmod`.
- `mp4fpsmod -c` (DTS compression) distorts `avg_frame_rate` (23.9826 instead of 24000/1001) and,
  with `-d`, `r_frame_rate` (48000/1001) → always without `-c`. Positive `-d` delays audio
  (wrong direction for Spaceballs); required is `-d` = audio start − video start (negative).
- `mp4fpsmod` sets video to 0 (edit lists rewritten); without `-d` the original A/V offset
  (Spaceballs 0.1 s) is lost. For small clips the audio duration changes slightly (12.000 →
  12.032 s); audio packets/hash stay identical.
- `r_frame_rate`/`avg_frame_rate` alone do not detect the 23.9 Hz bug (MKV ms rounding may show
  23.983/23.917; a gridded file may report 24000/1001); the PTS pattern decides. Standard rate
  tolerance 1 %, nearest candidate.

### Open points / limits of verification

- First run over real show folders (many files, network path) and a seek test in Kodi.
- Pause semantics are documented but have not been exercised with very long files.
- Image-based forced subtitles (PGS/VobSub) have only been verified via code and temporary hooks,
  without suitable test media.
- AUDIT-003 is functionally closed with v3.73; AUD3-006 remains documented as an FFmpeg muxer
  limitation. Details and evidence are in `MKV-MP4-AUDIT-003.md` (addenda), the checklist and
  `AGENT_STATUS.md`.
- No tag/release without explicit approval; no GitHub Actions/cloud builds (cost freeze).

### Next step

1. On changes bump the version in `version.txt` and run `pwsh -NoProfile -File .\build.ps1`
   (existing EXEs are never overwritten).
2. Verify, commit and push regularly to `main`; check CI triggers first.
3. Release only on approval: `gh release create v<version> --title "v<version>" --notes-file RELEASE_NOTES.md --target main`
   and `gh release upload v<version> dist\mkv2mp4_v<version>.exe`.
