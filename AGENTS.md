# mkv2mp4 — Projektregeln

**Sprache:** Deutsch (Code, Pfade, Kommandos bleiben im Original).

## Was das Programm tut

MKV-Dateien verlustfrei in MP4 umpacken (Remux, `-c copy`). **Kein Neukodieren** — Bitrate,
Auflösung und Bildrate müssen unverändert bleiben. Grund: Ruckler beim Spulen in Kodi.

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
RELEASE_NOTES.md` nachgezogen. Die EXE liegt nur lokal in `dist/` (per `.gitignore` ausgeschlossen)
und wird ausschließlich am Release gehandelt.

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

## Umgebung

- Windows 10/11 (.NET Framework 4.8 ist vorhanden).
- `ffmpeg` und `ffprobe` im PATH oder neben der EXE.

## Dokumentation

- `README.md` — Benutzung und Build.
- `AGENT_STATUS.md` — laufender Stand, Belege, offene Punkte.
- `HANDOVER.md` — Übergabe für ein neues Chat-Fenster.
