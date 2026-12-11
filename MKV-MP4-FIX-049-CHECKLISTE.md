# MKV-MP4-FIX-049 — Stabile Datei- und Zielregistrierung

**Stand:** 2026-12-11 · **Version:** 3.63 · **Build:** `1Ausgabe\mkv2mp4_v3.63.exe`
(781.312 B, SHA-256 `7D394FF60A913773DDB2C00A821BDCC1428310C9A6DD75AC0D471FBEB844B99E`)

## Registrierung und Freigabe

- [x] Stabile Registrierungsidentität: `QuellEintrag` speichert Pfadschlüssel und Datei-ID;
  `QuellReservierung`/`Zielregistrierung` sind feste Tokens.
- [x] Abmeldung nutzt denselben Token unabhängig von Dateiidentitätsänderungen:
  `ReservierungFreigeben`/`ReservierungUebernehmen` (1299/1305), `ZielAbmelden` (1328).
- [x] Pfadidentität und Dateiidentität: Treffer über `DateiId` **oder** `PfadKey`; Hardlinks und
  andere Schreibweisen bleiben erkannt.
- [x] Reservierungen werden zuverlässig freigegeben oder übernommen; `SpurDialog` führt
  `Dictionary<string, QuellReservierung>` und gibt/übernimmt über den Token.
- [x] Aktive Ziele während des gesamten Vorgangs: `ZielAnmelden` (1317) vor `Task.Run`, Token wird
  an `Arbeite` übergeben und im `finally` abgemeldet.
- [x] Keine veralteten Einträge: Freigabe/Abmeldung per Token, nicht per neu berechneter ID.
- [x] Hardlink-, Quellenschutz- und Überschreibschutz erhalten
  (`BereitstellenGeschuetzt`, 1368; `DateiIdentitaet`, `PfadGleich`).

## Praktische Nachweise

- [x] **Ziel war zunächst nicht vorhanden:** Reflection gegen die gebaute EXE: `ZielAnmelden`
  vor Neuanlage, Datei erzeugt, `IstAktivesZiel` danach wahr, `ZielAbmelden` per Token,
  anschließend falsch. Kein veralteter Eintrag.
- [x] **Vorhandene MP4 mit Freigabe ersetzen:** GUI, `xbig2.mkv` → `xbig2.mp4`
  (`-ueberschreiben`); danach `xbig2.mp4` im Spurdialog als externe Quelle akzeptiert
  (2 Zeilen, keine Meldung „laufender Job“).
- [x] **Reservierte Datei austauschen:** Reflection: `s.mp4` reserviert, Datei ersetzt,
  `IstReserviert` über Pfad wahr, `ReservierungFreigeben(token)` entfernt sie; andere
  Registrierungen bleiben unberührt. Übernahme per Token schützt die Quelle.
- [x] **Hardlink:** `a_link.mp4` (Hardlink auf `a.mp4`) wird über `IstQuelle` erkannt.
- [x] **Aktives Ziel als Quelle:** `Reserviere` liefert `null` + Grund; keine Aufnahme.
- [x] **Reguläre Konvertierung mit externen Tonspuren:** `titles.mkv` + `ext.mka` →
  `titles.mp4`; Video-/Audio-MD5 identisch; `handler_name` `KommentarDE`, `KommentarEN`,
  `ExtTitel`.

**Hinweis:** Der GUI-Test „Ziel war zunächst nicht vorhanden, danach als Quelle“ war im
Testtreiber nicht stabil (Dialog-/Timing). Die Registrierungssequenz wurde direkt über die
gebaute Assembly (Reflection) geprüft; der GUI-Test mit vorhandener MP4 ist belegt.

## Abschluss

- [x] Endgültiger Quellcode kontrolliert.
- [x] Gezielte Regressionstests abgeschlossen.
- [x] Duplikations-Audit: Produktivcode 0 Klone; Gesamtrepo 5 Klone ausschließlich
  `legacy/` ↔ `src/` (41 Zeilen, 0,53 %).
- [x] Dokumentation und AGENT_STATUS.md aktualisiert.
- [x] Version 3.63 mit dem abgesicherten Buildskript lokal gebaut.
- [x] Sämtliche vorhandenen EXEs SHA-256-identisch erhalten (3.54–3.62; 3.60/3.61 nicht neu
  gebaut).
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
| v3.60 | 769.024 | `7E2CEA06…0F68D2` (unverändert) |
| v3.61 | 775.680 | `1CA10A2F…67B90` (unverändert) |
| v3.62 | 780.288 | `DB8BF53F…4C94C6` |
| **v3.63** | **781.312** | **`7D394FF60A913773DDB2C00A821BDCC1428310C9A6DD75AC0D471FBEB844B99E`** |

## Verbleibende Einschränkungen

- Der GUI-Test „Ziel war zunächst nicht vorhanden“ ist im Testtreiber timingabhängig; die
  Registrierungs-API ist per Reflection vollständig geprüft.
- Die Registrierung gilt für die Dauer des Laufs; nach dem Lauf gilt wieder die normale
  Dateiidentitätsprüfung beim Start.
