# mkv2mp4 — Arbeitscheckliste FIX-035 (Forced Subtitles abschließend schützen)

Ausgangscommit `4f35e5cf521fda82347251d34679478ce34b7d61` · Version 3.49 · 2026-12-04

## A01 — Auslösebedingungen

| Punkt | Status | Umsetzung / Nachweis |
|---|---|---|
| `ForcedBild`/`ForcedPruefen` korrigiert | erledigt | `ForcedBild` wird jetzt für **jede** inkompatible bildbasierte Untertitelspur gesetzt, nicht mehr nur bei `disposition:forced`. |
| Nicht integrierbar / Verdacht / unklar | erledigt | Der Dialog nennt je Spur den Nachweisstatus: „erzwungen (Track-Flag)“, „Verdacht laut Spurtitel“ oder „Forced-Status nicht abschliessend pruefbar“. |
| Abgewählte Forced-Spuren | erledigt | `ForcedPruefen` sammelt kompatible, aber abgewählte Forced-/Verdachts-Spuren, dokumentiert sie im Protokoll und setzt den Hinweis (keine erneute Frage, da die Entscheidung im Spurdialog bereits gefallen ist). |
| Warnmeldungen nach Nachweisstatus | erledigt | `Texte.ForcedBildFrage(details)` enthält die konkreten Spuren und den Status; praktisch geprüft (siehe A05). |

## A02 — Freigabe je Verarbeitungslauf

| Punkt | Status | Umsetzung / Nachweis |
|---|---|---|
| Reset bei jedem neuen Lauf | erledigt | `Starten` setzt `_forcedFreigabe = null`; der Direktstart über `SpurenWaehlen` (`!_laeuft`) setzt sie ebenfalls zurück. |
| Geltungsbereich | erledigt | Eine Entscheidung gilt für **einen** Verarbeitungslauf und alle darin betroffenen Dateien. |
| Keine Übernahme früherer Entscheidungen | erledigt | Praktisch belegt: Nach „Nein“ im Stapelstart fragt der zweite Start erneut; nach „Nein“ im Stapelstart fragt der Spurauswahl-Direktstart erneut. |
| Zentrale Prüfung für alle Startwege | erledigt | `ForcedPruefen` wird ausschließlich in `StarteNaechsten` aufgerufen. `Starten`, `SpurenWaehlen` und `HinzugefuegtUebernehmen` münden alle dort. |
| Abschluss während offener Abfrage | erledigt (neu gefunden) | `_forcedFrageOffen` verhindert, dass `Abschluss()` während der modalen Abfrage Lauf-Ende und Protokoll schreibt (vorher gingen Warnhinweise und die Zählung „übersprungen“ verloren). |

## A03 — Warnhinweise und Protokoll

| Punkt | Status | Umsetzung / Nachweis |
|---|---|---|
| Hinweis nicht überschrieben | erledigt | `HinweisAuswahl` hängt `Job.ForcedWarnung` an, statt `j.Hinweis` zu ersetzen. |
| Bewusst ausgelassene Forced im LOG | erledigt | Beim Fertig-Eintrag: `Forced-Untertitel nicht uebernommen: <Datei>: <Spuren>`; beim Überspringen: `Uebersprungen (Forced-Untertitel nicht in MP4 moeglich): ...`. |
| Übersprungene Dateien nicht als Erfolg | erledigt | Status bleibt „Bereit“; Abschluss zählt sie separat („N Datei(en) uebersprungen (Forced-Untertitel)“), Fertig-Zähler bleibt unverändert. |
| Warnung bis Abschluss | erledigt | Praktisch: Fertig-Zeile enthält den Forced-Hinweis; Protokoll enthält zusätzlich die ausgelassenen Spuren. |

## A04 — Technische Forced-Erkennung in PGS/VobSub

| Punkt | Status | Ergebnis |
|---|---|---|
| Quellen geprüft | erledigt | `pgssubdec.c` (FFmpeg trunk, Doxygen): Das Forced-Flag ist Bit `0x40` im Composition-Flag je Objekt (`parse_presentation_segment`, `display_end_segment`). `forced_subs_only` unterdrückt nur das Kopieren der Palette für nicht-forced-Objekte (Zeile 554); `got_sub_ptr` bleibt 1, es werden weiterhin Subtitle-Objekte ausgegeben. |
| `dvdsubdec` | erledigt (Optionsprüfung) | `ffmpeg -h decoder=dvdsub` belegt dieselbe Option `forced_subs_only`; die vollständige Quellanalyse wurde nicht wiederholt. |
| Auswertung im bestehenden Prüfablauf | **nicht umgesetzt** | Eine zuverlässige Zählung erfordert das Dekodieren jedes Untertitelpakets (eigener Decoder-Durchlauf); über `ffprobe`/`ffmpeg`-CLI ist das forced-Flag nicht auslesbar, und `forced_subs_only` filtert die Frame-Ausgabe nicht. Ein vollständiger zusätzlicher Durchlauf wäre bei Netzwerkdateien unverhältnismäßig. |
| Konsequenz | erledigt | Konservative Sicherheitsabfrage bleibt: Jede bildbasierte, nicht MP4-fähige Untertitelspur – mit oder ohne Track-Flag – löst die Abfrage aus und wird als „nicht abschliessend prüfbar“ gekennzeichnet, wenn kein Flag vorliegt. |

