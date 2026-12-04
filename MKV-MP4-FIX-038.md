# mkv2mp4 — Bericht FIX-038 (Task- und Überschreibsicherheit)

Datum: 2026-12-04 · Version 3.52 · Ausgangscommit `e520cb1cd9f31640101de35bbdf686bc3581fc59`

## A01 — Abbruch und Task-Isolation

**Ursache:** `Arbeite` führte vor der ersten Gültigkeitsprüfung bereits `SpurDauer`/`DauerErmitteln`
aus und schrieb `j.Dauer` – ein nach Abbruch/Neustart verspätet startender Task konnte damit
gemeinsame Job-Daten des neuen Laufs verändern und ffprobe starten. Zusätzlich wurden Prozesse in
`StarteFfmpeg`/`ExtrahiereUntertitel` **außerhalb** des `_prozessLock` gestartet und erst danach
registriert; `Abbrechen` konnte in diesem Fenster zuschlagen und den Prozess nicht erfassen.

**Korrekturen:**
- `Arbeite` (Z. 2435) prüft `_abbrechen || lauf != _laufId` **vor** der ersten Analyse und vor jeder
  Änderung gemeinsamer Job-Daten. Die Prüfung wurde nach dem verzögerten Start (Testhaken)
  wiederholt.
- `StarteFfmpeg` (Z. 3342) und `ExtrahiereUntertitel` (Z. 2694): Prüfung, `Process.Start` und
  `_prozesse.Add` liegen im selben `_prozessLock`, das `Abbrechen` beim Beenden hält. Entweder ist
  der Prozess registriert und wird beendet, oder er startet nach dem Abbruch nicht.
- Task-eigene Temp wird weiterhin im `finally` gelöscht; `OnClosing`/`Abbrechen` bleibt unverändert.

**Nachweis (verzögerter Task-Start):** Testbuild `/define:AUDIT_DELAY` (3 s Verzögerung am Anfang
von `Arbeite`), `basis.mkv`: Start, Abbruch nach 200 ms, Neustart nach 500 ms. Ergebnis: genau ein
„Konvertierung gestartet“ (neuer Lauf), MP4 erzeugt, 0 Temp-Reste, 0 Fehler. Der alte Task startet
weder Analyse noch Prozess.

## A02 — Überschreibfreigabe

**Ursache:** Die Dateimerkmale wurden **nach** der Benutzerabfrage gelesen. Wurde die Zieldatei
während der Abfrage verändert, wurden die neuen Merkmale als Freigabe gespeichert. Zusätzlich wurde
die Freigabe für jedes Ziel mit vorhandener MP4 gesetzt, auch für Dateien, die erst während der
Abfrage entstanden und nie Gegenstand der Frage waren.

**Korrekturen:**
- Merkmale (Größe/mtime) werden in der `vorhanden`-Sammlung **vor** dem Dialog erfasst (Z. 2209).
- `HashSet<Job> abgefragt` (Z. 2276) begrenzt die Freigabe auf die konkreten Zieldateien der Abfrage.
- Nach der Abfrage: nicht abgefragt → Warnung + Job wird nicht gestartet (Z. 2302); Merkmale
  abweichend → Warnung + Job wird nicht gestartet (Z. 2317). `Bereitstellen` (Z. 2863) prüft
  dieselben, vor der Abfrage erfassten Merkmale erneut.
- Fehler-Jobs mit vorhandener MP4 bleiben in der Sammlung (FIX-037); der Schutz vor mangelhaften
  MP4-Ausgaben bleibt.

**Nachweise:**
1. **Neu entstandene MP4:** ovB.mp4 während der offenen Abfrage erzeugt, danach „Ja“: ovB.mp4
   **SHA-256 unverändert**, kein Start, 0 Temp.
2. **Veränderte Zieldatei:** ovA.mp4 während der offenen Abfrage überschrieben, danach „Ja“:
   ovA.mp4 **SHA-256 unverändert**, kein Start.
3. **Reguläres Überschreiben:** ovA.mp4 unverändert, „Ja“: MP4 ersetzt (7,27 MB, neuer Hash),
   Status Fertig.

## Regression und Build

| | |
|---|---|
| Regression | Multi-Spur/Kapitel/Forced ohne Codec-Warnung; beschädigte Quelle mit Prüfwarnung; Forced-SRT `forced=1`; 12er-Stapel 12×1 Start, 0 Fehler |
| Build | `build.ps1`, 3.52.0.0; ältere EXEs 3.46–3.51 unverändert |
| EXE | `1Ausgabe\mkv2mp4_v3.52.exe` · 734.208 B |
| SHA-256 | `3837611F6CD72F6E4963EB97AA654CF77D081F45BCDAF5A20FAC82DCF1A05D64` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: **0 Klone** |

## Verbleibende Einschränkungen

- Der A01-Nachweis nutzt den Testhaken `AUDIT_DELAY` (nur Testbuild); der Release-Code enthält die
  Prüfung ohne Verzögerung.
- Kodi-Wiedergabe und Netzwerkdateien bleiben offene praktische Prüfungen.
- Keine Änderung an Oberfläche, Abhängigkeiten oder Kodierung.
