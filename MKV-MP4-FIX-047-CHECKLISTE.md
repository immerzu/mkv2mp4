# MKV-MP4-FIX-047 — Absicherung externer Audiospuren

**Stand:** 2026-12-11 · **Version:** 3.61 · **Build:** `1Ausgabe\mkv2mp4_v3.61.exe`
(775.680 B, SHA-256 `1CA10A2FB3D929866A73801F8A27771B4937F7EBA2A46F41F6D4577459E67B90`)

## A01 — Quellenschutz

- [x] Externe Audioquelle kann nicht gleichzeitig Zieldatei desselben Jobs sein. Beim Hinzufügen
  und beim Bestätigen geprüft (`AudiodateienHinzufuegen`, `Fortfahren`).
- [x] Kollisionen zwischen Zielen und Quellen **verschiedener Jobs** werden vor jedem Start geprüft
  (`QuellkonfliktePruefen`, `ZielKonflikt`); zusätzlich schützt `LaufKontext` alle Quellen während
  des Laufs (`Bereitstellen`).
- [x] Identische Dateien trotz anderer Schreibweise: Windows-Dateiidentität über
  Datenträger-Seriennummer und Dateiindex (`Helfer.DateiIdentitaet`, `PfadGleich`) — erkennt
  Groß-/Kleinschreibung, Hardlinks und Symlinks.
- [x] Überschreibfreigabe hebt den Schutz nicht auf: `Bereitstellen` prüft den Quellenschutz vor
  jeder Freigabe-/Ersetzungslogik.
- [x] Konflikte werden verständlich gemeldet: Job-Status „Fehler“, Statuszeile, Tooltip, Protokoll
  („Zieldatei ist gleichzeitig Quelldatei: …“).

**Nachweise:**
- Gleicher Job, Hardlink `film_link.mp4` → Ziel `film.mp4`: Hinzufügen abgewiesen, 1 Zeile,
  `film.mp4` SHA-256 unverändert.
- Job A (`a.mkv` → `a.mp4`) und Job B mit externer Quelle `a.mp4`: A wird nicht gestartet,
  B erzeugt `b.mp4`, `a.mp4` SHA-256 unverändert; mit `-ueberschreiben` identisch.
- Derselbe Fall mit Hardlink `a_link.mp4` auf `a.mp4`: A wird über die Dateiidentität erkannt und
  nicht gestartet; `a.mp4` unverändert.
- Protokoll: `Quellenschutz: a.mkv: Zieldatei ist gleichzeitig Quelldatei: a.mp4 (Quelle: b.mkv
  (a.mp4)). Die Datei wird nicht überschrieben.`

## A02 — Spurbezeichnungen

- [x] MP4-Spurbezeichnungen werden als FFmpeg-`handler_name` gespeichert (`Metadaten`).
- [x] Vorhandene `title`-Tags und MP4-`handler_name` werden gelesen (`SpurTitel`, `HandlerName`);
  bearbeitete Titel werden übernommen; generische Werte (VideoHandler/SoundHandler/...) werden
  nicht als Benutzertitel angezeigt.
- [x] ffprobe-Nachweis mit mehreren unterschiedlichen Bezeichnungen (siehe unten).
- [x] Dokumentation korrigiert: README DE/EN/RU und RELEASE_NOTES unterscheiden jetzt zwischen
  gespeicherter `handler_name`-Bezeichnung und der Anzeige durch Wiedergabeprogramme.

**Nachweis (`titles.mp4`):**
```
index=0 video  handler_name=VideoHandler
index=1 audio  language=deu handler_name=KommentarDE
index=2 audio  language=eng handler_name=KommentarEN
index=3 audio  language=fra handler_name=ExtTitelNeu  (extern bearbeitet)
```
Zusätzlich MP4-Quelle `h.m4a` mit `handler_name=HandlerX`: im Dialog als „Audio 1 (HandlerX)“
angezeigt, im Ziel als `handler_name=HandlerX` gespeichert.

## A03 — Spurdialog und Warteschlange

- [x] Ein Job wird während seiner Spurbearbeitung nicht gestartet: Er wird vor dem Dialog aus der
  Warteschlange genommen (`WarteschlangeEntfernen`) und nach OK/Abbrechen wieder eingereiht.
- [x] Aktive/Prüfungs-Jobs sind nicht bearbeitbar (bestehende Sperre, erneut geprüft).
- [x] OK und Abbrechen funktionieren; Abbrechen verwirft nur unbestätigte Änderungen.
- [x] Kein automatischer Konvertierungsstart durch OK bei inaktivem Programm.
- [x] Warteschlange, Pause und Abschluss unverändert; keine Doppelverarbeitung.

