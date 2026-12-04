# mkv2mp4 — Übergabe / Handover (v3.50 / FIX-036, 2026-12-04)

## Deutsch

### Ziel

MKV-Dateien verlustfrei in MP4 umpacken, damit Kodi beim Spulen nicht ruckelt.
Remux mit `-c copy`: Bitrate, Auflösung, Bildrate bleiben unverändert.

### Stand

- **v3.43 veröffentlicht** (v3.44–v3.50 vorbereitet, nicht veröffentlicht):
  <https://github.com/immerzu/mkv2mp4/releases/tag/v3.43>
- Ablage: MP4 neben der MKV; der Zielordner ist fest (kein separater Zielordner).
- Drag und Drop: Ordner/Datei irgendwo ins Fenster ziehen setzt die Quelle und liest ein.
- Zähler in Titel und Kopfzeile: „x MKV-Dateien eingelesen - y MP4-Dateien umgewandelt".
- Repo: <https://github.com/immerzu/mkv2mp4>, Branch `main`.
- EXE: `dist\mkv2mp4_v3.50.exe` und `1Ausgabe\mkv2mp4_v3.50.exe` (Release-Ablage); im Repo nicht.
- Logo: oben rechts im Fenster (Vektor), dasselbe Symbol als EXE-Icon (`src\app.ico`,
  Titelleiste/Taskleiste/Explorer).
- Oberfläche zweisprachig: Deutsch bei deutscher Windows-Sprache, sonst Englisch; Vorgabe per
  `-sprache de|en`.
- Oberfläche: WPF, DPI-unabhängig (bei 175 % getestet, 1435×728 physisch, scharf).
- Konvertierung: 1–3 parallel, Fortschritt je Datei aus `ffmpeg -progress`, Gesamtbalken und
  Zähler laufen mit, Pause (stoppt Nachschub), Abbruch (beendet Prozesse, entfernt die eigene
  temporäre Ausgabe; eine vorhandene MP4 bleibt erhalten), Start setzt danach ohne Neu-Einlesen fort.
- Prüfung je Datei blockiert nicht: Paket-/Dauerabweichungen werden als Warnung protokolliert und
  am Job sowie in der Abschlussmeldung angezeigt; der Remux entscheidet.
