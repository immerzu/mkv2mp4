# mkv2mp4 — Projektregeln

**Sprache:** Deutsch (Code, Pfade, Kommandos bleiben im Original).

## Was das Programm tut

MKV- und TS-Dateien verlustfrei in MP4 umpacken (Remux, `-c copy`). **Kein Neukodieren** — Bitrate,
Auflösung und Bildrate müssen unverändert bleiben. Grund: Ruckler beim Spulen in Kodi.

**Quellen sind `.mkv`, `.mp4` und `.ts`** (Groß/Klein egal; Dateiauswahl, Drag & Drop, Ordner,
Kommandozeile; alle Einlesewege nutzen `IstQuelldatei`). Bei
MP4-Quellen wird nur repariert, was den Zeitstempel-Rasterfehler hat; das Ziel ist
`<Name>_korrigiert.mp4` neben der Quelle, die Quelle selbst wird nie überschrieben. Eine
unauffällige MP4 ergibt keinen Job (kein sinnloses MP4→MP4-Umpacken).

**TS-Quellen (seit v3.90):** `.ts` (MPEG-Transportstrom) ist auf allen Einlesewegen eine Quelle wie
`.mkv`; das Ziel ist `<Name>.mp4` neben der Quelle, die Quelle bleibt unangetastet. Es gilt
ausschließlich Stream Copy (kein Neukodieren); Paketzahlen, Bildrate, Auflösung und der
Audio-/Video-Versatz (Startdifferenz) bleiben erhalten. Datenspuren wie `timed_id3` werden nicht
übernommen (Hinweis, kein Abbruch). Nicht MP4-fähige Codecs (z. B. MPEG-2-Video, MP2) und Dateien
ohne eigene Tonspur werden mit Grund als Fehler geführt und nie gestartet. `.m2ts`/`.mts` bleiben
außerhalb des Umfangs.

**23,9-Hz-Bug (Zeitstempel-Rasterfehler), seit v3.74:** Inhalt mit einer üblichen Bildrate
(`avg_frame_rate`, z. B. 23,976 fps), dessen Paket-Zeitstempel in einem gröberen Raster liegen
(z. B. 30 fps: Abstände 33,3/66,7 ms → Kodi liest 30,000 fps und fällt auf 60 Hz zurück).
- **Erkennung beim Einlesen:** Header-Abfrage (`avg_frame_rate`, `time_base`) + PTS-Stichprobe der
  ersten 600 Pakete; Feinraster = kleinster häufiger PTS-Abstand; `avg` muss nahe einer üblichen
  Rate liegen (nächstgelegene von 23,976/24/25/29,97/30/50/59,94/60 innerhalb 1 %); Abstände
  ganzzahlige Vielfache des Feinrasters (Toleranz 0,15 für MKV-Millisekunden). Nur Dateien mit genau
  einer Hauptvideospur. Stichprobe 600 Pakete (Grenze, dokumentiert).
- **Hinweis nach dem Einlesen (vor jeder weiteren Handlung):** Nach dem Einlesen (und nach
  hinzugefügten Dateien) erscheint ein modaler Dialog „23,9-Hz-Bug erkannt“ (OK) mit der Liste der
  betroffenen Dateien (bis 15 Namen + „… und n weitere“), der Anzahl „In Ordnung (kein Bug): m
  Datei(en)“ und dem Hinweis, dass die betroffenen Dateien beim Umpacken ohne Neukodierung
  korrigiert werden. Der Dialog erscheint auch bei `-autostart` und blockiert bis OK. Zusätzlich:
  Statuszeile (Anzahl + bis 3 Namen), Kopf-/Titelzähler „… mit 23,9-Hz-Bug“, Tooltip am Job,
  Protokollzeile je Datei; in der Statusspalte steht je geprüfter Datei „· OK“ (kein Bug) oder
  „· 23,9-Hz-Bug“ (betroffen). Nicht betroffene Dateien werden nicht verändert.
