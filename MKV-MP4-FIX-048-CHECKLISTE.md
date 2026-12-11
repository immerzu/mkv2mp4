# MKV-MP4-FIX-048 — Quellenschutz und sichere Buildablage

**Stand:** 2026-12-11 · **Version:** 3.62 · **Build:** `1Ausgabe\mkv2mp4_v3.62.exe`
(780.288 B, SHA-256 `DB8BF53F38DE0A930A86F86599DB52E712CB8C1641F7040F8BB6E8CFE74C94C6`)

## A01 — Dynamischen Quellenschutz vervollständigen

- [x] Registrierung neuer Quellen und Bereitstellung von Zieldateien sind serialisiert:
  `LaufKontext.BereitstellenGeschuetzt` prüft Quellen/Reservierungen und führt den Rename im selben
  kritischen Abschnitt aus (`src/WpfMain.cs:1299`).
- [x] Während laufender Verarbeitung hinzugefügte Quellen können nicht durch einen aktiven Job
  ersetzt werden: aktive Ziele werden über `ZielAnmelden/ZielAbmelden` (1245/1257) geführt;
  `Reserviere` (1203) weist sie ab.
- [x] Zeitspanne Auswahl → Analyse → Bestätigung: Reservierung ab der Dateiauswahl
  (`AudiodateienHinzufuegen`, 5950), Freigabe bei Abbruch/Entfernen, Übernahme bei OK
  (`ReservierungFreigeben` 1217, `ReservierungUebernehmen` 1230).
- [x] Konflikt mit aktiven Zieldateien: Aufnahme wird verweigert („Diese Datei ist gerade
  Zieldatei eines laufenden Jobs …“).
- [x] Nachträglich hinzugefügte Jobs: `QuellkonfliktSetzen` (2710) prüft Reservierungen und aktive
  Ziele; `StarteNaechsten` blockiert entsprechende Ziele zusätzlich.
- [x] Dateiidentität/Hardlink/Überschreibschutz unverändert (`DateiIdentitaet`, `PfadGleich`,
  `Bereitstellen`).
- [x] Keine langen Sperren: nur Identitäts-/Rename-Operationen unter dem Lock; Remux, ffprobe und
  Dispatcher-Arbeit laufen außerhalb.

**Praktischer Nachweis (laufender Remux):**
- `big2.mkv` (10,2 GB) → `big2.mp4` (Audio-Datei als Ziel, `-ueberschreiben`, 1 parallel).
- Während des Remux im B-Dialog `big2.mp4` als externe Quelle gewählt.
- Ergebnis: eine Zeile, Meldung „Diese Datei ist gerade Zieldatei eines laufenden Jobs und kann
  nicht als Audioquelle hinzugefügt werden“; keine Quelle übernommen.
- A danach abgebrochen: `big2.mp4` SHA-256 vor/nach **identisch**
  (`FF31A4F95BECA325E9BFEAB4DFE74746C57F8A8C653C3CD751B45A0A341B95BF`), keine `*.mkv2mp4-part`.
- Im selben Dialog wurde eine sichere Quelle (`safe.mka`) akzeptiert (2 Zeilen).

## A02 — Buildskript dauerhaft absichern

- [x] Prüfung vor sämtlichen Buildänderungen: `build.ps1` prüft `dist` und `1Ausgabe` auf die
  vorgesehene Version, bevor Quellcode/VersionInfo/Verzeichnisse angefasst werden.
- [x] Vorhandene nummerierte EXEs werden nicht überschrieben.
- [x] Versionskollision bricht verständlich ab (Pfad + Hinweis).
- [x] Testbuilds getrennt: `-Test` → `dist\test\mkv2mp4_v<version>_test.exe`, nie `1Ausgabe`.
- [x] Konsistenz: `-Version` muss `version.txt` entsprechen; EXE-Dateiname und Assembly-Version
  werden nach dem Build geprüft.
- [x] Fehlgeschlagene Builds: Kompilierung in temporäre Datei, atomarer Move erst nach Erfolg;
  vorhandene EXEs bleiben unberührt.
- [x] Buildregeln in `AGENTS.md` und README DE/EN/RU dokumentiert.

**Nachweise:**
1. Build mit vorhandener Version 3.61: Abbruch, `1Ausgabe`-Hashes unverändert.
2. Build mit vorhandener Version 3.62: Abbruch, `1Ausgabe`-Hashes unverändert.
3. `-Version 3.61` bei `version.txt` 3.62: Abbruch wegen Inkonsistenz, keine Änderung.
4. Testbuild 3.62: `dist\test\mkv2mp4_v3.62_test.exe`, `1Ausgabe` unverändert.
5. Release-Build 3.62: erfolgreich, 780.288 B; 3.54–3.61 SHA-256-identisch.
6. Früherer fehlgeschlagener Kompilierlauf (vor 3.62): keine Änderung an vorhandenen EXEs.

## A03 — Abschluss

- [x] Beide Ursachen beseitigt.
- [x] Gezielte Regressionstests: reale Kopien `base.mkv` + `a1.mkv` → `base.mp4` (5360,023 s,
  Video-/Audio-MD5 identisch, kein Autostart); `titles.mp4` mit drei unterschiedlichen
  `handler_name`-Bezeichnungen; A03-Dialog/Warteschlange aus v3.61 unverändert.
- [x] Externe Tonspuren weiterhin verlustfrei.
- [x] Duplikations-Audit: Produktivcode 0 Klone.
- [x] README DE/EN/RU, RELEASE_NOTES.md, AGENT_STATUS.md, AGENTS.md aktualisiert.
- [x] Version 3.62 lokal gebaut.
- [x] Ältere EXEs nachweislich unverändert.
- [x] Nummerierte EXE in `1Ausgabe\` abgelegt.
- [x] Commit und kostenfreier Push auf `main`.
- [x] HEAD = origin/main.

## EXE-Bestand

| EXE | Größe | SHA-256 |
|---|---|---|
| v3.54 | 737.280 | `F0E53105…DB1FDF9` |
| v3.55 | 737.280 | `84CAE161…00909C1` |
| v3.56 | 737.792 | `5FA6F579…60AD97` |
| v3.57 | 738.304 | `60037BA8…F1936C` |
| v3.58 | 738.816 | `80AF826B…0483E3C` |
| v3.59 | 739.328 | `3DD7D354…5CB5EE` |
| v3.60 | 769.024 | `7E2CEA06…0F68D2` (nicht neu gebaut) |
| v3.61 | 775.680 | `1CA10A2F…67B90` |
| **v3.62** | **780.288** | **`DB8BF53F38DE0A930A86F86599DB52E712CB8C1641F7040F8BB6E8CFE74C94C6`** |

## Verbleibende Einschränkungen

- Der atomare Schutz deckt Auswahl/Reservierung und Bereitstellung ab. Wird eine Datei erst
  **nach** ihrer Ersetzung ausgewählt, ist sie bereits eine andere Datei; das ist kein
  Überschreiben einer Quelle mehr.
- Die Reservierung schützt für die Dauer des Laufs; nach dem Lauf gilt wieder die normale
  Dateiidentitätsprüfung beim Start.
- MP4-`handler_name` wird nicht von jedem Player sichtbar angezeigt.