- Untertitel: Text-Forced wird nach mov_text konvertiert und mit `forced`-Flag übernommen; andere
  nicht MP4-fähige Spuren bleiben Hinweis („Fertig (ohne UT)", Anzahl in der Statuszeile).
- Fehler: Grund sofort in der Statuszeile, dauerhaft als Tooltip an der Statuszelle; die angefangene
  temporäre Ausgabe wird entfernt, eine vorhandene MP4 bleibt unverändert.
- Videospuren: alle kompatiblen ausgewählten Spuren werden übernommen; nicht ausgewählte als
  „Fertig (1. Video)" gemeldet.

### Architektur

Alles in `src/WpfMain.cs`:

- `Texte` — alle sichtbaren Texte als DE/EN-Paare; Sprache aus `CurrentUICulture`, übersteuerbar.
- `Job` — eine Datei (Quelle, Ziel, Größe, Dauer, Prozent, Status, Untertitelzahl) mit
  `INotifyPropertyChanged`; `StatusAuffrischen()` meldet StatusText/StatusBrush neu.
- `MainWindow` — XAML als Zeichenkette mit `$PLATZHALTER$`, die `XamlBauen()` ersetzt, dann
  `XamlReader.Parse`; Steuerung per Name.
- Scheduler: `_warteschlange`, `_slots[3]`, `StarteNaechsten()`; jeder Job läuft in `Task.Run`.
- `StarteFfmpeg` liest `-progress pipe:1` (`out_time_us=…`) und meldet Prozent über den Dispatcher,
  inklusive `StatistikAktualisieren()`.
- Kopfzeile: Titel links, `Image` rechts mit eingebettetem PNG (`src/logo.png`, Ressource).
- `src/app.ico` (16–256 px) wird per `/win32icon` eingebettet; `tools/make-icon.ps1` skaliert die
  Vorlage aus `1Bilder/`.

### Entscheidungen (und warum)

1. **WPF statt WinForms.** WinForms ließ sich unter 175 % nicht zuverlässig skalieren.
2. **Remux statt Neukodierung.** Zweck des Programms; Kodierung kostet Qualität und Zeit.
3. **Vorhandene MP4 nicht überschreiben.** Status „Vorhanden", kein Dialog, kein Datenverlust.
4. **Pause = Nachschub stoppen.** Laufende Dateien laufen zu Ende.
5. **Prüfung nach jeder Datei.** Schutz davor, eine kaputte Ausgabe als Erfolg zu melden.
6. **Untertitel = Hinweis, kein Fehler.** PGS/SRT passen nicht in MP4; DTS & Co. bleiben Fehler.
7. **dist/ nicht versioniert.** EXE je Release per `gh release upload` anhängen.
8. **Sprache aus dem System, nicht per Umschalter.** Kein zusätzliches Bedienelement; `-sprache`
   nur als Übersteuerung für Tests und Support.
9. **Logo aus einer Vorlage.** PNG-Ressource für das Fenster, ICO in der EXE; beide stammen aus
   `1Bilder/`. Ablage jeder Version zusätzlich in `1Ausgabe/`.
10. **Wiederholte Logik in kleine Helfer gezogen (v3.07).** `Helfer.Werte` (ffprobe-Ausgabe),
    `Probe` (ein ffprobe-Aufruf), `SetzeStatus` (Statuszeile), `Knoepfe` (Knopfzustand),
    `MaxSlots`, `Zaehlen` (Statuszählung), `Helfer.Klemme/Prozent`. Kein Verhalten geändert,
    Produktivcode wieder klonfrei (jscpd 0).
11. **Alle Spuren übernehmen, Verlust nur mit Zustimmung (v3.12).** Dynamisches Mapping je
    ausgewählter Spur (`-map 0:v:N` usw.), Dispositionen und Metadaten werden übertragen. Der
    Dialog zeigt Details und Gründe; Audio/Untertitel gelten für die ganze Datei, nicht für ein
    einzelnes Video. MKV-Untertitel (subrip/ass/pgs) sind für MP4 nicht streambar.

### Fallstricke (teuer gelernt)

- `ffprobe -of csv=p=0` liefert **Codec zuerst, Typ danach** (`h264,video`).
- Fortschritt nur über `-progress pipe:1`; `-stats` schreibt auf stderr.
- Screenshots/`GetWindowRect` brauchen eine **DPI-fähige** Shell (`SetProcessDPIAware()`); bei
  verdeckten Fenstern `PrintWindow` mit Flag 2 nutzen.
- `ProcessStartInfo.ArgumentList` gibt es im .NET Framework nicht; Argumente als String quoten.
- `UIAutomationClient` scheitert in **PowerShell 7**; mit `powershell.exe` (5.1) funktioniert es.
- ffmpeg bei Abbruch killen und die angefangene Zieldatei löschen.
- Testdateien nie in Nutzer-Videoordnern anlegen; `%TEMP%` verwenden.
- ICO für `System.Drawing.Icon`/csc **klassisch als DIB** schreiben (32 bpp, bottom-up, AND-Maske);
  PNG-Einträge lehnt die Icon-Klasse ab. byte[] aus einer PowerShell-Funktion mit `,$arr`
  zurückgeben, sonst zerlegt PowerShell das Array in Einzelbytes.
- `ItemContainerStyle` mit `BasedOn='{StaticResource {x:Type ListViewItem}}'` lässt sich über
  `XamlReader.Parse` **nicht** auflösen („Ressource kann nicht gefunden werden") — Tooltip direkt
  an den Zell-`TextBlock` binden.

### Offene Punkte

- Erster Lauf über die echten Serienordner (viele Dateien, Netzwerkpfad) und Spultest in Kodi.
- Pause-Semantik ist dokumentiert, aber noch nicht mit sehr langen Dateien praktisch geprüft.

### Nächster Schritt

1. Testlauf mit einem echten Serienordner (kleine Auswahl, `Unterordner` aus).
2. Ergebnis in Kodi spulen; erst danach den ganzen Bestand umwandeln.
3. Bei Änderungen: Version in `version.txt` anheben, bauen, committen, Release + `gh release upload`.

---

## English

### Goal

Remux MKV files into MP4 losslessly so Kodi can seek without stutter.
Remux with `-c copy`: bitrate, resolution and frame rate stay unchanged.

### State

- **v3.07 released** (v3.08/v3.09 prepared, not released):
  <https://github.com/immerzu/mkv2mp4/releases/tag/v3.07>
- Output: MP4 next to its MKV; target folder optional (then flat); no `MP4` subfolder.
- Drag and drop: dropping a folder/file anywhere on the window sets the source and scans it.
- Counter in title bar and header: "x MKV files loaded - y MP4 files converted".
- Repo: <https://github.com/immerzu/mkv2mp4>, branch `main`.
- EXE: `dist\mkv2mp4_v3.07.exe` and `1Ausgabe\mkv2mp4_v3.07.exe` (release drop folder); not in the
  repo.
- Logo: top right in the window (vector), same symbol as the EXE icon (`src\app.ico`,
  title bar/task bar/Explorer).
- UI in German and English: German for a German Windows display language, otherwise English;
  override with `-sprache de|en`.
- UI: WPF, DPI-independent (tested at 175 %, 1435×728 physical pixels, sharp).
- Conversion: 1–3 in parallel, per-file progress from `ffmpeg -progress`, overall bar and counters
  update live, pause (stops feeding), cancel (kills processes, deletes partial outputs), start
  resumes afterwards without a rescan.
- Verification per file: identical video packet count, duration within ±0.5 s; otherwise error.
- Subtitles: not copied, but reported ("Done (no subs)", count in the status bar).
- Errors: reason immediately in the status bar, permanently as a tooltip on the status cell; the
  target file is deleted.
- Extra video tracks: only the first one is kept, the rest is reported as "Done (1st video)".

### Architecture

All in `src/WpfMain.cs`:

- `Texte` — every visible string as a DE/EN pair; language from `CurrentUICulture`, overridable.
- `Job` — one file (source, target, size, duration, percent, status, subtitle count) with
  `INotifyPropertyChanged`; `StatusAuffrischen()` re-raises StatusText/StatusBrush.
- `MainWindow` — XAML as a string with `$PLACEHOLDERS$` replaced by `XamlBauen()`, then
  `XamlReader.Parse`; controls accessed by name.
- Scheduler: `_warteschlange`, `_slots[3]`, `StarteNaechsten()`; each job runs in `Task.Run`.
- `StarteFfmpeg` reads `-progress pipe:1` (`out_time_us=…`) and reports percent through the
  dispatcher, including `StatistikAktualisieren()`.
- Header row: title on the left, `Image` on the right with the embedded PNG (`src/logo.png`, resource).
- `src/app.ico` (16–256 px) is embedded via `/win32icon`; `tools/make-icon.ps1` scales the template in `1Bilder/`.

### Decisions (and why)

1. **WPF instead of WinForms.** WinForms did not scale reliably at 175 %.
2. **Remux instead of re-encoding.** That is the purpose; encoding costs quality and time.
3. **Never overwrite existing MP4 files.** Status "Present", no dialog, no data loss.
4. **Pause = stop feeding.** Running files finish first.
5. **Verify after every file.** Protects against reporting a broken output as success.
6. **Subtitles = hint, not an error.** PGS/SRT do not fit MP4; DTS etc. remain errors.
7. **dist/ is not versioned.** Attach the EXE per release with `gh release upload`.
8. **Language from the system, not a switch.** No extra control; `-sprache` is a test/support
   override only.
9. **Logo from one template.** PNG resource for the window, ICO inside the EXE; both come from
   `1Bilder/`. Every version is also copied to `1Ausgabe/`.
10. **Repeated logic moved into small helpers (v3.07).** `Helfer.Werte` (ffprobe output), `Probe`
    (single ffprobe call), `SetzeStatus` (status bar), `Knoepfe` (button state), `MaxSlots`,
    `Zaehlen` (status counting), `Helfer.Klemme/Prozent`. No behaviour changed.
11. **Keep all tracks, lose only with consent (v3.12).** Dynamic mapping per selected track
    (`-map 0:v:N` etc.), dispositions and metadata are carried over. The dialog shows details and
    reasons; audio/subtitles apply to the whole file, not to one video. MKV subtitles
    (subrip/ass/pgs) are not streamable into MP4.

### Pitfalls (learned the hard way)

- `ffprobe -of csv=p=0` returns **codec first, type second** (`h264,video`).
- Progress only via `-progress pipe:1`; `-stats` writes to stderr.
- Screenshots/`GetWindowRect` need a **DPI-aware** shell (`SetProcessDPIAware()`); for covered
  windows use `PrintWindow` with flag 2.
- `ProcessStartInfo.ArgumentList` does not exist in the .NET Framework; quote a single string.
- `UIAutomationClient` fails in **PowerShell 7**; use `powershell.exe` (5.1).
- Kill ffmpeg on cancel and delete the partial target file.
- Never create test files in user video folders; use `%TEMP%`.
- ICO for `System.Drawing.Icon`/csc must be DIB (32 bpp, bottom-up, AND mask); the icon class
  rejects PNG entries. Return byte[] from a PowerShell function with `,$arr`.
- `ItemContainerStyle` with `BasedOn='{StaticResource {x:Type ListViewItem}}'` cannot be resolved
  through `XamlReader.Parse`; bind the tooltip to the cell TextBlock instead.

### Open points

- First run over the real show folders (many files, network path) and a seek test in Kodi.
- Pause semantics are documented but not yet exercised with very long files.

### Next step

1. Test run on a real show folder (small selection, `Subfolders` off).
2. Seek through the result in Kodi; only then convert the whole library.
3. On changes: bump `version.txt`, build, commit, create release + `gh release upload`.