- **Korrektur der Zeitstempel automatisch beim Umpacken mit `mp4fpsmod`** (Stream Copy, `-c copy`,
  Videodaten bitgleich, keine Frames verworfen/dupliziert, kein Neukodieren):
  - MP4-Quelle: `mp4fpsmod -r 0:<p>/<q> [-d <delayMs>] -o <ziel> <quelle>` direkt auf die Quelle.
  - MKV-Quelle: erst ffmpeg-Remux (`-c copy`) in eine temporäre MP4, dann `mp4fpsmod` auf diese
    Zwischendatei; Zwischendatei wird gelöscht.
  - **`-c` (DTS-Kompression) NICHT verwenden:** verfälscht `avg_frame_rate` (gemessen 23,9826 statt
    24000/1001) und mit `-d` sogar `r_frame_rate`. Ohne `-c`: `r_frame_rate=avg_frame_rate=p/q`,
    PTS/DTS exakt q-Schritte in Zeitbasis 1/p, DTS monoton und ≤ PTS.
  - **A/V-Versatz (`-d`):** `mp4fpsmod` setzt das Video auf 0. `-d` = (Audio-Start − Video-Start) in ms
    der Eingabe (z. B. Spaceballs: 0 − 0,1 s = −100 ms; 5-Min-Abschnitt 0,106667 s → −107 ms).
    Der Versatz wird per ffprobe (`stream=start_time`) ermittelt; |Delay| ≤ 1 ms → kein `-d`.
  - **Fortschritt (seit v3.76):** `LaufeMp4FpsMod` liest **stderr** zeilenweise (mp4fpsmod schreibt
    „Writing chunk i/N“ auf stderr; stdout ist leer – gemessen); „Writing chunk i/N“
    wird auf den Bereich der Bearbeitung abgebildet und über `MeldeFortschritt` gemeldet. MP4-Quelle:
    mp4fpsmod 0–50 %; MKV mit Korrektur: ffmpeg 0–25 %, mp4fpsmod 25–50 %; MKV ohne Korrektur:
    ffmpeg 0–50 %; danach die Paketprüfung 50–100 %. `MeldeFortschritt` setzt den Job-Prozentwert,
    `StatistikAktualisieren()` aktualisiert Zeilenbalken und Gesamtfortschritt.
