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
| `build.ps1` | kompiliert mit `csc.exe` aus dem .NET Framework |
| `version.txt` | Version im Format `x.xx` |
| `src/app.ico` | Programmlogo als Windows-Icon (von `tools/make-icon.ps1` erzeugt) |
| `src/logo.png` | Logo als Bildressource im Fenster (oben rechts) |
| `1Bilder/` | gelieferte Logo-Vorlage |
| `tools/make-icon.ps1` | skaliert das Logo und schreibt `src/app.ico` |
| `tools/mp4fpsmod.exe` | mp4fpsmod 0.29 x64 für die Zeitstempel-Korrektur (Doku/Lizenz: `tools/mp4fpsmod_README.txt`, `tools/mp4fpsmod_COPYING.txt`) |
| `tests/` | Regressionstests: `ImportRegression.ps1` (Import, Titel, ohne Tonspur, TS; 30 Fälle), `SameInstanceRegression.ps1` + `SameInstanceHarness.cs` (9 Fälle in derselben Instanz) |
| `RELEASE_NOTES.md` | Produktbeschreibung (EN/DE/RU) für GitHub-Releases |
| `dist/` | EXE des Builds; wird nicht versioniert |
| `1Ausgabe/` | Ablage der Release-EXE; wird nicht versioniert |

## Build und Release

```powershell
# 1. Version anheben (version.txt, z. B. 3.03)
pwsh -NoProfile -File .\build.ps1
# Ergebnis: dist\mkv2mp4_v<version>.exe
```

**Buildregeln (verbindlich, FIX-048):**

- `build.ps1` prüft **vor jeder Änderung**, ob `dist\mkv2mp4_v<version>.exe` oder
  `1Ausgabe\mkv2mp4_v<version>.exe` bereits existiert. Ist das der Fall, bricht es mit
  verständlicher Meldung ab; vorhandene EXEs werden nie überschrieben. Vor einem erneuten Build
  muss `version.txt` angehoben werden.
- `-Version` muss mit `version.txt` übereinstimmen; EXE-Dateiname und Assembly-Version werden
  daraus abgeleitet und nach dem Build geprüft.
- Kompiliert wird zuerst in eine temporäre Datei im Zielordner; erst nach Erfolg wird sie atomar
  verschoben. Ein fehlgeschlagener Build hinterlässt keine halbe EXE.
- Testbuilds: `pwsh -NoProfile -File .\build.ps1 -Test` schreibt ausschließlich nach
  `dist\test\mkv2mp4_v<version>_test.exe` und nie nach `1Ausgabe\`. Testbuilds dürfen nicht in die
  Release-Ablage gelangen.
- `build.ps1` legt `tools\mp4fpsmod.exe` neben die EXE (`dist\`, bei `-Test` `dist\test\`, ohne
  `-Test` auch `1Ausgabe\`); fehlt `tools\mp4fpsmod.exe`, bricht der Build mit Grund ab.

**Nach jeder Version:** committen und pushen. Ein Release (Tag + EXE-Upload) wird **nur auf
ausdrückliche Freigabe** des Nutzers angelegt; ohne Freigabe keine Veröffentlichung. Mit Freigabe:

```powershell
gh release create v<version> --title "v<version>" --notes-file RELEASE_NOTES.md --target main
gh release upload v<version> dist\mkv2mp4_v<version>.exe
```

Release-Titel ist **nur** `v<version>` (die Release-Liste zeigt ausschließlich Versionsnummern).
Der Body ist die Produktbeschreibung aus `RELEASE_NOTES.md`: **Englisch als Hauptsprache**, danach
`# Deutsch` und `# Русский` als gleichwertige Abschnitte. Änderungen am Funktionsumfang werden dort
mitgepflegt; bestehende Releases werden mit `gh release edit v<version> --notes-file
RELEASE_NOTES.md` nachgezogen. Dabei gilt: Ein bestehendes Release erhält nur Angaben, die auch für
seine veröffentlichte EXE zutreffen; Funktionen aus späteren, nicht veröffentlichten Ständen
gehören nicht in ältere Release-Bodies, sondern nur in `RELEASE_NOTES.md` für das nächste Release.
Stand 2026-12-27: letztes Release `v3.89` (2026-12-27, veröffentlicht); lokaler Stand `v3.90`
(TS-Unterstützung, noch nicht veröffentlicht).
Die EXE liegt nur lokal in `dist/` (per `.gitignore` ausgeschlossen) und wird ausschließlich am
Release gehandelt.

## Release-Ablage

Jede neue Version wird zusätzlich nach `1Ausgabe/` kopiert (macht `build.ps1` automatisch).
Dort liegt immer die aktuelle Release-EXE; der Ordner ist nicht versioniert.

## Logo

Das gelieferte Logo liegt in `1Bilder\MKV zu MP4 Konverter-Icon.png`. Daraus entstehen zwei
Artefakte, die zusammenpassen müssen:

- `src\logo.png` (256 px) — wird als Ressource eingebettet und oben rechts im Fenster angezeigt.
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

Das Verzeichnis der **gestarteten EXE** ist der einzige Speicherort für programmeigene Dateien.

- Erlaubt sind direkt dort: `lastdir.txt`. Protokolle `mkv2mp4_<Datum>_<Zeit>.log` liegen im
  Unterordner `log\` (höchstens 20, je 5 MB mit Fortsetzungsdatei; entstehen nach Abschluss eines
  Laufs; wird bei Bedarf angelegt). Vorgabe des Nutzers vom 2026-11-29.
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
- **Vorhandene MP4 nicht überschreiben** — als „Vorhanden" anzeigen und überspringen.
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
  an und beenden gestartete EXEs selbst. Stand v3.90: 30/30 bzw. 9/9 bestanden.

## Umgebung

- Windows 10/11 (.NET Framework 4.8 ist vorhanden).
- `ffmpeg` und `ffprobe` im PATH oder neben der EXE.
- `mp4fpsmod.exe` (v0.29 x64, 64-Bit-Windows) in `tools\` bzw. neben der EXE (Zeitstempel-Korrektur).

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
