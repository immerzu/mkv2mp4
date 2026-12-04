# mkv2mp4 — Bericht FIX-045 (Unabhängige Prüfung der Zieldatei)

Datum: 2026-12-04 · Version 3.59 · Ausgangscommit `00ba8e2346e5035fe99155a9949098f5b9562298` (v3.58)

## Ausgangslage

`PruefePakete` kehrte in Version 3.58 bei unvollständiger Quellpaketzählung sofort zurück
(`unvollstaendig` + `return null`). Die Zieldatei wurde in diesem Fall **nicht** geprüft — ihre
Unversehrtheit blieb unbekannt, obwohl der Status „Prüfung unvollständig“ dies nicht ausdrücklich
auseinanderhielt.

## Änderung

1. **Kein vorzeitiger Rücksprung mehr:** Scheitert die Quellpaketzählung, wird `unvollstaendig`
   gesetzt und die Zieldatei anschließend **vollständig** mit dem bestehenden Verfahren
   (`ZaehlePakete` über `ffprobe -show_packets`) gezählt.
2. **Zielprüfung bleibt Integritätsschutz:** Scheitert die Zielzählung, wird wie bisher
   `Texte.ZielPruefung` zurückgegeben (Warnung, blockiert das Ersetzen einer vorhandenen MP4).
3. **Vergleich nur bei zwei vollständigen Zählungen:** Nur wenn Quelle und Ziel vollständig
   gelesen wurden, werden die Paketanzahlen verglichen.
4. **Erfolgreiche Zielprüfung bei unvollständiger Quelle:** INFO
   `Zieldatei vollstaendig gezaehlt (N Pakete) - Quellvergleich nicht moeglich.` und Warnhinweis
   „Prüfung unvollständig: Quellpakete nicht vollständig lesbar“; die MP4 wird bereitgestellt.
5. **Benutzerabbruch:** `kontext.IstAbgebrochen` führt zum Rückgabewert `null` ohne Hinweis; der
   Abbruch wird nicht als unvollständige Medienprüfung gemeldet.

Keine neuen Abhängigkeiten, kein Neukodieren, kein zusätzlicher Dateidurchlauf gegenüber dem
regulären Prüfverfahren (die Zielzählung war dort bereits enthalten).

## Klassifizierung

| Klasse | Auslöser | Verhalten |
|---|---|---|
| Nachgewiesene Abweichung | kürzere Zieldauer, Spur/Codec, Zielpakete < Quellpakete | Warnung; vorhandene MP4 wird nicht ersetzt |
| Zielprüfung fehlgeschlagen | Zielzählung endet vorzeitig/fehlerhaft | Warnung „Prüfung der Zieldatei nicht möglich“; vorhandene MP4 wird nicht ersetzt |
| Unvollständige Quellprüfung, Ziel vollständig | Quellzählung unvollständig | Warnung „Prüfung unvollständig …“; MP4 wird bereitgestellt |
| Benutzerabbruch | `IstAbgebrochen` | kein Hinweis, keine Auslieferung, Temp wird entfernt |
| Unkritische Dauerabweichung | Zieldauer über Quellangabe | INFO „Dauerangabe der Quelle abweichend“ |

## Nachweise

| Prüfung | Ergebnis |
|---|---|
| `Augen der Angst.mkv`, vorhandene MP4, Überschreiben | `Fertig: 1`, `Fehler: 0`; Prüfung 2,8 s; Log `Zieldatei vollstaendig gezaehlt (422407 Pakete) - Quellvergleich nicht moeglich`; Hinweis „Prüfung unvollständig“ |
| Kontrolliert fehlgeschlagene Quell- und Zielzählung (Testbuild `AUDIT_ZIELFEHLER`), vorhandene MP4 | `Fehler: 1`, „Prüfung der Zieldatei nicht möglich - vorhandene MP4 bleibt erhalten“; SHA-256 der MP4 vor/nach identisch (`8C8A8142…05F74`), 2.904.768.504 B |
| Fehlerfreie MKV (`komplett.mkv`) | vollständige Prüfung, keine Warnung |
| Verkürzte Quelle (`kaputt.mkv`) | Prüfwarnung „Dauer weicht ab“; mit vorhandener MP4 weiterhin Fehler, alte Datei unverändert (200.990 B) |
| 12er-Stapel | 12 von 12, 0 Fehler, 12 Einzelstarts |
| Benutzerabbruch während der Prüfung | Abbruch-Klick möglich; danach Status „Bereit.“, keine MP4, 0 Temp, Zeile „Bereit“ — kein Prüfhinweis |
| Zieldatei nach regulärem Lauf | 2.904.768.504 B, Zeitstempel der Quelle übernommen |

## Grenzen

- Die Quellzählung bleibt bei der gemeldeten Datei unvollständig; der Quellvergleich entfällt
  ausdrücklich („Quellvergleich nicht moeglich“).
- Die Zielprüfung belegt Paketvollständigkeit, keine Medienintegrität im Sinne einer Dekodierung.
- Bei Abbruch wird kein Protokoll gespeichert (bestehendes Verhalten); der Nachweis stützt sich auf
  UI-Zustand, fehlende Zieldatei und 0 Temp-Reste.

## Build

| | |
|---|---|
| Version | 3.59.0.0 |
| EXE | `1Ausgabe\mkv2mp4_v3.59.exe` · 739.328 B |
| SHA-256 | `96FD555697C2066FC04B99DA9E9BDD5B7242A9CF11868A28A8EE20E8C43C045D` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: 0 Klone |
| Release | nicht angelegt (keine Freigabe) |