- **`mp4fpsmod.exe` (v0.29 x64, GitHub nu774/mp4fpsmod, Public Domain außer mp4v2/getopt laut
  `tools/mp4fpsmod_COPYING.txt`)** liegt in `tools\`; `build.ps1` kopiert sie neben die EXE
  (`dist\`, `1Ausgabe\`, `dist\test\`). Das Programm sucht sie wie ffmpeg/ffprobe im
  EXE-Verzeichnis und PATH (`Helfer.FindTool`). Fehlt sie bei einer betroffenen Datei → Fehler mit
  Grund, temporäre Datei wird gelöscht. `tools\mp4fpsmod_README.txt` = Dokumentation.
- **Gegenprobe:** `r_frame_rate`/`avg_frame_rate` allein reichen nicht (MKV mit ms-Rundung zeigt
  scheinbar 23,976; umgekehrt kann eine gerasterte Datei `r_frame_rate=24000/1001` melden). Das
  PTS-Muster entscheidet. Mehr als eine Hauptvideospur → kein Befund/keine Korrektur.

**Videodateien ohne eigene Tonspur (seit v3.89):** Liefert die Spurenanalyse keine eigene Audiospur
(`Typ=="audio"`, nicht extern), wird die Datei als roter Fehlerstatus „Fehlerhaft – ohne Tonspur“
geführt (`Job.OhneTonspur`, `Fehler="Ohne Tonspur"`), auch bei vorhandenem Ziel, unauffälliger MP4
oder 23,9-Hz-Befund. `HatKonvertierbareHauptspur` schließt sie aus allen Startpfaden aus
(Einreihen, StarteNaechsten, Starten, Autostart); vorhandene Zieldateien bleiben unverändert.

Zusätzlich lassen sich im Spurdialog externe Audiodateien (MKV, MKA, MP4, M4A, MP3, AAC, AC3,
E-AC3, DTS, FLAC, OPUS, OGG, WAV u. a.) hinzufügen und ihre Tonspuren einzeln übernehmen. Auch
dort gilt ausschließlich Stream Copy; kein `-shortest`, keine Laufzeitkorrektur. Sprache, Titel,
Standardkennzeichnung und ein Millisekunden-Versatz sind je externer Spur einstellbar.

**Quellenschutz (verbindlich):** Keine Zieldatei darf eine Quelle desselben oder eines anderen Jobs
sein. Die Prüfung erfolgt über die Windows-Dateiidentität (Datenträger + Dateiindex, erkennt auch
Hardlinks/Symlinks und andere Schreibweisen). Eine Überschreibfreigabe hebt den Schutz nicht auf.
Während der Spurdialog offen ist, ist der Job aus der Warteschlange genommen. Spurbezeichnungen
werden in MP4 als `handler_name` gespeichert.

## Aufbau

| Datei | Zweck |
|---|---|
| `src/WpfMain.cs` | gesamtes Programm: XAML-Zeichenkette, Job-Steuerung, ffmpeg-Aufrufe, Prüfung |
| `src/app.manifest` | DPI-Awareness (PerMonitorV2) |
| `src/VersionInfo.cs` | wird bei jedem Build erzeugt |
| `build.ps1` | kompiliert mit `csc.exe` aus dem .NET Framework; Release-Build erzeugt auch die portable ZIP (Komponenten-, Hash- und Lizenzprüfung vor jeder Änderung) |
| `version.txt` | Version im Format `x.xx` |
| `src/app.ico` | Programmlogo als Windows-Icon (von `tools/make-icon.ps1` erzeugt) |
| `src/logo.png` | Logo als Bildressource für das Fenster-/Taskleisten-Icon (nicht im Fensterinhalt) |
| `1Bilder/` | gelieferte Logo-Vorlage |
| `tools/make-icon.ps1` | skaliert das Logo und schreibt `src/app.ico` |
| `tools/mp4fpsmod.exe` | mp4fpsmod 0.29 x64 für die Zeitstempel-Korrektur (Doku/Lizenz: `tools/mp4fpsmod_README.txt`, `tools/mp4fpsmod_COPYING.txt`) |
| `tools/bin/` | Build-Eingabe, **nicht versioniert**: `ffmpeg.exe`, `ffprobe.exe` (FFmpeg 9.1-full_build von gyan.dev), Prüfsummen in `build.ps1` |
| `Lizenzen/` | Lizenztexte und Quellcodehinweise (FFmpeg GPLv3/LGPL, Gyan-Buildkonfiguration, mp4fpsmod); werden als `LIZENZEN\` in die portable ZIP kopiert |
| `portable/LIESMICH.txt` | LIESMICH.txt im portablem Paket |
| `tests/` | Regressionstests: `ImportRegression.ps1` (Import, Titel, ohne Tonspur, TS; 30 Fälle), `SameInstanceRegression.ps1` + `SameInstanceHarness.cs` (9 Fälle in derselben Instanz), `PortableRegression.ps1` (portable ZIP funktional), `HardeningRegression.ps1` + `HardeningHarness.cs` (Härtung: Quoting, PATH, `lastdir.txt`, Protokollpuffergrenzen/Verlustkennzeichnung, Timeout, Diagnose, Laufwerkswurzel, `-dateien` mit Semikolon; 12 Szenarien + 3 End-to-End) |
| `RELEASE_NOTES.md` | Produktbeschreibung (EN/DE/RU) für GitHub-Releases |
| `dist/` | EXE des Builds; wird nicht versioniert |
| `1Ausgabe/` | Ablage der Release-EXE und der portablen ZIP; wird nicht versioniert |

## Build und Release

```powershell
# 1. Version anheben (version.txt, z. B. 3.03)
pwsh -NoProfile -File .\build.ps1
# Ergebnis: dist\mkv2mp4_v<version>.exe und 1Ausgabe\mkv2mp4_v<version>_portable.zip
```

**Buildregeln (verbindlich, FIX-048 / MKV-PORTABLE-FIX-001):**

- `build.ps1` prüft **vor jeder Änderung**, ob `dist\mkv2mp4_v<version>.exe`,
  `1Ausgabe\mkv2mp4_v<version>.exe` oder `1Ausgabe\mkv2mp4_v<version>_portable.zip` bereits
  existiert. Ist das der Fall, bricht es mit verständlicher Meldung ab; vorhandene EXEs und ZIPs
  werden nie überschrieben. Vor einem erneuten Build muss `version.txt` angehoben werden.
- Release-Builds prüfen vor jeder Änderung außerdem alle portablen Pflichtkomponenten: `ffmpeg.exe`
  und `ffprobe.exe` (FFmpeg 9.1-full_build von gyan.dev) sowie `mp4fpsmod.exe` mit den in
  `build.ps1` festgeschriebenen SHA-256-Werten (Quellen: `tools\bin\` bzw. `tools\` oder `-ToolsDir`,
  PATH nur Rückfall) und die vollständigen Lizenz-/Hinweisdateien (`Lizenzen\`, `tools\mp4fpsmod_*`,
  `portable\LIESMICH.txt`). Fehlt etwas oder weicht eine Prüfsumme ab, bricht der Build ab, bevor
  EXE oder ZIP entstehen. Eine unvollständige portable Auslieferung kann so nicht erstellt werden.
- Die portable ZIP wird aus einem Staging-Ordner gebaut und vor dem Veröffentlichen gegen das
  Staging validiert (jede Datei vorhanden, gleiche Größe, gleiche Anzahl). EXE, Kopie in
  `1Ausgabe\` und ZIP werden erst danach atomar an ihren Platz verschoben; bei einem Fehler werden
  die in diesem Lauf neu angelegten Ziele wieder entfernt.
- `-Version` muss mit `version.txt` übereinstimmen; EXE-Dateiname und Assembly-Version werden
  daraus abgeleitet und nach dem Build geprüft.
- Kompiliert wird zuerst in eine temporäre Datei im Zielordner; erst nach Erfolg wird sie atomar
  verschoben. Ein fehlgeschlagener Build hinterlässt keine halbe EXE.
- Testbuilds: `pwsh -NoProfile -File .\build.ps1 -Test` schreibt ausschließlich nach
  `dist\test\mkv2mp4_v<version>_test.exe` und nie nach `1Ausgabe\`; sie erzeugen kein ZIP.
  Testbuilds dürfen nicht in die Release-Ablage gelangen.
- `build.ps1` legt `tools\mp4fpsmod.exe` neben die EXE (`dist\`, bei `-Test` `dist\test\`, ohne
  `-Test` auch `1Ausgabe\`); fehlt `tools\mp4fpsmod.exe`, bricht der Build mit Grund ab.
- Inhalt der portablen ZIP: Ordner `mkv2mp4_v<version>\` mit `mkv2mp4_v<version>.exe`,
  `ffmpeg.exe`, `ffprobe.exe`, `mp4fpsmod.exe`, `LIESMICH.txt` und `LIZENZEN\`. Die Hilfsprogramme
  werden **nicht** in die Anwendungs-EXE eingebettet, sondern daneben ausgeliefert.

**Nach jeder Version:** committen und pushen. Ein Release (Tag + Upload der portablen ZIP) wird
**nur auf ausdrückliche Freigabe** des Nutzers angelegt; ohne Freigabe keine Veröffentlichung. Mit Freigabe:

```powershell
gh release create v<version> --title "v<version>" --notes-file RELEASE_NOTES.md --target main
gh release upload v<version> 1Ausgabe\mkv2mp4_v<version>_portable.zip
```

Release-Titel ist **nur** `v<version>` (die Release-Liste zeigt ausschließlich Versionsnummern).
Der Body ist die Produktbeschreibung aus `RELEASE_NOTES.md`: **Englisch als Hauptsprache**, danach
`# Deutsch` und `# Русский` als gleichwertige Abschnitte. Änderungen am Funktionsumfang werden dort
mitgepflegt; bestehende Releases werden mit `gh release edit v<version> --notes-file
RELEASE_NOTES.md` nachgezogen. Dabei gilt: Ein bestehendes Release erhält nur Angaben, die auch für
seine veröffentlichte EXE zutreffen; Funktionen aus späteren, nicht veröffentlichten Ständen
gehören nicht in ältere Release-Bodies, sondern nur in `RELEASE_NOTES.md` für das nächste Release.
Stand 2026-12-31: letztes Release `v3.89` (2026-12-27, veröffentlicht); lokaler Stand `v3.95`
(Härtung, Speicherbegrenzung Protokollpuffer, noch nicht veröffentlicht).
EXE und portable ZIP liegen nur lokal in `dist/` bzw. `1Ausgabe/` (per `.gitignore` ausgeschlossen)
und werden ausschließlich am Release gehandelt.

