# mkv2mp4

[English](#english) · [Deutsch](#deutsch) · [Русский](#русский)

Lossless remux of MKV and affected MP4 files into MP4 (`-c copy`, **no** re-encoding) - built to avoid stutter
when seeking in Kodi. One MP4 next to every source, portable Windows EXE.

**Download:** https://github.com/immerzu/mkv2mp4/releases/latest

**Status:** Latest published release is **v3.89** (2026-12-27). Development continues with v3.90 (TS source support), not yet released.

---

## English


### Features

- Source folder including network and UNC paths; each MP4 is written next to its MKV.
- **23.9 Hz bug (timestamp grid defect):** files with a common frame rate (e.g. 23.976 fps) whose
  packet timestamps sit in a coarser grid (e.g. 30 fps) are detected on load. The status line names
  the affected files, the counter shows "· n with 23.9 Hz bug"; while remuxing their timestamps are
  corrected automatically to the exact rate with `mp4fpsmod` (stream copy, no re-encoding, video
  data bit-identical). Unaffected files stay unchanged.
- **TS (MPEG transport stream) as source:** `.ts` files are accepted on every import path (file
  selection, drag and drop, folder import, command line) and remuxed to `<Name>.mp4` next to the source
  - stream copy, no re-encoding; packets, frame rate, resolution and the audio/video offset stay
  unchanged. Data tracks such as `timed_id3` are not copied (notice only); incompatible codecs
  (e.g. MPEG-2 video) are reported with the reason; TS files without their own audio track are red
  "Fehlerhaft – ohne Tonspur". `.m2ts`/`.mts` are not supported.
- **MP4 as source:** `.mkv` and `.mp4` are loaded. Affected MP4 files are repaired as
  `<Name>_korrigiert.mp4` next to the source (source untouched); unaffected MP4 files are not remuxed.
- **Video files without an audio track** are marked as "Fehlerhaft – ohne Tonspur" (red error
  status) and never started; existing target files stay untouched.
- "Browse …" for the source opens the standard Windows file dialog (Explorer style) with a video
  filter (`.mkv`, `.mp4`) and multi-selection. Selected files are **added** to the list (no duplicates, existing
  entries are kept). The last used folder is stored and preselected next time, even after a restart.
- Every MP4 sits **next to its own MKV** (same name, .mp4 extension) — even when files from several
  folders are in the list together. The target field shows this fixed location.
- Drag one or more marked files or a folder anywhere onto the window — including the file list and
  the source field (local, mapped drive or UNC/NAS). Each valid file is added to the list as soon as
  its analysis finishes; rejected paths are reported with a reason in the status line and log. Each
  file keeps its own folder; folders are read including subfolders. Optional diagnostics: `-dndlog`.
- Counter in title bar and header: "x files loaded - y MP4 files converted", plus "· n with 23.9 Hz bug" when affected files are in the list. The Windows title bar starts with the app version from the assembly, e.g. `MKV → MP4 Converter – v3.89`.
- Automatic scan after choosing a folder, plus a manual "Rescan" button.
- Subfolders are **always scanned recursively** (no depth limit); every MP4 stays in its source
  folder. Links (junctions/symlinks) are not followed.
- 1 to 3 parallel conversions; further files start automatically and can be added **during a run**
  via "Browse" or drag and drop.
- Next to the overall progress: "Remaining: approx. mm:ss" and "Speed: xx MB/s" – measured from
  the bytes ffmpeg/ffprobe actually wrote and read, smoothed; "estimating …" until enough data,
  "paused" while paused.
- Right-click a row: "File information" (MKV or existing MP4) and "Show in Explorer" (file selected,
  also on network/UNC); double-click opens the information.
- Per-file progress (real values from ffmpeg) plus a live overall progress bar.
- Click the program icon in the top right corner to show the version for two seconds.
- "Log" opens a separate window with the running log (timestamp, green/orange/red); "Copy",
  "Save …", "Close". New entries appear live. The window keeps the whole run even after the log
  file has been written. When a run finishes, the log is written automatically
  as `mkv2mp4_<date>_<time>.log` in the `log\` subfolder **next to the EXE** (finish time); at most
  20 files, 5 MB each with a continuation file. If the folder is not writable, the log stays in the
  window and says so. When a conversion fails, ffmpeg's complete output is stored as
  `ffmpeg_<date>_<time>_<file>.txt` in the same folder.
  Data tracks (e.g. timed_id3) are reported as a note; only real track problems are warnings.
  No telemetry, no data outside the program folder.
- Per-file status: waiting, active, done, present, error.
- **Fast audio check:** after loading, every audio track of locally stored files is checked with
  three short decode samples (start, middle, end; 2 seconds each, 5-second limit per file). The
  check never blocks: findings are logged as a note and shown in the tooltip; conversion is always
  attempted. The remux itself is the standard — if it fails, the error is reported with its reason.
  The final integrity check no longer blocks either: differences are logged as warnings and the
  finished MP4 is kept. Network files (SMB/UNC, mapped drives) and links are skipped.
- The bottom status bar shows a live log ticker on the left: one line rolls in, stays readable for
  a moment, rolls out, then the next one; the run state on the right is unchanged. It uses the
  same log as the log window.
- A left click on the ticker opens the same log window as the "Log" button (pointer becomes a
  hand, tooltip "Open log"); a second click brings the already open window to the front instead of
  opening another one.
- Finished files disappear from the list; the counter in title bar and header keeps the totals.
  Skipped files (MP4 already present) also leave the list at the end of a run; the overall bar is
  reset to 0 % after the run.
- **Del** in the file list removes all selected rows (multi-select with Ctrl/Shift) immediately —
  no confirmation. Files that are converting or being verified are protected; waiting files can be
  removed even during a run. Only list entries are removed: MKV, MP4 and subtitle files on disk
  stay untouched and can be added again at any time.
- All compatible tracks are copied: all video tracks, all audio tracks, subtitles only as MP4-capable
  codecs (mov_text/tx3g). Language, title and default flags, chapters and metadata are kept.
  No re-encoding.
- Track selection: if tracks are incompatible, a dialog appears before conversion showing track,
  language, codec, details (resolution/FPS, channels) and the compatibility reason. Compatible
  tracks are preselected and can be deselected one by one; incompatible ones are red and cannot be
  selected. Before continuing, the dialog explicitly lists what will be lost. "Add/ select audio
  tracks" opens the same dialog even for fully compatible files.
- **Additional audio files:** "Add audio files …" in the track dialog opens the Windows file dialog
  (multi-select, any accessible folder). Container format and audio tracks are determined by
  ffprobe, not by the file extension; supported are MKV, MKA, MP4, M4A, MP3, AAC/ADTS, AC3/E-AC3,
  DTS, FLAC, OPUS, OGG and WAV, plus files that contain video and audio (only their audio tracks are
  offered). Each track can be enabled, disabled and removed individually and given a language,
  title, default flag and a time offset in milliseconds (positive or negative); the same track is
  never added twice. Incompatible codecs are red and cannot be selected; files without an audio
  track are rejected with a message. Added tracks show their file name as origin and are kept
  separate from the video file's own tracks. Everything is stream-copied; existing audio tracks can
  be kept or replaced by the added ones. "OK" only confirms the selection – conversion starts with
  "Start". "Cancel" discards all unconfirmed changes; each file keeps its own selection.
- **Source protection:** a job's target file must never be one of its own or another job's source
  files. The check uses the Windows file identity (volume + file index), so hard links, symlinks,
  case differences and other path spellings are detected. Affected jobs are not started and state
  the reason; an overwrite approval never bypasses this protection. Files selected in the track
  dialog are reserved from the moment of selection; if such a file is the target of a running job,
  it is rejected. Source registration and target delivery are serialised, so they cannot overtake
  each other.
- **Serialised track editing:** while the track dialog is open for a job, that job is removed from
  the run queue and cannot be started by a finishing parallel job. Files already being processed
  cannot be edited. "OK" does not start a conversion while the program is idle.
- Progress: 0-50 % remux (from ffmpeg time and bytes already written), 50-70 % source check,
  70-100 % target check; both checks report their real packet progress. A single file shows 100 %
  when it is done; the **overall bar** shows the run's progress and is reset to 0 % after the run
  (remaining time empty).
- Post-check per file: every selected video and audio track individually (codec, packet count,
  duration); differences are logged, the finished MP4 is kept (the remux is the standard).
- The post-check reads each file **once** (all tracks in one ffprobe pass) - important on network
  shares; the row shows "Verifying" while it runs.
- Audio: AAC, AC3, E-AC3, MP3, ALAC, Opus, FLAC and **DTS** are copied as-is. TrueHD is rejected
  (experimental in MP4). DTS inside MP4 is not playable everywhere.
- Added audio tracks are copied without `-shortest`; the result is as long as the longest selected
  stream. Deviating durations and the time offset are shown and taken into account by the
  post-check. MP4 stores track labels as `handler_name` (e.g. "KommentarDE"); some players show
  this field only in the track menu or not at all. A single audio track is always the default in
  MP4; with several audio tracks the default selection takes effect.
- Data streams such as `timed_id3` (TV metadata) do not block conversion; they are not copied and
  are reported in the status bar.
- Default flags from the source are carried over. If the source has no default flag, MP4 sets the
  first video/audio track as default (technical limitation).
- Files waiting for a track decision do not block compatible files.
- Existing MP4 files do not count as converted (0 %, status "Present"); on start you are asked
  whether to overwrite them (Yes/No/Cancel).
- Errors stay visible and state their reason.
- The error reason is visible: immediately in the status bar, permanently as a tooltip on the
  status cell. The log names the file, the affected track (when derivable from the messages), the
  exit code in decimal and hex with the AVERROR name, and ffmpeg's original messages (at most five
  lines). The reason is derived from those messages only, e.g. "Invalid AAC audio data – MP4
  creation failed.".
- Subtitle tracks that MP4 cannot hold (e.g. PGS) are not copied; the file is still remuxed and
  marked "Done (no subs)", with the count shown in the status bar. Text-based forced subtitles are
  converted to mov_text (see below). Extra video tracks (e.g. cover art)
  are dropped as well and reported as "Done (1st video)".
- **Forced subtitles** are detected (`disposition:forced`, independent of default) and shown as
  "Untertitel 1 (forced)" in the list. Text-based forced tracks (SRT/ASS) are converted to mov_text
  and stored with the `forced` flag in the MP4, so the player shows them automatically. Image-based
  forced subtitles (PGS/VobSub) cannot be stored in MP4: before the run the user decides whether to
  convert without them, skip the file, or cancel. Track titles containing "forced" only count as a
  suspicion (`(forced?)`); single forced events inside an image-based track cannot be verified
  without OCR and are marked as such in the track dialog. If the forced status of an image-based
  track cannot be verified (no track flag), the program also asks before the run. The decision
  applies to the whole run but is logged per file; deliberately deselected forced tracks are
  recorded as omitted.
- Pause stops feeding new files; running files finish first.
- Cancel terminates running processes and deletes partially written outputs. The run is then fully
  reset: all files are back in the list (status "Ready"/"Present"), every progress bar and counter is
  set to 0. "Start" begins a new run; existing MP4 files are asked about as usual.
- Overwrite and loss dialogs use the main window style (rounded buttons).

### Behavior

- Source files are **never** modified or deleted.
- The MP4 keeps the creation and modification date of its MKV.
- Existing MP4 files are **never overwritten silently**: they are shown as "Present"; on start you are asked whether to overwrite them, and "keep" leaves them untouched.
- Video/audio codecs that MP4 cannot hold (e.g. TrueHD) cause an error instead of re-encoding.
  DTS inside MP4 is copied as-is.

### Portable

- All program files live next to the started EXE: logs in the `log\` subfolder
  (`mkv2mp4_<date>_<time>.log`, at most 20 files, 5 MB each with a continuation file, folder is
  created when needed) and `lastdir.txt`.
- Nothing is written to `%APPDATA%`, `%LOCALAPPDATA%`, `%TEMP%` or the registry, and the working
  directory does not matter. Moving the folder is enough.
- Without write permission only the window log remains, with a notice; no fallback location.

### Language

The user interface is German and English. It follows the Windows display language automatically
(German → German, otherwise English). Override with `mkv2mp4.exe -sprache de` or `-sprache en`.

### User interface

WPF, DPI-independent (sharp at 100 %, 125 %, 150 %, 175 %), freely resizable window.
The program logo appears as the window and taskbar icon; the window content itself shows no logo.
The same symbol is embedded as the EXE icon (title bar, task bar, Explorer).

### Requirements

- Windows 10/11 (includes .NET Framework 4.8). No administrator rights, no installation and no
  Internet connection are required.
- **Portable ZIP (recommended):** unzip `mkv2mp4_v<version>_portable.zip` and start
  `mkv2mp4_v<version>.exe`. `ffmpeg.exe` (FFmpeg 9.1), `ffprobe.exe` and `mp4fpsmod.exe` (0.29) are
  included next to it, together with `LIESMICH.txt` and `LIZENZEN\` (licence texts and source-code notices).
- Otherwise: `ffmpeg` and `ffprobe` in PATH or next to the EXE, and `mp4fpsmod.exe` (v0.29 x64,
  in `tools\`; `build.ps1` copies it next to the EXE) for timestamp correction of the 23.9 Hz bug.
  Source/licence: `tools\mp4fpsmod_README.txt`, `tools\mp4fpsmod_COPYING.txt`.
- The EXE always uses the tools in its own folder first (`Helfer.FindTool`); PATH is only the fallback.

### Build

```powershell
pwsh -NoProfile -File .\build.ps1
```

Output: `dist\mkv2mp4_v<version>.exe` plus a copy in `1Ausgabe\` (release drop folder); a release
build additionally creates the complete portable package `1Ausgabe\mkv2mp4_v<version>_portable.zip`.
The version lives in `version.txt` (`x.xx`). `dist/` and `1Ausgabe/` are not versioned; the
portable ZIP is the release asset.

The ZIP contains the folder `mkv2mp4_v<version>\` with `mkv2mp4_v<version>.exe`, `ffmpeg.exe`,
`ffprobe.exe`, `mp4fpsmod.exe`, `LIESMICH.txt` and `LIZENZEN\` (GPL/LGPL texts, GPL source-code
notice, FFmpeg build configuration, mp4fpsmod licence). `build.ps1` pins the SHA-256 of all three
tools (`ffmpeg.exe`/`ffprobe.exe`: FFmpeg 9.1-full_build from gyan.dev; `mp4fpsmod.exe`: 0.29).
`mp4fpsmod.exe` comes from `tools\`; the large FFmpeg binaries are not versioned and belong in
`tools\bin\` (ignored by Git) or are passed via `-ToolsDir`; otherwise the build aborts before
compiling. The ZIP is assembled from a validated staging folder once every required file, hash,
version and licence is present; EXE, copy and ZIP are moved into place only after validation.

`build.ps1` aborts before writing anything if the versioned EXE or ZIP already exists in `dist` or
`1Ausgabe`; existing EXEs and ZIPs are never overwritten. `-Test` builds only to
`dist\test\mkv2mp4_v<version>_test.exe`, never into `1Ausgabe` and creates no ZIP. Compilation goes
to a temporary file and is moved into place only on success.

### Layout

| File | Purpose |
|---|---|
| `src/WpfMain.cs` | the program (WPF UI, job scheduler, ffmpeg calls, DE/EN texts) |
| `src/app.ico` | Programmlogo als Windows-Icon (16–256 px) |
| `src/logo.png` | Logo als Bildressource für Fenster-/Taskleisten-Icon (nicht im Fensterinhalt) |
| `1Bilder/` | gelieferte Logo-Vorlage |
| `tools/make-icon.ps1` | skaliert das Logo, schreibt `src/app.ico` |
| `src/app.manifest` | DPI awareness (PerMonitorV2) |
| `src/VersionInfo.cs` | generated on every build |
| `build.ps1` | compiles with the .NET Framework csc, embeds the icon |
| `tests/` | regression tests: `ImportRegression.ps1` (30 cases), `SameInstanceRegression.ps1` + `SameInstanceHarness.cs` (9 cases in the same instance), `PortableRegression.ps1` (portable ZIP: file list, offline MKV/TS, 23.9 Hz correction, moving the folder), `HardeningRegression.ps1` + `HardeningHarness.cs` (hardening: quoting, PATH, `lastdir.txt`, log buffer limits with truncation notice, `-dateien` with semicolon; 12 scenarios + 3 end-to-end) |
| `Lizenzen/` | licence texts and source-code notices of FFmpeg 9.1 and mp4fpsmod, bundled as `LIZENZEN\` |
| `portable/LIESMICH.txt` | read-me inside the portable ZIP |
| `tools/bin/` | build input only: `ffmpeg.exe`, `ffprobe.exe` (FFmpeg 9.1, hashes pinned in `build.ps1`); not versioned |
| `RELEASE_NOTES.md` | product description (EN/DE/RU) for GitHub releases |
| `legacy/` | earlier PowerShell and WinForms versions (unused) |

---

## Deutsch


### Funktionen

- Quellordner inklusive Netzwerk- und UNC-Pfaden; jede MP4 entsteht neben ihrer MKV.
- **23,9-Hz-Bug (Zeitstempel-Rasterfehler):** Dateien mit üblicher Bildrate (z. B. 23,976 fps),
  deren Zeitstempel in einem gröberen Raster liegen (z. B. 30 fps), werden beim Einlesen erkannt.
  Die Statuszeile nennt die betroffenen Dateien, der Zähler zeigt „· n mit 23,9-Hz-Bug“; beim
  Umpacken werden ihre Zeitstempel automatisch mit `mp4fpsmod` auf die exakte Rate korrigiert
  (Stream Copy, kein Neukodieren, Videodaten unverändert). Nicht betroffene Dateien bleiben unverändert.
- **TS (MPEG-Transportstrom) als Quelle:** `.ts`-Dateien werden auf allen Einlesewegen akzeptiert
  (Dateiauswahl, Drag & Drop, Ordnerimport, Kommandozeile) und als `<Name>.mp4` neben der Quelle
  umgepackt - Stream Copy, kein Neukodieren; Pakete, Bildrate, Auflösung und der Audio-/Video-Versatz
  bleiben unverändert. Datenspuren wie `timed_id3` werden nicht übernommen (nur Hinweis); inkompatible
  Codecs (z. B. MPEG-2-Video) werden mit Grund gemeldet; TS-Dateien ohne eigene Tonspur erscheinen rot
  als „Fehlerhaft – ohne Tonspur“. `.m2ts`/`.mts` werden nicht unterstützt.
- **MP4 als Quelle:** `.mkv` und `.mp4` werden eingelesen. Betroffene MP4-Dateien werden als
  `<Name>_korrigiert.mp4` neben der Quelle repariert (Quelle bleibt unangetastet); unauffällige
  MP4-Dateien werden nicht umgepackt.
- **Videodateien ohne eigene Tonspur** werden als „Fehlerhaft – ohne Tonspur“ (roter Fehlerstatus)
  gekennzeichnet und nie gestartet; vorhandene Zieldateien bleiben unangetastet.
- „Durchsuchen …" bei der Quelle öffnet den Windows-Dateiauswahldialog (Explorer-Stil) mit
  Videodateien-Filter (`.mkv`, `.mp4`) und Mehrfachauswahl. Ausgewählte Dateien werden zur Liste **hinzugefügt** (keine
  Duplikate, bestehende Einträge bleiben). Der zuletzt verwendete Ordner wird gespeichert und
  beim nächsten Öffnen vorausgewählt, auch nach einem Neustart.
- Jede MP4 liegt **neben ihrer eigenen MKV** (gleicher Name, Endung .mp4) — auch wenn Dateien aus
  mehreren Ordnern gemeinsam in der Liste stehen. Das Ziel-Feld zeigt diesen festen Speicherort an.
- Eine oder mehrere markierte Dateien oder einen Ordner per Drag und Drop irgendwo ins Fenster
  ziehen — auch in die Dateiliste und auf die Quellzeile (lokal, Netzlaufwerk oder UNC/NAS). Jede
  gültige Datei erscheint sofort nach ihrer Analyse in der Liste; abgewiesene Pfade werden mit Grund
  in Statuszeile und Protokoll gemeldet. Jede Datei behält ihren eigenen Ordner; Ordner werden
  einschließlich Unterordnern gelesen. Optionales Diagnoseprotokoll: `-dndlog` (`log\dnd_diagnose.log`).
- Zähler in Titelleiste und Kopfzeile: „x Dateien eingelesen - y MP4-Dateien umgewandelt", bei betroffenen Dateien ergänzt um „· n mit 23,9-Hz-Bug". Die Windows-Titelzeile beginnt mit der App-Version aus der Assembly, z. B. `MKV → MP4 Converter – v3.89`. Analysefehler (Zeitüberschreitung, nicht erreichbar, beschädigt, technischer Fehler) werden mit Dateiname und Grund in Status/Protokoll gemeldet; beschädigte Dateien erscheinen als Fehler-Job und werden nie konvertiert. Die 23,9-Hz-Prüfung zeigt je Datei `23,9-Hz-Bug`, `OK` oder `23,9-Hz ungeprüft`; ungeprüfte Dateien gelten nicht als „in Ordnung". Lesbare Dateien mit inkompatiblem Codec bleiben als `Auswahl` gesperrt in der Liste. Ungeprüfte MP4-Dateien werden sichtbar als `Auswahl · 23,9-Hz ungeprüft` aufgenommen und nie ohne bestätigten Rasterfehler konvertiert; nur nachweislich unauffällige MP4-Dateien werden ohne Job übersprungen (ein veralteter ungeprüfter Listeneintrag derselben Datei wird nur nach positivem, abgeschlossenem Unauffällig-Nachweis entfernt). `-autostart` startet ausschließlich die zum Startimport gehörenden Dateien; manuelle Zugaben werden nur ergänzt, wenn sie bewusst während genau des laufenden Auftrags ausgelöst wurden. Vor der Verarbeitung wird die Hauptquelle gegen den Zustand der Analyse geprüft (Größe/Änderungszeit); geänderte oder nicht erreichbare Quellen werden mit Fehlermeldung abgelehnt und müssen erneut eingelesen werden. Videodateien ohne eigene Audiospur erscheinen rot als **„Fehlerhaft – ohne Tonspur“** und werden nie konvertiert.
- Automatisches Einlesen nach der Ordnerauswahl, „Neu einlesen" auf Knopfdruck.
- Unterordner werden **immer vollständig rekursiv** durchsucht (keine Tiefenbegrenzung); jede MP4
  bleibt in ihrem Quellordner. Verknüpfungen (Junction/Symlink) werden nicht verfolgt.
- 1 bis 3 parallele Konvertierungen; weitere Dateien rücken automatisch nach und können auch
  **während eines Laufs** über „Durchsuchen" oder Drag & Drop ergänzt werden.
- Neben dem Gesamtfortschritt stehen „Restzeit: ca. mm:ss" und „Geschwindigkeit: xx MB/s" – die
  Rate wird aus den von ffmpeg/ffprobe tatsächlich geschriebenen und gelesenen Bytes gemessen und
  geglättet; bei zu wenig Messdaten „wird ermittelt …", bei Pause „pausiert".
- Rechtsklick auf eine Zeile: „Dateiinformationen" (MKV oder vorhandene MP4) und „Im Explorer
  anzeigen" (Datei markiert, auch auf Netzlaufwerken/UNC); Doppelklick öffnet die Informationen.
- Fortschritt je Datei (echter Stand aus ffmpeg) und als Gesamtbalken, der live mitläuft.
- Klick auf das Programmsymbol oben rechts zeigt für zwei Sekunden die Version an.
- „Protokoll" öffnet ein eigenes Fenster mit dem laufenden Protokoll (Zeitstempel,
  grün/orange/rot); „Kopieren", „Speichern …", „Schließen". Neue Einträge erscheinen live.
  Das Fenster behält den gesamten Lauf auch nach dem Speichern der Logdatei.
  Nach Abschluss eines Laufs wird das Protokoll automatisch als `mkv2mp4_<Datum>_<Zeit>.log`
  in den Unterordner `log\` **neben der EXE** geschrieben (Abschlusszeit); höchstens 20 Dateien,
  je 5 MB mit Fortsetzungsdatei. Ist der Ordner nicht beschreibbar, bleibt das Protokoll im
  Fenster und weist darauf hin. Bei einer fehlgeschlagenen Umwandlung liegt die vollständige
  ffmpeg-Ausgabe zusätzlich als `ffmpeg_<Datum>_<Zeit>_<Datei>.txt` im selben Ordner.
  Datenspuren (z. B. timed_id3) erscheinen als Hinweis, nur echte Spurprobleme als
  Warnung. Keine Telemetrie, keine Daten außerhalb des Programmordners.
- Status je Datei: wartet, aktiv, fertig, vorhanden, Fehler.
- **Audio-Schnellprüfung:** Nach dem Einlesen prüft das Programm alle Tonspuren lokal gespeicherter
  Dateien mit drei kurzen Dekodier-Stichproben (Anfang, Mitte, Ende; je 2 Sekunden, technisches
  Limit 5 Sekunden je Datei). Die Prüfung blockiert **nicht**: Befunde werden als Hinweis
  protokolliert und am Tooltip geführt; die Umwandlung wird immer versucht. Maßstab ist der Remux
  selbst — bricht er ab, erscheint der Fehler mit Grund. Ebenso blockiert die abschließende
  Integritätsprüfung nicht mehr: Abweichungen werden als Warnung protokolliert, die fertige MP4
  bleibt erhalten. Netzwerkdateien (SMB/UNC, Netzlaufwerke) und Verknüpfungen werden übersprungen.
- Die untere Statusleiste zeigt links ein Live-Protokoll als vertikale Laufschrift: eine Zeile
  erscheint, bleibt kurz lesbar stehen und rollt dann hinaus, danach die nächste; rechts steht
  unverändert der Laufzustand. Quelle ist dasselbe Protokoll wie im Protokollfenster.
- Ein Linksklick auf die Laufschrift öffnet dasselbe Protokollfenster wie der Knopf „Protokoll"
  (Mauszeiger wird zur Hand, Tooltip „Protokoll öffnen"); ein zweiter Klick holt das bereits
  offene Fenster nach vorn, statt ein weiteres zu öffnen.
- Fertige Dateien verschwinden aus der Liste; der Zähler in Titel und Kopfzeile bleibt erhalten.
  Ebenso verlassen übersprungene Dateien (MP4 war bereits vorhanden) am Ende den Listenplatz;
  der Gesamtbalken wird nach dem Lauf auf 0 % zurückgesetzt.
- **Entf** in der Dateiliste entfernt alle markierten Zeilen (Mehrfachauswahl mit Strg/Umschalt)
  sofort aus der Liste — ohne Rückfrage. Laufende und in Prüfung befindliche Dateien sind
  geschützt; wartende Dateien lassen sich auch während eines Laufs entfernen. Entfernt werden nur
  Listeneinträge: MKV, MP4 und Untertitel auf der Platte bleiben unangetastet, und die Dateien
  können jederzeit erneut hinzugefügt werden.
- Alle kompatiblen Spuren werden übernommen: alle Videospuren, alle Tonspuren, Untertitel nur als
  MP4-fähige Codecs (mov_text/tx3g). Sprach-, Titel- und Standardkennzeichnungen, Kapitel und
  Metadaten bleiben erhalten. Keine Neukodierung.
- Spurauswahl: Sind Spuren inkompatibel, erscheint vor der Konvertierung ein Dialog mit Spur,
  Sprache, Codec, Details (Auflösung/FPS, Kanäle) und Kompatibilitätsgrund. Kompatible Spuren sind
  vorausgewählt und einzeln abwählbar; inkompatible sind rot und nicht wählbar. Vor dem Fortfahren
  wird ausdrücklich auf entfallende Inhalte hingewiesen. „Tonspuren hinzufügen/ auswählen" öffnet
  denselben Dialog auch bei vollständig kompatiblen Dateien.
- **Zusätzliche Audiodateien:** „Audiodateien hinzufügen …" im Spurdialog öffnet den
  Windows-Dateidialog (Mehrfachauswahl, beliebige zugängliche Ordner). Containerformat und
  Audiospuren werden per ffprobe bestimmt, nicht anhand der Dateiendung; unterstützt werden u. a.
  MKV, MKA, MP4, M4A, MP3, AAC/ADTS, AC3/E-AC3, DTS, FLAC, OPUS, OGG und WAV sowie Dateien mit
  Video und Audio (nur die Tonspuren werden angeboten). Jede Spur lässt sich einzeln aktivieren,
  deaktivieren und wieder entfernen sowie mit Sprache, Titel, Standardkennzeichnung und einem
  Zeitversatz in Millisekunden (positiv oder negativ) versehen; dieselbe Spur wird nicht doppelt
  aufgenommen. Inkompatible Codecs sind rot und nicht wählbar, Dateien ohne Tonspur werden mit
  Meldung abgewiesen. Fremde Spuren erscheinen mit Dateiname als Herkunft getrennt von den Spuren
  der Videodatei. Übernommen wird ausschließlich per Stream Copy; vorhandene Tonspuren können
  behalten oder durch die fremden ersetzt werden. „OK" bestätigt nur die Auswahl – die
  Konvertierung startet erst mit „Start". „Abbrechen" verwirft alle noch nicht bestätigten
  Änderungen; jede Datei behält ihre eigene Auswahl.
- **Quellenschutz:** Die Zieldatei eines Jobs darf keine Quelle desselben oder eines anderen Jobs
  sein. Die Prüfung nutzt die Windows-Dateiidentität (Datenträger + Dateiindex); damit werden auch
  Hardlinks, Symlinks, Groß-/Kleinschreibung und andere Pfadschreibweisen erkannt. Betroffene Jobs
  werden mit Grund nicht gestartet; eine Überschreibfreigabe hebt den Schutz nie auf. Im Spurdialog
  ausgewählte Dateien sind ab der Auswahl reserviert; ist eine solche Datei Ziel eines laufenden
  Jobs, wird sie abgewiesen. Registrierung der Quelle und Bereitstellung des Ziels sind
  serialisiert und können sich nicht überholen.
- **Spurbearbeitung seriell:** Während der Spurdialog für einen Job offen ist, ist dieser Job aus
  der Warteschlange genommen und kann nicht durch einen gerade fertig werdenden parallelen Job
  gestartet werden. Bereits laufende Dateien sind nicht bearbeitbar. „OK" startet bei inaktivem
  Programm keine Konvertierung.
- Fortschritt: 0-50 % Remux (aus ffmpeg-Zeit und bereits geschriebener Datenmenge), 50-70 %
  Quellprüfung, 70-100 % Zielprüfung; beide Prüfungen melden ihren echten Paketfortschritt.
  Eine Datei steht bei 100 %, sobald sie fertig ist. Der **Gesamtbalken** zeigt den Fortschritt
  des Laufs und wird nach dem Lauf wieder auf 0 % zurückgesetzt (Restzeit leer).
- Nachprüfung je Datei: jede ausgewählte Video- und Tonspur einzeln (Codec, Paketanzahl, Dauer);
  Abweichungen werden protokolliert, die fertige MP4 bleibt erhalten (der Remux ist maßgeblich).
- Die Nachprüfung liest jede Datei **einmal** (alle Spuren in einem ffprobe-Durchlauf), wichtig auf
  Netzlaufwerken; während der Prüfung steht die Zeile auf „Prüfung".
- Tonspuren: AAC, AC3, E-AC3, MP3, ALAC, Opus, FLAC und **DTS** werden per Stream Copy übernommen.
  TrueHD wird abgelehnt (MP4 nur experimentell). DTS im MP4 spielt nicht jeder Player.
- Zusätzliche Tonspuren werden ohne `-shortest` übernommen; das Ergebnis ist so lang wie der
  längste ausgewählte Strom. Abweichende Laufzeiten und der Zeitversatz werden angezeigt und in der
  Nachprüfung berücksichtigt. MP4 speichert Spurbezeichnungen als `handler_name` (z. B.
  „KommentarDE"); manche Wiedergabeprogramme zeigen dieses Feld nur im Spurenmenü oder gar nicht.
  Eine einzelne Tonspur ist in MP4 technisch immer Default; bei mehreren Tonspuren wirkt die
  Standard-Auswahl.
- Datenströme wie `timed_id3` (TV-Zusatzdaten) blockieren nicht; sie werden nicht übernommen und in
  der Statuszeile genannt.
- Standardspur: Default-Kennzeichnungen der Quelle werden übertragen. Hat die Quelle keine
  Default-Markierung, setzt MP4 technisch bedingt die erste Video-/Tonspur als Default.
- Dateien mit offener Spurauswahl warten, während kompatible Dateien weiterlaufen.
- Vorhandene MP4 zählen nicht als „umgewandelt" (0 %, Status „Vorhanden"); beim Start wird
  gefragt, ob sie überschrieben werden sollen (Ja/Nein/Abbrechen).
- Fehler bleiben sichtbar und nennen den Grund.
- Fehlergrund ist sichtbar: sofort in der Statuszeile, dauerhaft als Tooltip an der Statuszelle.
  Das Protokoll nennt Datei, betroffene Spur (falls aus den Meldungen ableitbar), den Exitcode
  dezimal und hexadezimal mit AVERROR-Namen und die Originalmeldungen von ffmpeg (höchstens fünf
  Zeilen). Der Grund wird aus den tatsächlichen Meldungen abgeleitet, z. B. „Ungültige
  AAC-Audiodaten – MP4-Erstellung fehlgeschlagen.".
- Normale Untertitelspuren werden nur übernommen, wenn MP4 sie direkt aufnehmen kann (mov_text).
  Andere Untertitel (z. B. SRT/ASS/PGS) bleiben außen vor (Ausnahme: Forced-Text, siehe unten); die
  Datei wird trotzdem umgepackt und als "Fertig (ohne UT)" gekennzeichnet. Im Spurdialog lassen
  sich solche Untertitel **einzeln** als eigene Datei neben der MKV speichern (SRT/ASS/SUP,
  verlustfrei, ohne OCR).
- **Erzwungene Untertitel (Forced)** werden erkannt (`disposition:forced`, unabhängig von
  Default) und in der Liste als „Untertitel 1 (forced)" gekennzeichnet. Textbasierte Forced-Spuren
  (SRT/ASS) werden gezielt nach mov_text konvertiert und mit dem `forced`-Flag in der MP4
  gespeichert, sodass der Player sie automatisch einblendet. Bildbasierte Forced-Untertitel
  (PGS/VobSub) kann MP4 technisch nicht aufnehmen: Vor dem Lauf entscheidet der Benutzer, ob die
  Datei ohne diese Untertitel umgewandelt, übersprungen oder der Lauf abgebrochen wird.
  Spurtitel mit „forced"/„erzwungen" gelten nur als Verdacht (`(forced?)`); einzelne erzwungene
  Einblendungen innerhalb einer bildbasierten Spur sind ohne OCR nicht abschließend prüfbar und
  werden im Spurdialog als solche gekennzeichnet. Kann der Forced-Status einer bildbasierten Spur
  nicht abschließend geprüft werden (kein Track-Flag), fragt das Programm vor dem Lauf ebenfalls
  nach. Die Entscheidung gilt für den gesamten Lauf, wird aber je Datei im Protokoll festgehalten;
  bewusst abgewählte Forced-Spuren erscheinen dort als ausgelassen.
- Weitere Videospuren werden übernommen, wenn sie kompatibel und ausgewählt sind; nicht
  ausgewählte werden als „Fertig (1. Video)" gemeldet.
- Pause stoppt den Nachschub; laufende Dateien werden zu Ende geführt.
- Abbruch beendet laufende Prozesse und entfernt angefangene Zieldateien. Danach ist der Lauf
  vollständig zurückgesetzt: alle Dateien stehen wieder in der Liste (Status „Bereit"/„Vorhanden"),
  alle Fortschrittsbalken und Zähler auf 0. „Start" beginnt einen neuen Lauf; vorhandene MP4 werden
  wie gewohnt abgefragt.
- Überschreib- und Verlust-Dialoge erscheinen im Stil des Hauptfensters (abgerundete Buttons).

### Verhalten

- Die Quelldateien werden **nicht** verändert oder gelöscht.
- Erstellungs- und Änderungsdatum der MKV werden auf die MP4 übernommen.
- Vorhandene MP4-Dateien werden **nicht still überschrieben**: Sie erscheinen als „Vorhanden“; beim Start wird gefragt, ob überschrieben werden soll, „behalten“ lässt sie unverändert.
- Video-/Tonspur-Codecs, die MP4 nicht aufnehmen kann (z. B. TrueHD), führen zum Fehler statt zu
  einer Neukodierung. DTS in MP4 wird per Stream Copy übernommen.

### Portable

- Folgeversionen liegen immer im Verzeichnis der gestarteten EXE: Protokolle im Unterordner
  `log\` (`mkv2mp4_<Datum>_<Zeit>.log`, höchstens 20 Dateien, je 5 MB mit Fortsetzungsdatei,
  Ordner wird bei Bedarf angelegt) und `lastdir.txt`.
- Kein Schreiben nach `%APPDATA%`, `%LOCALAPPDATA%`, `%TEMP%` oder in die Registry; das
  Arbeitsverzeichnis spielt keine Rolle. Ordner verschieben genügt.
- Bei fehlenden Schreibrechten bleibt nur das Fensterprotokoll, mit Hinweis; es wird nicht
  ausgewichen.

### Sprache

Die Oberfläche ist deutsch und englisch. Sie folgt automatisch der Windows-Anzeigesprache
(Deutsch → Deutsch, sonst Englisch). Übersteuern: `mkv2mp4.exe -sprache de` bzw. `-sprache en`.

### Oberfläche

WPF, DPI-unabhängig (scharf bei 100 %, 125 %, 150 %, 175 %), Fenster frei skalierbar.
Das Programmlogo erscheint als Fenster- und Taskleisten-Icon; im Fensterinhalt selbst wird kein Logo angezeigt.
Dasselbe Symbol ist als Icon in der EXE eingebettet (Titelleiste, Taskleiste, Explorer).

### Voraussetzungen

- Windows 10/11 (enthält .NET Framework 4.8). Keine Administratorrechte, keine Installation, keine
  Internetverbindung nötig.
- **Portables ZIP (empfohlen):** `mkv2mp4_v<version>_portable.zip` entpacken und
  `mkv2mp4_v<version>.exe` starten. `ffmpeg.exe` (FFmpeg 9.1), `ffprobe.exe` und `mp4fpsmod.exe` (0.29)
  liegen daneben, ebenso `LIESMICH.txt` und `LIZENZEN\` (Lizenztexte und Quellcodehinweise).
- Alternativ: `ffmpeg` und `ffprobe` im PATH oder neben der EXE und `mp4fpsmod.exe` (v0.29 x64, in
  `tools\`; `build.ps1` kopiert sie neben die EXE) für die Zeitstempel-Korrektur des 23,9-Hz-Bugs.
  Quelle/Lizenz: `tools\mp4fpsmod_README.txt`, `tools\mp4fpsmod_COPYING.txt`.
- Die EXE nutzt immer zuerst die Hilfsprogramme im eigenen Ordner (`Helfer.FindTool`); der PATH ist nur Rückfall.

### Build

```powershell
pwsh -NoProfile -File .\build.ps1
```

Ergebnis: `dist\mkv2mp4_v<version>.exe` und eine Kopie in `1Ausgabe\` (Ablage der Release-EXE); ein
Release-Build erzeugt zusätzlich das vollständige portable Paket
`1Ausgabe\mkv2mp4_v<version>_portable.zip`. Die Version steht in `version.txt` (Format `x.xx`).
`dist/` und `1Ausgabe/` sind nicht versioniert; als Release-Asset dient das portable ZIP.

Das ZIP enthält den Ordner `mkv2mp4_v<version>\` mit `mkv2mp4_v<version>.exe`, `ffmpeg.exe`,
`ffprobe.exe`, `mp4fpsmod.exe`, `LIESMICH.txt` und `LIZENZEN\` (GPL-/LGPL-Texte, Quellcodehinweis,
FFmpeg-Buildkonfiguration, mp4fpsmod-Lizenz). `build.ps1` schreibt die SHA-256 aller drei Programme
fest (`ffmpeg.exe`/`ffprobe.exe`: FFmpeg 9.1-full_build von gyan.dev; `mp4fpsmod.exe`: 0.29).
`mp4fpsmod.exe` stammt aus `tools\`; die großen FFmpeg-Binaries sind nicht versioniert und gehören
nach `tools\bin\` (per Git ausgeschlossen) oder werden über `-ToolsDir` übergeben; sonst bricht
der Build vor dem Kompilieren ab. Die ZIP entsteht aus einem validierten Staging-Ordner erst, wenn
jede Pflichtdatei, Prüfsumme, Version und Lizenz vorliegt; EXE, Kopie und ZIP werden erst danach
an ihren Platz verschoben.

`build.ps1` bricht vor jeder Änderung ab, wenn die Version bereits in `dist` oder `1Ausgabe`
liegt (EXE oder ZIP); vorhandene EXEs und ZIPs werden nie überschrieben. `-Test` baut nur nach
`dist\test\mkv2mp4_v<version>_test.exe`, nie nach `1Ausgabe`, und erzeugt kein ZIP. Kompiliert wird
in eine temporäre Datei, die erst nach Erfolg atomar verschoben wird.

### Aufbau

| Datei | Zweck |
|---|---|
| `src/WpfMain.cs` | Programm (WPF-Oberfläche, Job-Steuerung, ffmpeg-Aufrufe, Texte DE/EN) |
| `src/app.ico` | Programmlogo als Windows-Icon (16–256 px) |
| `tools/make-icon.ps1` | zeichnet das Logo, schreibt `src/app.ico` |
| `src/app.manifest` | DPI-Awareness (PerMonitorV2) |
| `src/VersionInfo.cs` | wird beim Build erzeugt |
| `build.ps1` | kompiliert mit dem .NET-Framework-csc, bettet Icon ein |
| `tests/` | Regressionstests: `ImportRegression.ps1` (30 Fälle), `SameInstanceRegression.ps1` + `SameInstanceHarness.cs` (9 Fälle in derselben Instanz), `PortableRegression.ps1` (portables ZIP: Dateiliste, Offline-MKV/TS, 23,9-Hz-Korrektur, Verschieben), `HardeningRegression.ps1` + `HardeningHarness.cs` (Härtung: Quoting, PATH, `lastdir.txt`, Protokollpuffer-Grenzen mit Kürzungshinweis, `-dateien` mit Semikolon; 12 Szenarien + 3 End-to-End) |
| `Lizenzen/` | Lizenztexte und Quellcodehinweise von FFmpeg 9.1 und mp4fpsmod, als `LIZENZEN\` beigelegt |
| `portable/LIESMICH.txt` | LIESMICH im portablen ZIP |
| `tools/bin/` | nur Build-Eingabe: `ffmpeg.exe`, `ffprobe.exe` (FFmpeg 9.1, Prüfsummen in `build.ps1`); nicht versioniert |
| `RELEASE_NOTES.md` | Produktbeschreibung (EN/DE/RU) für GitHub-Releases |
| `legacy/` | frühere PowerShell- und WinForms-Fassung (nicht mehr verwendet) |


---

## Русский

### Возможности

- Исходная папка, включая сетевые и UNC-пути; каждый MP4 создаётся рядом со своим MKV.
- **Ошибка 23,9 Гц (сетка временных меток):** файлы с обычной частотой (например, 23,976 кадр/с),
  временные метки которых лежат в более грубой сетке (например, 30 кадр/с), распознаются при
  чтении; в строке состояния перечисляются затронутые файлы, счётчик показывает «· n с ошибкой
  23,9 Гц». При перепаковке метки автоматически исправляются на точную частоту с помощью
  `mp4fpsmod` (Stream Copy, без перекодирования, видеоданные не изменяются). Незатронутые файлы
  не изменяются.
- **TS (транспортный поток MPEG) как источник:** файлы `.ts` принимаются на всех путях импорта
  (выбор файлов, перетаскивание, импорт папки, командная строка) и перепаковываются в
  `<Имя>.mp4` рядом с исходным файлом — Stream Copy, без перекодирования; пакеты, частота кадров,
  разрешение и смещение аудио/видео не изменяются. Дорожки данных (например, `timed_id3`) не
  переносятся (только уведомление); несовместимые кодеки (например, MPEG-2 видео) сообщаются с
  причиной; TS-файлы без собственной звуковой дорожки отображаются красным как
  «Fehlerhaft – ohne Tonspur». `.m2ts`/`.mts` не поддерживаются.
- **MP4 как источник:** читаются `.mkv` и `.mp4`. Затронутые MP4 исправляются в
  `<Имя>_korrigiert.mp4` рядом с исходным файлом (исходник не изменяется); незатронутые MP4
  не перепаковываются.
- **Видеофайлы без собственной звуковой дорожки** помечаются как «Fehlerhaft – ohne Tonspur»
  (красный статус ошибки) и никогда не запускаются; существующие целевые файлы не затрагиваются.
- «Обзор…» открывает стандартный диалог Windows с фильтром видеофайлов (`.mkv`, `.mp4`) и множественным выбором;
  выбранные файлы **добавляются** в список (без дублей, существующие записи сохраняются).
  Последняя папка запоминается.
- Каждый MP4 лежит **рядом со своим MKV** (то же имя, расширение `.mp4`) — даже если файлы
  из разных папок стоят в списке вместе.
- Перетаскивание папок или файлов в окно — в том числе на строку источника. Каждый файл
  сохраняет свою папку; папки читаются рекурсивно.
- Счётчик в заголовке и в шапке: «x файлов прочитано — y MP4 преобразовано», при наличии затронутых файлов дополняется «· n с ошибкой 23,9 Гц».
- Автоматическое чтение после выбора папки, «Прочитать заново» по кнопке.
- Подпапки читаются **всегда полностью рекурсивно** (без ограничения глубины); каждая MP4
  остаётся в своей исходной папке. Ссылки (junction/symlink) не отслеживаются.
- От 1 до 3 параллельных преобразований; остальные файлы встают в очередь автоматически и могут
  быть добавлены **во время работы** через «Обзор» или перетаскивание.
- Рядом с общим прогрессом: «Осталось: около mm:ss» и «Скорость: xx МБ/с» — скорость
  измеряется по реально записанным и прочитанным байтам ffmpeg/ffprobe и сглаживается.
- Правый клик по строке: «Сведения о файле» (MKV или существующий MP4) и «Показать в
  Проводнике»; двойной клик открывает сведения.
- Прогресс каждого файла (реальное состояние ffmpeg) и общий индикатор, который обновляется
  в реальном времени. После завершения работы общий индикатор сбрасывается на 0 %.
- Клик по значку программы в правом верхнем углу показывает версию на две секунды.
- «Журнал» открывает отдельное окно с текущим журналом (время, зелёный/оранжевый/красный);
  «Копировать», «Сохранить…», «Закрыть». Новые записи появляются сразу. Окно сохраняет весь
  запуск и после записи файла журнала. После завершения запуска журнал автоматически
  записывается как `mkv2mp4_<дата>_<время>.log` в подпапку `log/` **рядом с EXE**; не более
  20 файлов, по 5 МБ с продолжением. При неудачном преобразовании полный вывод ffmpeg
  сохраняется как `ffmpeg_<дата>_<время>_<файл>.txt` в той же папке (не более 5 МБ).
- Статус каждого файла: ожидает, активно, готово, уже есть, ошибка.
- **Быстрая проверка звука:** после чтения все звуковые дорожки локальных файлов проверяются
  тремя короткими пробами декодирования (начало, середина, конец; по 2 секунды, лимит
  5 секунд на файл). Проверка **не блокирует**: замечания пишутся в журнал и в подсказку;
  преобразование всегда выполняется. Решающим является сам ремукс.
- **Entf** в списке удаляет отмеченные строки (множественный выбор) сразу, без вопроса;
  активные и проверяемые файлы защищены, ожидающие можно удалять и во время работы.
  Удаляются только записи списка — файлы MKV, MP4 и субтитров на диске не трогаются.
- Все совместимые дорожки копируются: все видео- и аудиодорожки, субтитры только в форматах,
  которые понимает MP4 (mov_text/tx3g). Язык, названия, флаги, главы и метаданные
  сохраняются. Без перекодирования.
- Выбор дорожек: при несовместимых дорожках перед преобразованием появляется диалог;
  совместимые дорожки отмечены, несовместимые красные. Перед продолжением явно указывается,
  что будет потеряно.
- **Дополнительные аудиофайлы:** кнопка «Добавить аудиофайлы…» в диалоге дорожек открывает
  стандартный диалог Windows (множественный выбор, любые доступные папки). Формат контейнера и
  звуковые дорожки определяются через ffprobe, а не по расширению файла; поддерживаются, в
  частности, MKV, MKA, MP4, M4A, MP3, AAC/ADTS, AC3/E-AC3, DTS, FLAC, OPUS, OGG и WAV, а также
  файлы с видео и звуком (предлагаются только звуковые дорожки). Каждую дорожку можно отдельно
  включить, отключить и удалить, задать язык, название, флаг default и смещение по времени в
  миллисекундах (положительное или отрицательное); одна и та же дорожка не добавляется дважды.
  Несовместимые кодеки выделены красным и недоступны, файлы без звуковой дорожки отклоняются с
  сообщением. Добавленные дорожки показывают имя файла как источник и отделены от дорожек
  видеофайла. Всё копируется потоком (stream copy); существующие звуковые дорожки можно
  сохранить или заменить добавленными. «OK» только подтверждает выбор — преобразование
  начинается по кнопке «Старт». «Отмена» отменяет все неподтверждённые изменения; у каждого файла
  свой выбор.
- **Защита источников:** целевой файл задания не может быть источником того же или другого
  задания. Проверка использует идентичность файла Windows (том + индекс файла), поэтому
  распознаются жёсткие ссылки, символьные ссылки, различия регистра и другие варианты пути.
  Затронутые задания не запускаются и называют причину; разрешение на перезапись никогда не
  отменяет эту защиту. Файлы, выбранные в диалоге дорожек, резервируются с момента выбора; если
  такой файл является целью выполняющегося задания, он отклоняется. Регистрация источника и
  выдача цели сериализованы и не могут обогнать друг друга.
- **Последовательное редактирование дорожек:** пока открыт диалог дорожек задания, оно удалено из
  очереди и не может быть запущено параллельным заданием, которое завершается. Уже обрабатываемые
  файлы не редактируются. «OK» не запускает преобразование при неактивной программе.
- **Принудительные субтитры (forced)** распознаются (`disposition:forced`, независимо от default)
  и помечаются в списке как «Untertitel 1 (forced)». Текстовые forced-дорожки (SRT/ASS)
  конвертируются в mov_text и сохраняются в MP4 с флагом `forced`, поэтому плеер показывает их
  автоматически. Растровые forced-субтитры (PGS/VobSub) MP4 технически не поддерживает: перед
  запуском пользователь решает — преобразовать без них, пропустить файл или отменить. Если
  forced-статус растровой дорожки нельзя проверить окончательно (нет флага дорожки), программа
  также спрашивает перед запуском. Решение действует на весь запуск, но фиксируется в протоколе
  по каждому файлу; сознательно снятые forced-дорожки отмечаются как пропущенные.
- Субтитры, которые MP4 не поддерживает (например, PGS), пропускаются с примечанием (кроме
  текстовых forced, см. выше); файл всё равно перепаковывается и помечается «Готово (без
  субтитров)». В диалоге дорожек такие
  субтитры можно сохранить отдельно рядом с MKV (SRT/ASS/SUP, без OCR).
- Дополнительные видеодорожки копируются, если они совместимы и выбраны; невыбранные
  помечаются «Готово (1-е видео)».
- Существующие MP4 **никогда не перезаписываются**: статус «Уже есть», файл пропускается.
  Перед запуском задаётся вопрос об overwrite; при отказе записи сразу удаляются из списка.
- **Автоматическая быстрая проверка звука** выполняется только для локальных дисков
  (внутренние SSD/HDD, локальные USB); NAS, SMB, UNC и ссылки пропускаются.

### Поведение

- Исходные файлы **никогда** не изменяются и не удаляются.
- MP4 получает дату создания и изменения своего MKV.
- Неполные выходные файлы считаются ошибкой; при сбое преобразования временная запись
  удаляется, существующая MP4 остаётся нетронутой (атомарная замена).
- Ошибки остаются видимыми и называют причину: файл, дорожку, код выхода (десятичный,
  hex, AVERROR) и исходные сообщения ffmpeg; полный вывод сохраняется в файл.
- Кодеки, которые MP4 не поддерживает (например, TrueHD), приводят к ошибке, а не к
  перекодированию. DTS копируется как есть.
- Дополнительные звуковые дорожки копируются без `-shortest`; результат имеет длину самого
  длинного выбранного потока. Отличия длительности и смещение по времени отображаются и
  учитываются при проверке. MP4 хранит названия дорожек как `handler_name` (например,
  «KommentarDE»); некоторые плееры показывают это поле только в меню дорожек или не показывают
  вовсе. Единственная звуковая дорожка в MP4 технически всегда default; при нескольких дорожках
  выбор стандарта действует.

### Портативность

- Все файлы программы находятся рядом с запущенным EXE: журналы в подпапке `log/`
  (не более 20 файлов, по 5 МБ) и `lastdir.txt`.
- Ничего не пишется в `%APPDATA%`, `%LOCALAPPDATA%`, `%TEMP%` или реестр; рабочая папка
  не важна. Достаточно перенести папку.

### Язык

- Интерфейс на немецком и английском, автоматически по языку Windows (немецкий → немецкий,
  иначе английский). Принудительно: `-sprache de` или `-sprache en`.

### Интерфейс

- WPF, независимый от DPI (чётко при 100 %, 125 %, 150 %, 175 %), окно свободно
  масштабируется.

### Требования

- Windows 10 или 11 с .NET Framework 4.8; права администратора, установка и подключение к интернету не нужны
- **Портативный ZIP (рекомендуется):** распакуйте `mkv2mp4_v<версия>_portable.zip` и запустите
  `mkv2mp4_v<версия>.exe`; рядом уже лежат `ffmpeg.exe` (FFmpeg 9.1), `ffprobe.exe`, `mp4fpsmod.exe` (0.29),
  а также `LIESMICH.txt` и `LIZENZEN\` (тексты лицензий и указания об исходном коде)
- Иначе: `ffmpeg` и `ffprobe` в `PATH` или рядом с EXE; `mp4fpsmod.exe` рядом с EXE (лежит в `tools\`,
  копируется сборкой; 64-битная Windows) для исправления временных меток
- EXE всегда сначала использует программы в своей папке (`Helfer.FindTool`); `PATH` — только запасной вариант

### Сборка

```powershell
pwsh -NoProfile -File .\build.ps1
```

Результат: `dist\mkv2mp4_v<версия>.exe` и копия в `1Ausgabe\`; сборка релиза дополнительно создаёт
полный портативный пакет `1Ausgabe\mkv2mp4_v<версия>_portable.zip`. Версия задаётся в `version.txt`;
`src/VersionInfo.cs` создаётся при сборке.

ZIP содержит папку `mkv2mp4_v<версия>\` с `mkv2mp4_v<версия>.exe`, `ffmpeg.exe`, `ffprobe.exe`,
`mp4fpsmod.exe`, `LIESMICH.txt` и `LIZENZEN\` (тексты GPL/LGPL, указание об исходном коде,
конфигурация сборки FFmpeg, лицензия mp4fpsmod). `build.ps1` фиксирует SHA-256 всех трёх программ
(`ffmpeg.exe`/`ffprobe.exe`: FFmpeg 9.1-full_build от gyan.dev; `mp4fpsmod.exe`: 0.29).
`mp4fpsmod.exe` берётся из `tools\`; большие двоичные файлы FFmpeg не версионируются и кладутся
в `tools\bin\` (исключён Git) или передаются через `-ToolsDir`; иначе сборка прерывается до
компиляции. ZIP собирается из проверенной промежуточной папки только при наличии всех обязательных
файлов, контрольных сумм, версии и лицензий; EXE, копия и ZIP перемещаются на место только после проверки.

`build.ps1` прерывается до любых изменений, если такая версия уже есть в `dist` или `1Ausgabe`
(EXE или ZIP); существующие EXE и ZIP никогда не перезаписываются. `-Test` собирает только в
`dist\test\mkv2mp4_v<версия>_test.exe`, никогда в `1Ausgabe`, и не создаёт ZIP. Компиляция идёт во
временный файл, который атомарно перемещается на место только после успеха.

### Структура

| Файл | Назначение |
|---|---|
| `src/WpfMain.cs` | вся программа: XAML, управление очередью, вызовы ffmpeg, проверки |
| `src/app.manifest` | DPI awareness (PerMonitorV2) |
| `src/VersionInfo.cs` | создаётся при каждой сборке |
| `build.ps1` | компиляция через csc из .NET Framework, встраивание значка |
| `version.txt` | версия в формате `x.yy` |
| `src/app.ico` | значок программы (создаёт `tools/make-icon.ps1`) |
| `src/logo.png` | логотип как значок окна/панели задач (в самом окне не отображается) |
| `1Bilder/` | исходный логотип |
| `tools/make-icon.ps1` | масштабирует логотип и пишет `src/app.ico` |
| `tests/` | регрессионные тесты: `ImportRegression.ps1` (30 случаев), `SameInstanceRegression.ps1` + `SameInstanceHarness.cs` (9 случаев в одном экземпляре), `PortableRegression.ps1` (портативный ZIP: список файлов, офлайн MKV/TS, коррекция 23,9 Гц, перенос папки), `HardeningRegression.ps1` + `HardeningHarness.cs` (защита: кавычки, PATH, `lastdir.txt`, ограничения буфера журнала с пометкой об усечении, `-dateien` с точкой с запятой; 12 сценариев + 3 сквозных) |
| `Lizenzen/` | тексты лицензий и указания об исходном коде FFmpeg 9.1 и mp4fpsmod (в ZIP как `LIZENZEN\`) |
| `portable/LIESMICH.txt` | файл LIESMICH в портативном ZIP |
| `tools/bin/` | только для сборки: `ffmpeg.exe`, `ffprobe.exe` (FFmpeg 9.1, SHA-256 в `build.ps1`); не версионируется |
| `legacy/` | прежние версии на PowerShell и WinForms (не используются) |
