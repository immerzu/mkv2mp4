# mkv2mp4 — Arbeitscheckliste FIX-034 (Forced Subtitles)

Ausgangscommit `5a01715609419900f2930c2e7d1875c483ae2546` · Version 3.48 · 2026-12-04

| Bereich | Status | Ergebnis |
|---|---|---|
| **A01 Erkennung** | teilweise / dokumentiert | Track-Flag `disposition:forced` zuverlässig; Spurtitel „forced/erzwungen" als **Verdacht** (`(forced?)`, `Spur.ForcedVerdacht`); bei bildbasierten Spuren wird der Grund ergänzt: „einzelne Forced-Einblendungen nicht abschliessend pruefbar". Einzelne Forced-Einblendungen **innerhalb** einer normalen PGS-/VobSub-Spur sind ohne vollständige Dekodierung/OCR nicht erkennbar — das wird ausdrücklich gekennzeichnet, nicht als „keine Forced" gewertet. Kein zusätzlicher Netzwerk-Durchlauf. |
| **A02 MP4-Integration** | erledigt (Grenzen dokumentiert) | Text-Forced → mov_text mit `forced=1` (Nachweis); bildbasiert nicht möglich. **Default-Verhalten:** Der MP4-Muxer setzt die erste Untertitelspur auf `default=1` — auch bei `-disposition:s:0 0` (mit ffmpeg 9.1 nachgewiesen). Bei Forced-Spuren unschädlich; bei normalen Spuren ffmpeg-Eigenheit, nicht ohne Nachbearbeitung vermeidbar. |
| **A03 Sicherheitsabfrage** | erledigt | Zentrale Prüfung `ForcedPruefen` in `StarteNaechsten`: gilt für Stapelstart, Spurauswahl (`SpurenWaehlen` → `StarteNaechsten`) und nachträglich hinzugefügte Dateien (`HinzugefuegtUebernehmen` → `StarteNaechsten`). Entscheidung einmal pro Lauf (`_forcedFreigabe`), Ja/Nein/Abbrechen; Nein = Datei überspringen (Bereit, Hinweis bleibt), Abbrechen = Lauf beenden. |
| **A04 Tests** | teilweise | Text-Forced weiter belegt (forced1/mixed/multi, v3.48 Regression). Stapel-Dialog belegt (v3.47). **Echte PGS-Daten nicht beschaffbar**: kein PGS-Encoder in ffmpeg, keine PGS-Quelle in `<Netzwerkfreigabe>` (0 Dateien), kein VobSub/Sup-Material. Der Dialogpfad wurde mit temporärem Testhaken geprüft; der Spurauswahl-Dialog-Test im Skript öffnete den Dialog nicht (Testaufbau), der Code-Pfad ist zentral. Kodi nicht geprüft. |
| **A05 Doku** | erledigt | RFC-Korrektur: RFC 9559 ist **Matroska** (nicht ISOBMFF); MP4-Disposition nach ISO/IEC 14496-12 und FFmpeg-Muxing. README DE/EN/RU und AGENT_STATUS aktualisiert. |

## Offene praktische Prüfungen
- Echte PGS-Spur mit Forced-Flag und PGS mit einzelnen Forced-Einblendungen (Material fehlt).
- Wiedergabe in Kodi (keine Testumgebung).
