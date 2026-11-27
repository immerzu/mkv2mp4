# Übergabe — mkv2mp4 (Stand 2026-11-27, v3.03)

## Ziel

MKV-Dateien verlustfrei in MP4 umpacken, damit Kodi beim Spulen nicht ruckelt.
Remux mit `-c copy`: Bitrate, Auflösung, Bildrate bleiben unverändert.

## Stand

- **v3.03 veröffentlicht**: <https://github.com/immerzu/mkv2mp4/releases/tag/v3.03>
- Repo: <https://github.com/immerzu/mkv2mp4>, Branch `main`.
- EXE: `dist\mkv2mp4_v3.03.exe` — liegt nur lokal, ist **Release-Asset** (nicht im Repo).
- Oberfläche: WPF, DPI-unabhängig (bei 175 % getestet, 1435×665 physisch, scharf).
- Konvertierung: 1–3 parallel, Fortschritt je Datei aus `ffmpeg -progress`, Gesamtbalken und
  Zähler laufen mit, Pause (stoppt Nachschub), Abbruch (beendet Prozesse, löscht angefangene
  Dateien), Start setzt danach ohne Neu-Einlesen fort.
- Prüfung je Datei: gleiche Videopaketzahl, Dauer ±0,5 s; sonst Fehler.
- Untertitel: nicht übernommen, aber sichtbar gemeldet („Fertig (ohne UT)", Anzahl in Statuszeile).

## Architektur

Alles in `src/WpfMain.cs`:

- `Job` — eine Datei (Quelle, Ziel, Größe, Dauer, Prozent, Status, Untertitelzahl) mit
  `INotifyPropertyChanged`; `StatusAuffrischen()` meldet StatusText/StatusBrush neu.
- `MainWindow` — XAML als Zeichenkette (`XamlReader.Parse`), danach Steuerung per Name.
- Scheduler: `_warteschlange`, `_slots[3]`, `StarteNaechsten()`; jeder Job läuft in `Task.Run`.
- `StarteFfmpeg` liest `-progress pipe:1` (Zeilen `out_time_us=…`) und meldet Prozent über den
  Dispatcher, inklusive `StatistikAktualisieren()`.
- `PruefeKompatibel` (ffprobe CSV, zählt Untertitelspuren), `Pakete`/`PruefePakete`.

## Entscheidungen (und warum)

1. **WPF statt WinForms.** WinForms ließ sich unter 175 % nicht zuverlässig skalieren.
2. **Remux statt Neukodierung.** Zweck des Programms; Kodierung kostet Qualität und Zeit.
3. **Vorhandene MP4 nicht überschreiben.** Status „Vorhanden", kein Dialog, kein Datenverlust.
4. **Pause = Nachschub stoppen.** Laufende Dateien laufen zu Ende; „Fortsetzen" startet die nächsten.
5. **Prüfung nach jeder Datei.** Schutz davor, eine kaputte Ausgabe als Erfolg zu melden.
6. **Untertitel = Hinweis, kein Fehler.** PGS/SRT passen nicht in MP4; Video-/Toncodecs, die nicht
   passen (DTS), bleiben ein Fehler.
7. **dist/ nicht versioniert.** Die EXE wird je Release angehängt (`gh release upload`), damit
   `.gitignore` keine Ausnahme je Version braucht.

## Fallstricke (teuer gelernt)

- `ffprobe -of csv=p=0` liefert **Codec zuerst, Typ danach** (`h264,video`) — nicht umgekehrt.
- Fortschritt nur über `-progress pipe:1`; `-stats` schreibt auf stderr und ist nicht parsebar.
- Screenshots/`GetWindowRect` aus einer **nicht DPI-fähigen** Shell liefern virtualisierte Werte
  und schneiden das Bild ab. Vorher `SetProcessDPIAware()` aufrufen.
- `ProcessStartInfo.ArgumentList` gibt es im .NET Framework nicht; Argumente als String quoten.
- UI-Abfrage per `UIAutomationClient` scheitert in **PowerShell 7** (Assemblyversion 10.0.0.0);
  mit `powershell.exe` (5.1) funktioniert es.
- ffmpeg bei Abbruch killen und die angefangene Zieldatei löschen.

## Offene Punkte

- **Zweisprachigkeit** (deutsch + englisch) für Oberfläche und Repo — offener Auftrag.
- Release-Seiten: Titel nur `v<version>`, keine weiteren Texte in den Versionen.
- Erster Lauf über die echten Serienordner (viele Dateien, Netzwerkpfad) und Spultest in Kodi.
- Pause-Semantik ist dokumentiert, aber noch nicht mit sehr langen Dateien praktisch geprüft.

## Nächster Schritt

1. Zweisprachigkeit umsetzen (Sprachumschaltung oder zweisprachige Texte), Version 3.04.
2. Testlauf mit einem echten Serienordner (kleine Auswahl, `Unterordner` aus).
3. Ergebnis in Kodi spulen; erst danach den ganzen Bestand umwandeln.
4. Bei Änderungen: Version in `version.txt` anheben, bauen, committen, Release + `gh release upload`.