**Primärquellen:**
- <https://ffmpeg.org/doxygen/trunk/pgssubdec_8c_source.html> (Zeilen 554, 568, 691)
- <https://ffmpeg.org/doxygen/trunk/dvdsubdec_8c_source.html> (Decoder-Option, nicht im Detail geprüft)
- `ffmpeg -h decoder=pgssub` / `-h decoder=dvdsub` (lokale ffmpeg-9.1-Installation)

## A05 — Praktische Prüfungen

Echte PGS-Testdaten wurden synthetisch erzeugt (kein Fremdmaterial): `sup`-Datei mit PCS/PDS/ODS/WDS/END, 640×360, eine normale Einblendung bei 5 s und eine erzwungene (`composition_flag 0x40`) bei 10 s; daraus zwei MKV-Varianten (Track-Flag 0 und 1) mit Video/Audio. Kein OCR, keine Neukodierung.

| Prüfung | Ergebnis |
|---|---|
| Textbasierte Forced-Spur | `forced1.mkv` → MP4: `mov_text`, `forced=1`, `default=1`, `deu`; Text „Deutsch erzwungen“, 00:00:01–00:00:03. |
| Bildbasiert **mit** Track-Flag | Abfrage „erzwungen (Track-Flag)“; „Nein“ → keine MP4, Status „1 Datei(en) uebersprungen (Forced-Untertitel)“. |
| Bildbasiert **ohne** Track-Flag (einzelne Forced-Einblendung) | Abfrage „Forced-Status nicht abschliessend pruefbar“; „Nein“ → keine MP4; „Ja“ → MP4 ohne diese Spur, Warnhinweis im Fertig-Eintrag. |
| Frühere Freigabe gilt nicht für neuen Lauf | Stapelstart „Nein“, danach zweiter Start → Abfrage erneut; Stapelstart „Nein“, danach Spurauswahl-Direktstart → Abfrage erneut (Reset). |
| Nachträgliches Hinzufügen | Datei während pausiertem Lauf über den Datei-Dialog hinzugefügt; beim Fortsetzen Abfrage, „Nein“ → Datei übersprungen, 20 andere fertig; Protokoll: „20 von 21 Datei(en) fertig, 1 uebersprungen (Forced-Untertitel)“. |
| Warnhinweis bis Abschluss | Fertig-Zeile enthält den Forced-Hinweis; zusätzliche Warnzeile mit der betroffenen Spur. |
| Regression ohne Untertitel | MP4 ohne Untertitelspur, Status Fertig. |

## Abschlusscheckliste

- [x] Alle drei nachgewiesenen Programmierfehler behoben (A01-Auslöser, A02-Reset, A03-Hinweis/Log).
- [x] Zusätzlicher Fehler behoben: Abschluss während offener Abfrage (`_forcedFrageOffen`).
- [x] Endgültiger Quellcode kontrolliert (keine Testhaken, `SELFTEST`-Reste = 0).
- [x] Gezielte Regressionstests durchgeführt (Text-Forced, PGS mit/ohne Flag, Spurauswahl, Nachzügler, ohne UT).
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Duplikations-Audit: `jscpd` meldet **0 Klone**.
- [x] Version 3.49 gebaut, `1Ausgabe\mkv2mp4_v3.49.exe`.
- [x] Commit `c399c1c0b1ecda91b26e2bd77e38642b272ac740` und Push auf `main`; HEAD = origin/main.

## Verbleibende Einschränkungen

- PGS/VobSub: einzelne Forced-Einblendungen ohne Track-Flag werden **nicht** automatisch erkannt; sie lösen die konservative Abfrage aus. Das ist beabsichtigt und dokumentiert.
- Kodi-Wiedergabe wurde nicht geprüft (keine Testumgebung).
- Die PGS-Testdateien sind synthetisch (Segmentaufbau nach `sup`-Format) und nicht im Repository; die Erzeugung ist oben beschrieben.
