# mkv2mp4 — Arbeitscheckliste FIX-044

Ausgangscommit `0537c635b8f1b16a08978b0ef8bc145ea393a578` · Version 3.58 · 2026-12-04

## Analyse

| Punkt | Status | Beleg |
|---|---|---|
| Ursache der vorzeitigen Quellpaketzählung | erledigt | `ffprobe` endet nach 64.259.963 B (2,1 %); stderr `max resync size reached, could not find sync byte`; Exitcode 0. |
| Unvollständigkeit nicht erkannt | erledigt | `ZaehlePakete` prüfte nur Exitcode, Zeitlimit und `pakete.Count == 0`; stderr blieb unberücksichtigt. |
| Falsche Entlastung belegt | erledigt | Log v3.57: `Pakete gebuendelt (Video 1): 3139 -> 143014 - Dauer gleich, kein Verlust.` |
| Wirkung von `discardcorrupt` | erledigt | Zählung ohne 9.229 Zeilen, mit 9.216; gleicher stderr, gleiches vorzeitiges Ende. |

## Umsetzung

| Punkt | Status | Beleg |
|---|---|---|
| stderr-Auswertung in der Paketzählung | erledigt | Nicht leerer/nicht lesbarer stderr → Meldung + `false`. |
| Unvollständig ≠ Abweichung | erledigt | `PruefePakete(..., out unvollstaendig)`; Quelle unvollständig → `null` + Hinweis. |
| Unvollständige Prüfung sichtbar | erledigt | Status-/Tooltip-Hinweis „Prüfung unvollständig: Quellpakete nicht vollständig lesbar“; Log-Warnung. |
| Dauerangabe sachlich | erledigt | „Dauerangabe der Quelle abweichend“ statt „kein Verlust“. |
| Paketmeldung sachlich | erledigt | „kein Paketverlust“ statt „Dauer gleich, kein Verlust“. |
| Überschreibschutz erhalten | erledigt | Nachgewiesene Abweichung blockiert weiterhin das Ersetzen. |
| Erfolgreiche Verarbeitung erhalten | erledigt | Gemeldete Datei wird mit Hinweis bereitgestellt, kein Fehler. |

## Nachweise

| Punkt | Status | Ergebnis |
|---|---|---|
| Gemeldete Datei ohne Ziel | erledigt | `Fertig: 1`, `Fehler: 0`, Hinweis „Prüfung unvollständig …“. |
| Gemeldete Datei mit Ziel + Überschreiben | erledigt | `Fertig: 1`, `Fehler: 0`; MP4 2.904.768.504 B. |
| Zieldatei prüfbar | erledigt | h264 + AAC 48 kHz stereo; 143.014 Videopakete; stderr leer; Dekodierprobe Exit 0. |
| Fehlerfreie MKV | erledigt | `komplett.mkv`: keine Prüfwarnung, keine Unvollständig-Meldung. |
| Verkürzte Quelle | erledigt | `kaputt.mkv`: Prüfwarnung „Dauer weicht ab“. |
| Überschreibschutz bei Verkürzung | erledigt | Fehler „vorhandene MP4 bleibt erhalten“, alte Datei unverändert. |
| Regulärer Stapel | erledigt | 12 von 12, 0 Fehler, 12 Einzelstarts. |

## Abschluss

- [x] Analyse und gezielte Korrektur abgeschlossen.
- [x] Unvollständige Prüfung wird ausgewiesen, nicht als bestanden gewertet.
- [x] Duplikations-Audit: 0 Klone.
- [x] Version 3.58 gebaut (`738.816 B`, 3.58.0.0); ältere EXEs 3.46–3.57 unverändert.
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Commit und Push auf `main`; kein Tag/Release/Force-Push.
