# mkv2mp4 — Bericht FIX-043 (Dauerprüfung: längere Zieldauer ist kein Fehler)

Datum: 2026-12-04 · Version 3.57 · Ausgangscommit `620c8c9c1ea0872a3d6cf502f9d9f3823f591396` (v3.56)

## Symptom

Nach FIX-042 wandelte Version 3.56 die gemeldete Datei um (MP4 mit Bild und Ton abspielbar), meldete
beim erneuten Lauf über eine vorhandene MP4 aber einen Fehler:

```
WARN    Ueberschreiben: 1 vorhandene MP4 - ueberschreiben bestaetigt
INFO    Umwandlung fertig: Augen der Angst.mkv (24.4 s)
WARN    Pruefung: Augen der Angst.mkv: Dauer weicht ab: 6096 ↔ 6446,666333 - MP4 bleibt erhalten (Remux war erfolgreich).
FEHLER  Fehler bei 'Augen der Angst.mkv': Pruefung: Dauer weicht ab: 6096 ↔ 6446,666333 -
        vorhandene MP4 bleibt erhalten.
FEHLER  Lauf beendet nach 25 s: 0 von 1 Datei(en) fertig, 1 Fehler
```

Ohne vorhandene Zieldatei war dieselbe Abweichung nur eine Warnung; mit vorhandener MP4 und
bestätigtem Überschreiben wurde daraus ein Fehler, und die neu erzeugte MP4 wurde verworfen.

## Ursache

- `PruefePakete` verglich Quell- und Zieldauer **symmetrisch**: `|Quelle − Ziel| > 1 s` galt als
  Abweichung.
- Die Quelle (MPEG-TS mit `.mkv`-Endung) gibt als Dauer 6096 s an; ihre tatsächliche Zeitachse ist
  wegen 92 Zeitstempelsprüngen (Audio und Video gemeinsam, Summe rund 485 s) 6446,67 s lang.
  Der Remux ist vollständig — die MP4 enthält alle Pakete (142.549 Videobilder, Dekodierproben
  ohne Fehler).
- Bei vorhandener MP4 und bestätigtem Überschreiben wandelt `HatFreigabe` jede Prüfabweichung in
  einen Fehler um, damit die alte Datei nicht durch eine mangelhafte Ausgabe ersetzt wird. Die
  Abweichung war hier aber ein Fehlalarm der symmetrischen Prüfung.

## Änderung

In `PruefePakete`:

- Eine **kürzere** Zieldauer bleibt eine Abweichung (Hinweis auf Verlust/Truncation).
- Eine **längere** Zieldauer ist kein Verlust; sie wird als INFO protokolliert:
  `Zieldauer ueber Quellangabe (6096 -> 6446,666333) - kein Verlust.` Ab v3.58 (FIX-044) lautet
  die Meldung sachlich `- Dauerangabe der Quelle abweichend.`
  Bei unbekannter Spurdauer gilt dieselbe Regel für die Containerdauer.
- Die Paketprüfung bleibt als zweiter Nachweis unverändert (Ziel mit weniger Paketen = Fehler).

## Nachweis

| Prüfung | Ergebnis |
|---|---|
| Gemeldete Datei, vorhandene MP4, Überschreiben bestätigt | `Fertig: 1`, `Fehler: 0`; Umwandlung 23,4 s, Prüfung 2,5 s |
| Log | `Pruefung: … Zieldauer ueber Quellangabe (6096 -> 6446,666333) - kein Verlust.`; keine FEHLER-Zeile |
| Zieldatei | 2.904.768.504 B, Zeitstempel der Quelle übernommen |
| Verkürzte Testquelle (`kaputt.mkv`, 40,023 s → 1,08 s) | weiterhin Prüfwarnung |
| Dieselbe Testquelle mit vorhandener MP4 + Überschreiben | weiterhin Fehler `vorhandene MP4 bleibt erhalten`, alte Datei unverändert (200.990 B) |
| Regression `fix036a` | Multi-Spur/Forced, beschädigte Quelle, Forced-SRT, 12er-Stapel 12×1, 0 Fehler |

## Grenzen

- Die beschädigte Zeitachse der Quelle bleibt bestehen (kein Neukodieren).
- Bei Quellen, deren Paketzählung vorzeitig abbricht (hier nach 3139 von 143.014 Videopaketen),
  kann die Paketprüfung keinen Verlust nachweisen; sie ist nur die zweite Absicherung. Ab v3.58
  (FIX-044) wird eine solche Zählung als unvollständige Prüfung ausgewiesen.

## Build

| | |
|---|---|
| Version | 3.57.0.0 |
| EXE | `1Ausgabe\mkv2mp4_v3.57.exe` · 738.304 B |
| SHA-256 | `60037BA8B4943E673E9FBAD581AEB0E6103E65EAEB1818CA926742C483F1936C` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: 0 Klone |
| Release | nicht angelegt (keine Freigabe) |
