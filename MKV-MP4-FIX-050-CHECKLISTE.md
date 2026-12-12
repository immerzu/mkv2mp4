# MKV-MP4-FIX-050 — Tonspurauswahl und Overlay-Hinweis

**Stand:** 2026-12-12 · **Version:** 3.64 · **Build:** `1Ausgabe\mkv2mp4_v3.64.exe`
(782.336 B, SHA-256 `5A2D7F1D0028CA14376FBE40DBD8E0C2482594B67B6DDA5EF550483830BF469C`)

## A01 — Overlay bei fehlender Dateiauswahl

- [x] Ursache verifiziert: `SpurenWaehlen` zeigte bei nicht markierter Datei nur die Laufschrift;
  die Datei war eingelesen, aber nicht selektiert.
- [x] Overlay-Tipp direkt am Button `BtnSpuren`
  („Bitte wählen Sie zuerst eine Videodatei aus.“ / „Please select a video file first.“).
- [x] Position unmittelbar unter dem Button (Popup, zentriert).
- [x] Ausblenden bei der nächsten Mausbewegung (`PreviewMouseMove`).
- [x] Kein Dialog, kein OK, keine Modalität, keine zusätzliche Schließen-Aktion.
- [x] Erneuter Klick zeigt den Hinweis erneut.
- [x] Vorhandene Overlay-Technik wiederverwendet (`NeuesOverlay`, `ZeigeOverlay`).
- [x] Englische Übersetzung vorhanden und geprüft.
- [x] Markierte Videodatei öffnet den Spurdialog unverändert zuverlässig.

## A02 — Buttonbeschriftung

- [x] Deutsch exakt: **Tonspuren hinzufügen/ auswählen**.
- [x] Englisch: **Add/ select audio tracks**.
- [x] Kompakt in der Werkzeugleiste, Breite 260.
- [x] Text vollständig sichtbar bei 820 und 760 logischer Breite (Screenshots).
- [x] Bestehender Button-Stil (`XamlStil.Btn`) unverändert.
- [x] Skalierung: bei 175 % und 760 logisch geprüft; 100 % hat dieselbe logische Breite.

## A03 — Funktionalität erhalten

- [x] Interne Tonspuren auswählen/abwählen.
- [x] Externe Audiodateien hinzufügen/entfernen.
- [x] Sprache, Titel, Standard und Zeitversatz bearbeiten.
- [x] OK bestätigt nur die Auswahl; Start bleibt separat.
- [x] Quellenschutz, Überschreibschutz und Warteschlange unverändert.

## A04 — Praktische Prüfung

| Test | Ergebnis |
|---|---|
| Keine Datei eingelesen → Overlay | OK |
| Datei eingelesen, nicht markiert → Overlay | OK |
| Mausbewegung → Overlay sofort weg | OK |
| Erneuter Klick → Overlay wieder da | OK |
| Datei markiert → Spurdialog | OK |
| Externe Spur `ext.mka` hinzufügen und konvertieren | OK, `handler_name` `ExtTitel`, Sprache fra |
| Mehrfaches Abbrechen/Öffnen | OK |
| Buttonbeschriftung 820/760 | vollständig sichtbar |
| Übrige Bedienung | unverändert |

**Screenshots:**
- `F:\001_Coding_Projekte\mkv2mp4\1Ausgabe\FIX-050-Button.png`
- `F:\001_Coding_Projekte\mkv2mp4\1Ausgabe\FIX-050-Overlay.png`
- `F:\001_Coding_Projekte\mkv2mp4\1Ausgabe\FIX-050-Button-760.png`

## A05 — Abschluss

- [x] Gezielte Regressionstests durchgeführt.
- [x] Screenshots vorgelegt.
- [x] Duplikations-Audit: Produktivcode 0 Klone; Gesamtrepo 5 Klone ausschließlich
  `legacy/` ↔ `src/` (41 Zeilen).
- [x] Dokumentation und AGENT_STATUS.md aktualisiert.
- [x] Version 3.64 mit dem abgesicherten Buildskript lokal gebaut.
- [x] Nummerierte EXE in `1Ausgabe\` abgelegt.
- [x] Sämtliche vorhandenen EXEs SHA-256-identisch erhalten (3.54–3.63; 3.60/3.61 nicht neu
  gebaut).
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
| v3.60 | 769.024 | `7E2CEA06…0F68D2` (unverändert) |
| v3.61 | 775.680 | `1CA10A2F…67B90` (unverändert) |
| v3.62 | 780.288 | `DB8BF53F…4C94C6` |
| v3.63 | 781.312 | `7D394FF6…44B99E` |
| **v3.64** | **782.336** | **`5A2D7F1D0028CA14376FBE40DBD8E0C2482594B67B6DDA5EF550483830BF469C`** |

## Verbleibende Einschränkungen

- Die Windows-Skalierung wurde nicht systemweit umgeschaltet (keine Änderung der Nutzereinstellung).
  Geprüft wurden 175 % sowie 760 und 820 logische Breite; die logische Textbreite ist bei 100 %
  identisch.
- Der Overlay-Hinweis verschwindet erst nach einer echten Mausbewegung; ohne Bewegung bleibt er
  sichtbar (kein Timeout).