## Release-Ablage

Jede neue Version wird zusätzlich nach `1Ausgabe/` kopiert (macht `build.ps1` automatisch). Dort
liegen die aktuelle Release-EXE, `mp4fpsmod.exe` und seit v3.91 die vollständige portable ZIP
`mkv2mp4_v<version>_portable.zip`; der Ordner ist nicht versioniert. Die ZIP ist das Release-Asset.

## Logo

Das gelieferte Logo liegt in `1Bilder\MKV zu MP4 Konverter-Icon.png`. Daraus entstehen zwei
Artefakte, die zusammenpassen müssen:

- `src\logo.png` (256 px) — wird als Ressource eingebettet und als Fenster-/Taskleisten-Icon verwendet; im Fensterinhalt wird kein Logo angezeigt.
- `src\app.ico` (16–256 px) — von `tools\make-icon.ps1` erzeugt, per `/win32icon` in der EXE
  (Titelleiste, Taskleiste, Explorer).

Logo ändern: neues Bild nach `1Bilder\` legen, mit `tools\make-icon.ps1 -Quelle …` das ICO neu
bauen und `src\logo.png` neu skalieren (256 px, HighQualityBicubic).

## Sprache der Oberfläche

Deutsch und Englisch, automatisch nach der Windows-Anzeigesprache (deutsch → Deutsch, sonst
Englisch). Übersteuern mit `-sprache de` bzw. `-sprache en`. Alle Texte stehen als DE/EN-Paare in
`Texte`; XAML nutzt `$PLATZHALTER$`, ersetzt in `XamlBauen()`. Neue Texte immer in beiden
Sprachen ergänzen.

## Portable — verbindlich (FIX-013)

**Portable Auslieferung (seit v3.91, MKV-PORTABLE-FIX-001):** `1Ausgabe\mkv2mp4_v<version>_portable.zip`
enthält neben der EXE `ffmpeg.exe`, `ffprobe.exe`, `mp4fpsmod.exe`, `LIESMICH.txt` und `LIZENZEN\`.
Sie funktioniert nach dem Entpacken ohne Installation, Administratorrechte, Internet, FFmpeg in PATH
oder Entwicklerumgebung. Die EXE nutzt immer zuerst die Hilfsprogramme im eigenen Ordner
(`Helfer.FindTool`), PATH nur als Rückfall. Die Hilfsprogramme werden nicht in die Anwendungs-EXE
eingebettet. Der Ordner bleibt frei verschiebbar; Laufzeitdateien entstehen nur daneben.

Das Verzeichnis der **gestarteten EXE** ist der einzige Speicherort für programmeigene Dateien.

- Erlaubt sind direkt dort: `lastdir.txt`. Protokolle `mkv2mp4_<Datum>_<Zeit>.log` liegen im
  Unterordner `log\` (höchstens 20, je 5 MB mit Fortsetzungsdatei; entstehen nach Abschluss eines
  Laufs; wird bei Bedarf angelegt). Vorgabe des Nutzers vom 2026-11-29. Der Dateipuffer hält
  höchstens 5000 noch nicht gespeicherte Zeilen bzw. 4 Mio. gezählte Zeichen; unvermeidbar
  verworfene Zeilen werden beim Speichern als erste Logzeile ausdrücklich gekennzeichnet
  (`Protokoll gekuerzt: N aeltere Zeile(n) nicht gespeichert ...`).
- Verboten: `%APPDATA%`, `%LOCALAPPDATA%`, `%TEMP%`, Registry, Ausweichordner, Abhängigkeit vom
  aktuellen Arbeitsverzeichnis.
- Alle Pfade über `Helfer.ProgrammOrdner()` ableiten (`AppDomain.CurrentDomain.BaseDirectory`);
  neue Dateien immer dort ablegen (Protokolle in `log\`).
- Fehlende Schreibrechte: nur verständlicher Hinweis (Fensterprotokoll), niemals ausweichen.
- Einzige Ausnahme: vom Benutzer gewählte Quell-, Ziel- und Exportpfade.
- Gilt dauerhaft auch für alle künftigen Änderungen.

## Harte Regeln

- **Nie neu kodieren.** Video- und Tonspur-Codecs, die MP4 nicht aufnimmt (z. B. TrueHD), sind ein
  Fehler — nicht umwandeln. DTS ist erlaubt (Stream Copy).
- **Zeitstempel-Korrektur nur per Stream Copy:** `mp4fpsmod` (ohne `-c`), keine Frames
  verwerfen/duplizieren, keine Neukodierung, kein `-shortest`. Video- und Audio-Hash müssen gleich
  bleiben; PTS/DTS des Ziels müssen das exakte Zielraster zeigen (`p/q`, z. B. 24000/1001), DTS
  monoton und ≤ PTS. Die Quelle bleibt unverändert.
- **MP4-Quelle nie in-place:** Ziel ist `<Name>_korrigiert.mp4` neben der Quelle; Quellenschutz
  gilt unverändert. Unauffällige MP4 ergibt keinen Job. Vorhandenes `_korrigiert.mp4` wird ohne
  Freigabe nie überschrieben (Status „Vorhanden“ + Rückfrage).
- **Ohne eigene Tonspur = Fehler (v3.89):** Videodateien ohne eigene Audiospur werden als
  „Fehlerhaft – ohne Tonspur“ (rot) gekennzeichnet und nie gestartet; vorhandene Zieldateien
  bleiben unberührt.
- **Untertitel sind ein Hinweis, kein Abbruch.** Nicht MP4-fähige Untertitel werden nicht in die
  MP4 übernommen; auf Wunsch im Spurdialog einzeln als SRT/ASS/SUP neben der MKV speichern.
  Die Oberfläche zeigt je Datei „Fertig (ohne UT)".
- **Alle kompatiblen Videospuren werden übernommen.** Nicht ausgewählte weitere Videospuren
  werden als „Fertig (1. Video)" gemeldet, nicht still verworfen.
- **Fehler immer mit Grund.** Statuszeile zeigt den Grund beim Auftreten, die Statuszelle dauerhaft
  als Tooltip; ein Fehler löscht seine angefangene Zieldatei.
- **Jede MP4 liegt neben ihrer eigenen MKV** (gleicher Name, Endung `.mp4`) — auch bei Dateien aus
  mehreren Ordnern; kein globaler Zielordner überschreibt das.
- **Dateidatum übernehmen:** Erstellungs- und Änderungszeit der MKV werden auf die fertige MP4
  gesetzt (nach bestandener Prüfung).
- **Ordner werden immer vollständig rekursiv gelesen** (keine Tiefenbegrenzung); Verknüpfungen
  (Junction/Symlink) werden nicht verfolgt, nicht lesbare Unterordner landen im Protokoll.
- **Quelldateien nicht anfassen** (nicht ändern, nicht löschen).
- **Vorhandene MP4 nicht still überschreiben** — als „Vorhanden“ anzeigen; beim Start Rückfrage, „Behalten“ lässt sie unverändert.
- **Keine sensiblen Daten ins Repo:** keine IP-Adressen, Benutzernamen, lokalen Pfade, Tokens.
  Vor jedem Push prüfen.
- **Keine Testläufe auf Produktivdaten.** Testdateien mit ffmpeg in einem Temp-Ordner erzeugen.
- Oberfläche bleibt reaktionsfähig: ffmpeg läuft in Tasks, UI-Updates über den Dispatcher.

## Testläufe (verbindlich)

- Testskripte beenden die gestartete EXE **immer** (auch bei Fehler/Abbruch: `try/finally` +
  `CloseMainWindow`/`Stop-Process`). Keine Testfenster offen stehen lassen.
- Dialoge (Überschreiben, Verlust, Spurauswahl) im Skript **beantworten**, sonst blockiert der
  Test und das Fenster bleibt sichtbar. Vor dem Start prüfen: keine alte Test-EXE läuft noch.
- Testdaten nur in `%TEMP%`, nie in Nutzerordnern; MKV-Quellen unverändert lassen.
- **Regressionstests** (nach Änderungen an Import, Steuerung, Status oder Titel):
  `pwsh -NoProfile -File .\tests\ImportRegression.ps1 [-Exe .\dist\mkv2mp4_v<version>.exe]` (30 Fälle)
  und `pwsh -NoProfile -File .\tests\SameInstanceRegression.ps1 [-Exe …]` (9 Fälle; kompiliert
  `tests\SameInstanceHarness.cs`). Beide nutzen die gebaute EXE, legen Testdateien nur in `%TEMP%`
  an und beenden gestartete EXEs selbst. Zusätzlich für die portable Auslieferung:
  `pwsh -NoProfile -File .\tests\PortableRegression.ps1 [-Zip .\1Ausgabe\mkv2mp4_v<version>_portable.zip]`
  (entpackt die ZIP in `%TEMP%`, startet die EXE mit minimalem PATH, prüft Dateiliste, Hashes,
  MKV/TS-Konvertierung, 23,9-Hz-Korrektur per mitgeliefertem mp4fpsmod, Bevorzugung der
  mitgelieferten Hilfsprogramme und Verschieben des Ordners). Zusaetzlich Haertungstests:
  `pwsh -NoProfile -File .\tests\HardeningRegression.ps1 [-Exe .\dist\mkv2mp4_v<version>.exe]`
  (12 In-Prozess-Szenarien + 3 End-to-End: Quoting, PATH, `lastdir.txt`, Protokollpuffergrenzen
  mit Verlustkennzeichnung, Timeout, Diagnose, Laufwerkswurzel, `-dateien` mit Semikolon,
  Sonderzeichen-Konvertierung). Stand v3.95: 30/30, 9/9, PortableRegression 22/22 und
  HardeningRegression 15/15 (12 Szenarien + 3 End-to-End) bestanden. Ein physisch frisches Windows-Image/VM ist auf dem Buildrechner
  nicht verfuegbar (keine Adminrechte, Windows Sandbox nicht installiert); der minimal gehaltene PATH
  und der unpassende PATH ersetzen diesen Teil.

## Umgebung

- Windows 10/11 (.NET Framework 4.8 ist vorhanden).
- Build: `ffmpeg.exe` und `ffprobe.exe` (FFmpeg 9.1-full_build von gyan.dev, SHA-256 in `build.ps1`)
  in `tools\bin\` (nicht versioniert) oder via `-ToolsDir`; `mp4fpsmod.exe` (v0.29 x64) in `tools\`.
- Auslieferung: Die portable ZIP bringt `ffmpeg.exe`, `ffprobe.exe` und `mp4fpsmod.exe` mit. Ohne ZIP
  sucht die EXE `ffmpeg`/`ffprobe`/`mp4fpsmod` zuerst neben der EXE, dann im PATH.

## Bei Unsicherheit: gezielt online recherchieren (Dauerregel, Nutzeranweisung 2026-12-26)

Wenn die technische Wirkung oder das Verhalten unsicher ist (z. B. ffmpeg-Filter, Container- und
Zeitstempel-Formate, Kodi-Verhalten), vor Behauptung oder Umsetzung online recherchieren
(offizielle Doku, Issues, Foren) und die Quelle/Erkenntnis im Status/Protokoll festhalten.
Sparsam: eine gebündelte Suche pro Frage. Lokale Tests ergänzen die Recherche, ersetzen sie aber
nicht, solange die Wirkung offen ist.

## Dokumentation

- `README.md` — Benutzung und Build.
- `AGENT_STATUS.md` — laufender Stand, Belege, offene Punkte.
- `HANDOVER.md` — Übergabe für ein neues Chat-Fenster.

## Antworten: komprimiert und einfach (Dauerregel, Nutzeranweisung 2026-12-30)

- Immer komprimiert antworten und in einfacher Sprache schreiben.
- Kurze Sätze, klare Wörter, keine unnötigen Fachbegriffe.
- Gilt für alle Agenten hier, auch Unter-, Prüf- und neue Agenten und alle Chatfenster.
- Code, Fachbegriffe, Pfade und IDs bleiben im Original und werden bei Bedarf kurz erklärt.
