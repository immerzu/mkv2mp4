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
- **Additional audio files**: add one or more external files (MKV, MKA, MP4, M4A, MP3, AAC, AC3,
  E-AC3, DTS, FLAC, OPUS, OGG, WAV and other containers ffmpeg can read) in the track dialog; their
  audio tracks are detected by ffprobe, shown with file name, selectable individually and copied
  as-is with optional language, title, default flag and millisecond offset. Existing audio can be
  kept or replaced; "OK" never starts a conversion.
- **Source protection**: a target file is never one of the job's or another job's sources; file
  identity checks also catch hard links, symlinks and different path spellings. Overwrite approval
  cannot bypass this. Sources selected in the track dialog are reserved from the moment of
  selection; a file that is the target of a running job is rejected, and source registration and
  target delivery are serialised. Track dialogs also remove the edited job from the run queue, so a
  parallel job finishing cannot start it.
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
- MP4 stores track labels as `handler_name`; some players show this only in the track menu or not
  at all. A single audio track is always the default in MP4; with several audio tracks the chosen
  default applies.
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
- **Zusätzliche Audiodateien**: eine oder mehrere externe Dateien (MKV, MKA, MP4, M4A, MP3, AAC,
  AC3, E-AC3, DTS, FLAC, OPUS, OGG, WAV und weitere von ffmpeg lesbare Container) im Spurdialog
  hinzufügen; die Tonspuren werden per ffprobe erkannt, mit Dateiname angezeigt, einzeln auswählbar
  und unverändert übernommen — wahlweise mit Sprache, Titel, Standardkennzeichnung und
  Millisekunden-Versatz. Vorhandene Tonspuren können bleiben oder ersetzt werden; „OK" startet nie
  eine Umwandlung.
- **Quellenschutz**: Zieldateien sind nie Quellen desselben oder eines anderen Jobs; die
  Dateiidentität erkennt auch Hardlinks, Symlinks und andere Pfadschreibweisen. Eine
  Überschreibfreigabe hebt den Schutz nicht auf. Im Spurdialog ausgewählte Quellen sind ab der
  Auswahl reserviert; eine Datei, die Ziel eines laufenden Jobs ist, wird abgewiesen. Registrierung
  und Bereitstellung sind serialisiert. Der bearbeitete Job verlässt während des Spurdialogs die
  Warteschlange und kann nicht parallel starten.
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
- MP4 speichert Spurbezeichnungen als `handler_name`; manche Player zeigen dieses Feld nur im
  Spurenmenü oder gar nicht. Eine einzelne Tonspur ist in MP4 immer Default; bei mehreren Tonspuren
  wirkt die gewählte Kennzeichnung.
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
- **Дополнительные аудиофайлы**: один или несколько внешних файлов (MKV, MKA, MP4, M4A, MP3, AAC,
  AC3, E-AC3, DTS, FLAC, OPUS, OGG, WAV и другие читаемые ffmpeg контейнеры) добавляются в диалоге
  дорожек; звуковые дорожки определяются через ffprobe, показываются с именем файла, выбираются
  по отдельности и копируются без изменений — при желании с языком, названием, флагом default и
  смещением в миллисекундах. Существующие дорожки можно сохранить или заменить; «OK» никогда не
  запускает преобразование.
- **Защита источников**: целевой файл никогда не является источником своего или другого задания;
  идентичность файла распознаёт жёсткие и символьные ссылки, а также другие варианты пути.
  Разрешение на перезапись не отменяет защиту. Источники, выбранные в диалоге дорожек,
  резервируются с момента выбора; файл, являющийся целью выполняющегося задания, отклоняется.
  Регистрация и выдача цели сериализованы. Редактируемое задание удаляется из очереди на время
  диалога и не может запуститься параллельно.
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
- MP4 хранит названия дорожек как `handler_name`; некоторые плееры показывают это поле только в
  меню дорожек или не показывают вовсе. Единственная звуковая дорожка в MP4 всегда default; при
  нескольких дорожках действует выбранный флаг.
- Достаточно EXE из релизных ассетов — установщик не нужен.