**Nachweis:**
- Zwei Jobs, 1 parallel: A (1,5 GB) läuft, B-Dialog offen. A wird fertig; B bleibt „Wartet“,
  `b.mp4` entsteht nicht, „Aktiv: 0/1“. Nach OK (Lauf inzwischen beendet) kein Autostart;
  „Start“ konvertiert B. Kein Job verloren.
- Aktive Datei: Klick auf „Spuren auswählen“ öffnet keinen Dialog (Status „wird bereits
  verarbeitet“); A03-Lauf bei 62 %.
- Abbruch im Dialog: erneutes Öffnen zeigt nur die ursprüngliche Auswahl.
- Frischer Job ohne Ziel: OK erzeugt keine MP4 und keinen ffmpeg-Prozess.

## A04 — Abschlussprüfung

- [x] Drei Befunde behoben (A01–A03).
- [x] Gezielte praktische Regressionstests.
- [x] Zusammenführung mehrerer Tonspuren weiterhin verlustfrei.
- [x] Zeitversatz, Sprache, Standardtonspur, Kapitel und Forced-Untertitel funktionsfähig.
- [x] Originaldateien unverändert (SHA-256).
- [x] Duplikations-Audit: Produktivcode 0 Klone.
- [x] README DE/EN/RU, RELEASE_NOTES.md und AGENT_STATUS.md aktualisiert.
- [x] Version 3.61 lokal gebaut.
- [x] Nummerierte EXE in `1Ausgabe\` abgelegt.
- [x] SHA-256 der vorhandenen EXEs vor/nach verglichen (siehe Hinweis unten).
- [x] Änderungen committet und auf `main` gepusht.
- [x] HEAD = origin/main nach dem Push.

**Regression:**
- Reale Dateien (Kopien): `Affection.mkv` + `Affection_A.mkv` → `Affection.mp4`, 5360,023 s,
  Video/Audio-MD5 identisch (`cd55adec…` / `fd0e1e49…`), Sprache deu, default, kein Autostart.
- 3 interne + 1 externe Tonspur: Video- und alle Audio-MD5 identisch; `handler_name` wie oben.
- Zeitversatz +500 ms: Audio-Start 0,479 s, Container 3,508 s.
- Kapitel + Forced: 2 Kapitel erhalten, `mov_text`, `disposition:forced=1`.
- Standardspur: erste Tonspur default=1, weitere 0; Sprach-Tags deu/eng/fra erhalten.

## EXE-Bestand / Hinweis

| EXE | Größe | SHA-256 |
|---|---|---|
| v3.54 | 737.280 | `F0E53105…DB1FDF9` |
| v3.55 | 737.280 | `84CAE161…00909C1` |
| v3.56 | 737.792 | `5FA6F579…60AD97` |
| v3.57 | 738.304 | `60037BA8…F1936C` |
| v3.58 | 738.816 | `80AF826B…0483E3C` |
| v3.59 | 739.328 | `3DD7D354…5CB5EE` |
| v3.60 | 769.024 | `7E2CEA06…0F68D2` (siehe Hinweis) |
| **v3.61** | **775.680** | **`1CA10A2FB3D929866A73801F8A27771B4937F7EBA2A46F41F6D4577459E67B90`** |

**Abweichung:** Beim ersten 3.61-Build wurde `1Ausgabe\mkv2mp4_v3.60.exe` überschrieben, weil
`build.ps1` die Version aus `version.txt` verwendet. Die 3.60-EXE wurde aus dem Commit `0eb44dc`
neu gebaut (gleiche Größe 769.024 B, SHA-256 `7E2CEA06…`); der ursprüngliche Hash war
`ACA77395…`. 3.54–3.59 wurden nicht angefasst.

## Verbleibende Einschränkungen

- Der dynamische Sonderfall „eine externe Quelle wird erst während eines bereits laufenden
  Ziel-Remux hinzugefügt“ wurde nicht in Echtzeit reproduziert; der Schutz in `Bereitstellen`
  (LaufKontext) ist implementiert, die statischen und jobübergreifenden Fälle sind belegt.
- MP4-`handler_name` wird nicht von jedem Player sichtbar angezeigt; gespeichert ist er nachweislich.
- Eine einzelne Tonspur ist in MP4 technisch immer Default.
