# mkv2mp4 — Arbeitscheckliste FEATURE-033 (Forced Subtitles)

Ausgangscommit `4f5b75664e4f2c8899dd336be70a310b7fdc632d` · Version 3.47 · 2026-12-04

| Bereich | Status | Ergebnis / Nachweis |
|---|---|---|
| **A01 Erkennung** | erledigt | ffprobe um `stream_disposition=forced` erweitert; `Spur.Forced` und `Spur.Konvertieren`; Default und Forced getrennt; Bezeichnung „Untertitel 1 (forced)"; Spurdialog zeigt sie über die Bezeichnung. Spurtitel werden nicht als Nachweis gewertet. |
| **A02 Übernahme** | erledigt | Forced-Text (subrip/ass/ssa/webvtt) → `IstKompatibel` true, gezielte `-c:s:<idx> mov_text`-Konvertierung **nach** `-c copy`; `-disposition:s:N forced/default+forced`; MP4-Nachweis: `mov_text`, `disposition:forced=1`, Sprache, Text und Zeiten erhalten. Normale Untertitel werden nicht als forced markiert. |
| **A03 Bildbasiert** | erledigt (Technik dokumentiert) | PGS/VobSub bleiben inkompatibel; `Job.ForcedBild` markiert die Datei; Dialog vor dem Lauf (Ja = ohne Forced umwandeln, Nein = überspringen, Abbrechen = kein Lauf). PGS-Erzeugung mit Bordmitteln nicht möglich → praktisch mit Testhaken geprüft (Dialog, Nein → keine MP4, Ja → MP4 ohne diese Spur). |
| **A04 Recherche** | erledigt | ffmpeg-Doku (`-disposition`, `disp:`-Specifier, `+`-Kombination), MP4-Dispositions-Test mit ffmpeg 9.1, **RFC 9559 = Matroska** (nicht ISOBMFF); MP4-Disposition nach ISO/IEC 14496-12. Erkenntnis: MP4 speichert `forced` im Track-Header; Kodi wertet das Flag aus (nicht praktisch getestet). |
| **A05 Tests** | erledigt (mit Lücken) | Siehe unten. |

## Nachweise (v3.47)

| Test | Ergebnis |
|---|---|
| forced1.mkv (nur forced SRT) | MP4: `mov_text`, `default=1`, `forced=1`, `language=deu`; Text „Deutsch erzwungen", 00:00:01–00:00:03 |
| mixed.mkv (normal + forced SRT) | MP4: **eine** Untertitelspur (forced), `forced=1`; normale Spur bleibt Hinweis; Datei braucht Spurauswahl-Bestätigung (`-alle`) |
| multi.mkv (2 Audio, 2 forced deu/eng) | MP4: 2 × `mov_text`, beide `forced=1`, Sprachen deu/eng |
| ohne.mkv (keine Untertitel) | MP4 ohne Untertitelspur, Fertig |
| Bildbasiert (Testhaken) | Dialog erscheint; „Nein" → keine MP4, Status Bereit; „Ja" → MP4, Lauf abgeschlossen |

## Einschränkungen
- PGS/VobSub konnten nicht echt erzeugt werden (ffmpeg kann Text nicht in Bitmap wandeln). Der Dialog-/Ablaufpfad ist mit einem temporären Testhaken belegt (nicht im Release).
- Kodi-Automatik nicht praktisch geprüft (keine Testumgebung).
- Der MP4-Muxer setzt die **erste** Untertitelspur auf `default=1`, auch wenn die Quelle `default=0` hatte (ffmpeg-Verhalten, nicht Programmfehler). `forced` wird korrekt übernommen.
