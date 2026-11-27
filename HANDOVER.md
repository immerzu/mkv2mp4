# Übergabe — mkv2mp4 (Stand 2026-11-27, v3.02)

## Ziel

MKV-Dateien verlustfrei in MP4 umpacken, damit Kodi beim Spulen nicht ruckelt.
Remux mit `-c copy`: Bitrate, Auflösung, Bildrate bleiben unverändert.

## Stand

- **v3.02 veröffentlicht**: <https://github.com/immerzu/mkv2mp4/releases/tag/v3.02>
- Repo: <https://github.com/immerzu/mkv2mp4>, Branch `main`.
- EXE: `dist\mkv2mp4_v3.02.exe` (eine Datei, keine Installation).
- Oberfläche: WPF, DPI-unabhängig (bei 175 % getestet, 1435×665 physisch, scharf).
- Konvertierung: 1–3 parallel, Fortschritt je Datei aus `ffmpeg -progress`, Gesamtbalken,
  Pause (stoppt Nachschub), Abbruch (beendet Prozesse, löscht angefangene Dateien).
- Prüfung je Datei: gleiche Videopaketzahl, Dauer ±0,5 s; sonst Fehler.

## Architektur

Alles in `src/WpfMain.cs`:

- `Job` — eine Datei (Quelle, Ziel, Größe, Dauer, Prozent, Status) mit `INotifyPropertyChanged`.
- `MainWindow` — XAML als Zeichenkette (`XamlReader.Parse`), danach Steuerung per Name.
- Scheduler: `_warteschlange`, `_slots[3]`, `StarteNaechsten()`; jeder Job läuft in `Task.Run`.
- `StarteFfmpeg` liest `-progress pipe:1` (Zeilen `out_time_us=…`) und rechnet Prozent.
- `PruefeKompatibel` (ffprobe CSV), `Pakete`/`PruefePakete` (Videopakete + Dauer).

## Entscheidungen (und warum)

1. **WPF statt WinForms.** WinForms ließ sich unter 175 % nicht zuverlässig skalieren
   (Manifest, `AutoScaleMode`, Geräte-DPI lieferten widersprüchliche Werte). WPF rechnet in
   DIPs und ist damit unabhängig von der Windows-Skalierung.
2. **Remux statt Neukodierung.** Das war der Zweck; jede Kodierung würde Qualität und Zeit kosten.
3. **Vorhandene MP4 nicht überschreiben.** Status „Vorhanden", kein Dialog, kein Datenverlust.
4. **Pause = Nachschub stoppen.** Laufende Dateien laufen zu Ende; „Fortsetzen" startet die nächsten.
5. **Prüfung nach jeder Datei.** Schutz davor, eine kaputte Ausgabe als Erfolg zu melden.
6. **Eine ListView mit fünf Spalten** statt zwei getrennter Listen: Zuordnung MKV↔MP4 kann nicht
   verloren gehen, Scrollen ist immer synchron.

## Fallstricke (teuer gelernt)

- `ffprobe -of csv=p=0` liefert **Codec zuerst, Typ danach** (`h264,video`) — nicht umgekehrt.
- Fortschritt nur über `-progress pipe:1`; `-stats` schreibt auf stderr und ist nicht parsebar.
- Screenshots/`GetWindowRect` aus einer **nicht DPI-fähigen** Shell liefern virtualisierte Werte
  (820 statt 1435) und schneiden das Bild ab. Vorher `SetProcessDPIAware()` aufrufen.
- `DeviceDpi` ist 96, solange der Prozess nicht DPI-aware ist — daraus keine Skalierung ableiten.
- `ProcessStartInfo.ArgumentList` gibt es im .NET Framework nicht; Argumente als String mit
  Anführungszeichen bauen.
- ffmpeg bei Abbruch killen und die angefangene Zieldatei löschen.

## Offene Punkte

- Erster Lauf über die echten Serienordner (viele Dateien, Netzwerkpfad).
- Untertitel werden nicht übernommen (MP4 kann kein PGS); bei Bedarf separat als `.srt`.
- Pause-Semantik ist dokumentiert, aber noch nicht mit langen Dateien praktisch geprüft.

## Nächster Schritt

1. Testlauf mit einem echten Serienordner (kleine Auswahl, `Unterordner` aus).
2. Ergebnis in Kodi spulen; erst danach den ganzen Bestand umwandeln.
3. Bei Änderungen: Version in `version.txt` anheben, bauen, committen, Release anlegen.
