# mkv2mp4 — lossless MKV → MP4 remux

**No re-encoding.** Video and audio are copied bit for bit (`-c copy`); resolution, bitrate and
frame rate stay exactly as they were. The result is a standards-compliant MP4 that seeks smoothly
in players and on TV devices.

## Features

- **One MP4 next to every MKV** — same name, `.mp4` extension, in the file's own folder, also when
  files from several folders are queued together.
- **Up to 3 parallel conversions**; further files queue up automatically and can be added while a
  run is in progress.
- **Folder scan is always fully recursive**; network paths (SMB/UNC) are supported, links
  (junctions/symlinks) are not followed.
- **Track selection** with a compatibility check before conversion: all compatible video and audio
  tracks are copied, languages/titles/flags, chapters and metadata are kept.
- **Subtitles** that MP4 cannot hold (e.g. PGS) are skipped with a note and can be saved separately
  as SRT/ASS/SUP next to the MKV.
- **Data integrity check** after every conversion; differences are reported, the finished MP4 is
  kept — the remux itself is the standard.
- **Fast audio check** (local drives only): three short decode samples per file, advisory only.
- **Live per-file progress**, overall progress, remaining time and speed, pause and cancel.
- **Error diagnosis**: file, track, exit code (decimal/hex/AVERROR) and the original ffmpeg
  messages go to the log; the complete ffmpeg output is stored as a text file.
- **Existing MP4s are never overwritten** — shown as "Present" and skipped.
- **Portable**: no installation, no registry, no data outside the program folder. Logs go to the
  `log\` subfolder next to the EXE (last 20 files).

## Requirements

- Windows 10 or 11 with .NET Framework 4.8
- `ffmpeg` and `ffprobe` in `PATH` or next to the EXE

## Notes

- Codecs that MP4 cannot hold (e.g. TrueHD) cause an error instead of re-encoding. DTS is copied.
- Source files are never modified or deleted.
- A file that cannot be remuxed is reported with its exact reason; nothing is repaired silently.
- Only the EXE from the release assets is needed — no installer.

---

# Deutsch

**Verlustfreies Umpacken von MKV nach MP4 — ohne Neukodierung.** Bild und Ton werden bitgenau
kopiert (`-c copy`); Auflösung, Bitrate und Bildrate bleiben unverändert. Das Ergebnis ist eine
normgerechte MP4, die in Playern und auf TV-Geräten flüssig spult.

## Funktionen

- **Eine MP4 neben jeder MKV** — gleicher Name, Endung `.mp4`, im Ordner der Datei; auch wenn
  Dateien aus mehreren Ordnern gemeinsam in der Liste stehen.
- **Bis zu 3 parallele Umwandlungen**; weitere Dateien rücken automatisch nach und lassen sich
  während eines Laufs ergänzen.
- **Ordnersuche immer vollständig rekursiv**; Netzwerkpfade (SMB/UNC) werden unterstützt,
  Verknüpfungen (Junction/Symlink) nicht verfolgt.
- **Spurauswahl** mit Kompatibilitätsprüfung vor der Umwandlung: alle kompatiblen Video- und
  Tonspuren werden kopiert, Sprache/Titel/Kennzeichnungen, Kapitel und Metadaten bleiben erhalten.
- **Untertitel**, die MP4 nicht aufnehmen kann (z. B. PGS), werden mit Hinweis übersprungen und
  können separat als SRT/ASS/SUP neben der MKV gespeichert werden.
- **Datenintegritätsprüfung** nach jeder Umwandlung; Abweichungen werden gemeldet, die fertige MP4
  bleibt erhalten — maßgeblich ist das Umpacken selbst.
- **Audio-Schnellprüfung** (nur lokale Laufwerke): drei kurze Stichproben je Datei, nur als Hinweis.
- **Fortschritt je Datei und gesamt**, Restzeit und Geschwindigkeit, Pause und Abbruch.
- **Fehlerdiagnose**: Datei, Spur, Exitcode (dezimal/hex/AVERROR) und die Originalmeldungen von
  ffmpeg landen im Protokoll; die vollständige ffmpeg-Ausgabe wird als Textdatei abgelegt.
- **Vorhandene MP4 werden nie überschrieben** — Status „Vorhanden", wird übersprungen.
- **Portable**: keine Installation, keine Registry, keine Daten außerhalb des Programmordners.
  Protokolle liegen im Unterordner `log\` neben der EXE (die letzten 20 Dateien).

## Voraussetzungen

- Windows 10 oder 11 mit .NET Framework 4.8
- `ffmpeg` und `ffprobe` im `PATH` oder neben der EXE

## Hinweise

- Codecs, die MP4 nicht aufnehmen kann (z. B. TrueHD), führen zum Fehler statt zur Neukodierung.
  DTS wird kopiert.
- Quelldateien werden nie verändert oder gelöscht.
- Eine Datei, die sich nicht umpacken lässt, wird mit ihrem genauen Grund gemeldet; nichts wird
  stillschweigend repariert.
- Es genügt die EXE aus den Release-Assets — kein Installer.

---

# Русский

**Перепаковка MKV в MP4 без перекодирования.** Видео и звук копируются побитно (`-c copy`);
разрешение, битрейт и частота кадров не меняются. Результат — соответствующий стандарту MP4,
который плавно перематывается в плеерах и на телевизорах.

## Возможности

- **Один MP4 рядом с каждым MKV** — то же имя, расширение `.mp4`, в папке файла; в том числе
  когда файлы из разных папок стоят в очереди вместе.
- **До 3 параллельных преобразований**; остальные файлы встают в очередь автоматически и могут
  быть добавлены во время работы.
- **Обход папок всегда полностью рекурсивный**; сетевые пути (SMB/UNC) поддерживаются,
  ссылки (junction/symlink) не отслеживаются.
- **Выбор дорожек** с проверкой совместимости перед преобразованием: все совместимые видео- и
  аудиодорожки копируются, язык/названия/флаги, главы и метаданные сохраняются.
- **Субтитры**, которые MP4 не поддерживает (например, PGS), пропускаются с примечанием и могут
  быть сохранены отдельно как SRT/ASS/SUP рядом с MKV.
- **Проверка целостности данных** после каждого преобразования; расхождения сообщаются, готовый
  MP4 сохраняется — решающим является само перепаковывание.
- **Быстрая проверка звука** (только локальные диски): три короткие пробы на файл, только как
  примечание.
- **Прогресс по каждому файлу и общий**, оставшееся время и скорость, пауза и отмена.
- **Диагностика ошибок**: файл, дорожка, код выхода (десятичный/hex/AVERROR) и исходные сообщения
  ffmpeg записываются в журнал; полный вывод ffmpeg сохраняется в текстовый файл.
- **Существующие MP4 никогда не перезаписываются** — статус «Present», файл пропускается.
- **Портативность**: без установки, без реестра, без данных вне папки программы. Журналы
  находятся в подпапке `log\` рядом с EXE (последние 20 файлов).

## Требования

- Windows 10 или 11 с .NET Framework 4.8
- `ffmpeg` и `ffprobe` в `PATH` или рядом с EXE

## Примечания

- Кодеки, которые MP4 не поддерживает (например, TrueHD), приводят к ошибке, а не к
  перекодированию. DTS копируется.
- Исходные файлы никогда не изменяются и не удаляются.
- Файл, который невозможно перепаковать, сообщается с точной причиной; ничего не исправляется
  молча.
- Достаточно EXE из релизных ассетов — установщик не нужен.
