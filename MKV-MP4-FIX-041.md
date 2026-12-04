# mkv2mp4 — Bericht FIX-041 (LaufKontext korrekt abschließen)

Datum: 2026-12-04 · Version 3.55 · Ausgangscommit `946b8c72ba80fada87bac30de8d3edebcc84123d`

## A01 — Task-Registrierung

**Ursache:** `TaskAnmelden` lag im Task selbst, nach der ersten Prüfung. Ein zwischen `Task.Run`
und dem tatsächlichen Task-Start abgebrochener Lauf sah 0 offene Tasks; `WartenAufEnde` meldete
„fertig“, obwohl ein Task noch starten konnte.

**Korrektur:**
- `StarteNaechsten` registriert den Task **vor** `Task.Run` (Z. 2529); bei einem Übergabefehler wird
  sofort abgemeldet (Z. 2536).
- `Arbeite` (Z. 2557) umschließt auch die frühe Prüfung mit `try/finally`; die Abmeldung erfolgt im
  `finally` (Z. 2772) genau einmal.
- Der Kontext zählt den Task bereits vor dem Start; `Abbrechen` wartet auf ihn.

**Nachweis:** Testbuild `AUDIT_DELAY_PRE` (3 s vor der Analyse): Start, Abbruch nach 500 ms,
Status nach 1 s „Abbruch läuft“, Start-Klick ohne Wirkung, nach 5 s „Bereit“, danach Fertig, MP4,
0 Temp.

## A02 — Reihenfolge der Bereinigung

**Ursache:** `TaskAbmelden` stand im `finally` **vor** `TempLoeschen`; der Lauf galt als bereinigt,
bevor die Temp gelöscht war. Zusätzlich löschte `Abbrechen` Temp-Dateien im UI-Thread.

**Korrektur:**
- `finally` (Z. 2619/2772): erst `TempLoeschen(temp)`, dann `Dispatcher.BeginInvoke` für die
  UI-Zähler, zuletzt `TaskAbmelden`.
- Die Temp-Löschung im `Abbrechen`-UI-Pfad entfällt; die Tasks bereinigen ihre eigene Temp.
- `TempLoeschen` protokolliert Fehler mit Pfad und Meldung.

**Nachweis:** Testbuild `AUDIT_DELAY` (Temp-Datei + 20 s Verzögerung): Start-Klick während der
Bereinigung löste keinen neuen Lauf aus; Status blieb „Abbruch läuft“/„Bereinigung läuft“; danach
Fertig, 0 Temp.

## A03 — Abbruchabschluss und Programmende

**Ursache:** `WartenAufEnde(15000)` lieferte nach Ablauf `fertig=false`, `AbbruchAbschliessen`
setzte dennoch `_laeuft=false` und gab Neustart/Programmende frei. Mehrfaches Abbrechen konnte
mehrere Wartevorgänge starten; `Abschluss` konnte während eines Abbruchs die UI zurücksetzen.

**Korrektur:**
- `AbbruchWarten` (Z. 4495): 5-s-Intervalle, `IstBeendet`-Prüfung, Status
  `Texte.BereinigungLaeuft`, erneutes Warten. Kein Erfolgs-Limit.
- `AbbruchAbschliessen` (Z. 4514) setzt die UI nur bei beendetem Kontext zurück; `Close()` erst
  dort (`_schliessenNachAbbruch`).
- `_abbruchLaeuft` (Guard in `Abbrechen`, Z. 4456) verhindert konkurrierende Abschlussvorgänge.
- `Abschluss` (Z. 4568) kehrt während eines Abbruchs zurück; `OnClosing` (Z. 4757) wartet.
- Warten im Hintergrund-Task; `BeginInvoke` statt blockierendem `Invoke`; keine Datei-I/O im
  UI-Thread.

**Nachweise:**
- Mehrfaches Abbrechen (3 Klicks) während der Bereinigung: ein Abschluss, 0 Temp.
- Programmende (WM_CLOSE) während der Bereinigung: Prozess endet, 0 Temp.
- Regulärer Stapel: 12×1 Start, 12 MP4, 0 Fehler.
- Geschützte Dateien: `gross.mp4` SHA-256-identisch, `komplett.deu.srt` unverändert.

## Regression und Build

| | |
|---|---|
| Regression | Multi-Spur/Kapitel/Forced ohne Codec-Warnung; beschädigte Quelle mit Prüfwarnung; Forced-SRT `forced=1`; 12er-Stapel 12×1 |
| Build | `build.ps1`, 3.55.0.0; ältere EXEs 3.46–3.54 unverändert |
| EXE | `1Ausgabe\mkv2mp4_v3.55.exe` · 737.280 B |
| SHA-256 | `84CAE161544734A2F68BDD267BECC7B0E43ECCCE9304AAC0E577E00C600909C1` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: **0 Klone** |

## Verbleibende Einschränkungen

- Die künstliche 20-s-Temp-Verzögerung im Testbuild war im Programmende-Test nicht durchgängig als
  Fenster wirksam; der Prozess endete erst nach der tatsächlich abgeschlossenen Bereinigung
  (0 Temp). Ein belastbarer Nachweis der alten 15-s-Grenze liegt daher nicht vor — der Code
  verwendet diese Grenze nicht mehr.
- Testhaken (`AUDIT_DELAY`, `AUDIT_DELAY_PRE`) nur im Testbuild; Release ohne Verzögerung.
- Kodi-Wiedergabe und Netzwerkdateien bleiben offene praktische Prüfungen.
