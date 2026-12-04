# mkv2mp4 — Bericht FIX-044 (Zuverlässigkeit der Integritätsprüfung)

Datum: 2026-12-04 · Version 3.58 · Ausgangscommit `0537c635b8f1b16a08978b0ef8bc145ea393a578` (v3.57)

## Ausgangslage

Version 3.57 wertete eine längere Zieldauer als unkritisch (INFO) und meldete danach
„Pakete gebuendelt … kein Verlust“. Bei der gemeldeten Datei war die Quellpaketzählung jedoch
vorzeitig beendet — die Entlastung beruhte auf einer unvollständigen Prüfung.

## Befund 1 — vorzeitiges Ende der Quellpaketzählung

Messung mit den Argumenten des Programms:

```
ffprobe -v error -show_packets -show_entries packet=stream_index,pos \
        -of compact=p=0:nk=0 "<Quelle>"
```

| | |
|---|---|
| Exitcode | 0 |
| Paketzeilen | 9.229 (3.139 Video, 6.090 Audio) |
| größte gelesene Position | 64.259.963 B von 3.066.889.684 B = **2,1 %** |
| stderr | `[mpegts] max resync size reached, could not find sync byte` |

Der MPEG-TS-Demuxer kann nach dem Schadenspunkt nicht mehr synchronisieren und beendet die
Paketliste; ffprobe liefert dabei **Exitcode 0**.

## Befund 2 — warum die Unvollständigkeit unentdeckt blieb

`ZaehlePakete` prüfte nur:

- Exitcode (`!= 0` → Fehler),
- Zeitlimit,
- `pakete.Count == 0`.

Der stderr-Text wurde ignoriert. Damit galten 3.139 Quell-Videopakete als vollständige Zählung;
der Vergleich mit 143.014 Zielpaketen ergab „Ziel hat mehr Pakete“ und wurde als MPEG-TS-Bündelung
(„kein Verlust“) ausgegeben — eine falsche Entlastung.

## Befund 3 — Wirkung von `-fflags +discardcorrupt`

| Zählung | Zeilen | stderr | Ende |
|---|---|---|---|
| ohne `discardcorrupt` | 9.229 | `max resync size reached …` | nach 2,1 % |
| mit `discardcorrupt` | 9.216 | `max resync size reached …` | nach 2,1 % |

Der Schalter verändert nur den Remux, nicht die Zählung; er kann diese Quelle nicht vollständig
lesen. Die Paketprüfung bleibt deshalb ohne den Schalter; die Unvollständigkeit wird am
ffprobe-stderr erkannt (nicht am Schalter).

## Änderung

1. **`ZaehlePakete`:** Nach Exitcode 0 wird der stderr-Text ausgewertet. Nicht leer (oder nicht
   lesbar) → `Paketzaehlung unvollstaendig (ffprobe meldet Lesefehler)` und Rückgabe `false`.
2. **`PruefePakete(..., out unvollstaendig)`:** Scheitert die Quellpaketzählung, wird
   `unvollstaendig` gesetzt und `null` zurückgegeben (kein Verlustnachweis). Die Zielzählung
   bleibt unverändert ein blockierender Befund. Ab v3.59 (FIX-045) wird die Zieldatei auch bei
   unvollständiger Quellzählung vollständig geprüft.
3. **Aufrufer in `Arbeite`:** Unvollständige Prüfung → Warnung + Hinweis
   „Prüfung unvollständig: Quellpakete nicht vollständig lesbar“, MP4 wird bereitgestellt.
   Nachgewiesene Abweichungen behalten den Überschreibschutz.
4. **Dauerangabe:** „Zieldauer ueber Quellangabe (…) - Dauerangabe der Quelle abweichend.“
   statt „kein Verlust“.
5. **Paketvergleich:** „kein Paketverlust“ statt „Dauer gleich, kein Verlust“.
6. Neuer Text DE/EN: `PruefungUnvollstaendigQuelle`.

## Klassifizierung

| Klasse | Auslöser | Verhalten |
|---|---|---|
| Nachgewiesene Abweichung | kürzere Zieldauer, Spuranzahl/-codec, Zielpakete < Quellpakete, Ziel nicht prüfbar | Warnung + Hinweis; vorhandene MP4 wird nicht ersetzt |
| Unvollständige Prüfung | Quellpaketzählung endet vorzeitig oder mit Fehler | Warnung + Hinweis „Prüfung unvollständig …“; MP4 wird bereitgestellt |
| Unkritische Dauerabweichung | Zieldauer über Quellangabe | INFO „Dauerangabe der Quelle abweichend“; keine Verlustaussage |

## Nachweise

| Prüfung | Ergebnis |
|---|---|
| Gemeldete Datei, ohne vorhandene MP4 | `Fertig: 1`, `Fehler: 0`; Hinweis „Prüfung unvollständig …“; INFO Dauerangabe; WARN Paketzaehlung unvollständig |
| Gemeldete Datei, vorhandene MP4 + Überschreiben bestätigt | `Fertig: 1`, `Fehler: 0` (vorher Fehler); MP4 2.904.768.504 B |
| Zieldatei | h264 1784x1080 + AAC 48 kHz stereo; 143.014 Videopakete; ffprobe-stderr leer; Dekodierprobe bei 6000 s Exit 0 |
| Fehlerfreie MKV (`komplett.mkv`) | `Fertig`, keine Prüfwarnung, keine Unvollständig-Meldung |
| Verkürzte beschädigte Quelle (`kaputt.mkv`, 40,023 → 1,08 s) | weiterhin Prüfwarnung „Dauer weicht ab“ |
| Dieselbe Quelle mit vorhandener MP4 | weiterhin Fehler „vorhandene MP4 bleibt erhalten“, alte Datei unverändert (200.990 B) |
| 12er-Stapel | 12 von 12, 0 Fehler, 12 Einzelstarts |

## Grenzen

- Für Quellen wie die gemeldete bleibt die Paketprüfung unvollständig; sie belegt weder Verlust
  noch Unversehrtheit. Der Status sagt das ausdrücklich.
- Die Zählung ließ sich auch mit `-fflags +discardcorrupt` nicht über den Schadenspunkt hinaus
  fortsetzen.
- Andere nicht abschließbare Fälle (Quell-Metadaten nicht lesbar) bleiben wie bisher blockierend
  als „Prüfung der Quelle nicht möglich“.

## Build

| | |
|---|---|
| Version | 3.58.0.0 |
| EXE | `1Ausgabe\mkv2mp4_v3.58.exe` · 738.816 B |
| SHA-256 | `80AF826BDC95BAAE78D44E99548B15AF7EAD747C835F286327F0FC6D70483E3C` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: 0 Klone |
| Release | nicht angelegt (keine Freigabe) |
