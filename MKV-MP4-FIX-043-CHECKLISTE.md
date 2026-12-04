# mkv2mp4 — Arbeitscheckliste FIX-043

Ausgangscommit `620c8c9c1ea0872a3d6cf502f9d9f3823f591396` · Version 3.57 · 2026-12-04

## Befund

| Punkt | Status | Beleg |
|---|---|---|
| Fehlermeldung aus dem Lauf reproduziert | erledigt | Log v3.56: `Pruefung: Dauer weicht ab … vorhandene MP4 bleibt erhalten`, `1 Fehler`. |
| Zieldatei war abspielbar | erledigt | 2.904.768.504 B, h264 + AAC 48 kHz stereo, Dekodierproben ohne Fehler. |
| Ursache lokalisiert | erledigt | `PruefePakete` prüfte die Dauer symmetrisch; tatsächliche Quelle 6446,67 s, Quellangabe 6096 s. |
| Zeitstempelsprünge belegt | erledigt | 92 Sprünge, Summe ~485 s, Audio und Video gemeinsam. |
| Überschreibpfad belegt | erledigt | `HatFreigabe` macht aus jeder Prüfabweichung einen Fehler, wenn eine MP4 ersetzt werden soll. |

## Änderung

| Punkt | Status | Beleg |
|---|---|---|
| Kürzere Zieldauer bleibt Abweichung | erledigt | `if (zielContainer < erwartet - 1.0) return Texte.DauerWeicht(...)`. |
| Längere Zieldauer nur INFO | erledigt | Logzeile `Zieldauer ueber Quellangabe (…) - kein Verlust.` |
| Fallback ohne Spurdauer ebenso | erledigt | Containervergleich mit 0,5 s, ebenfalls einseitig. |
| Paketprüfung unverändert | erledigt | Weniger Zielpakete bleibt ein Fehler. |
| Keine weiteren Änderungen | erledigt | Diff nur in `PruefePakete`. |

## Nachweis

| Punkt | Status | Ergebnis |
|---|---|---|
| Gemeldete Datei, vorhandene MP4, Überschreiben bestätigt | erledigt | `Fertig: 1`, `Fehler: 0`, 23,4 s; INFO-Zeile im Log. |
| Zieldatei | erledigt | 2.904.768.504 B, Zeitstempel übernommen. |
| Verkürzte Quelle | erledigt | `kaputt.mkv`: weiterhin Prüfwarnung (40,023 → 1,08 s). |
| Überschreibschutz bei echter Abweichung | erledigt | Fehler `vorhandene MP4 bleibt erhalten`, alte MP4 unverändert. |
| Regression | erledigt | `fix036a`: 12er-Stapel 12×1, 0 Fehler; Forced/mov_text unverändert. |

## Abschluss

- [x] Fehlalarm der Dauerprüfung beseitigt; echte Verkürzung wird weiter gemeldet.
- [x] Überschreibschutz nachweislich unverändert.
- [x] Duplikations-Audit: 0 Klone.
- [x] Version 3.57 gebaut (`738.304 B`, 3.57.0.0); ältere EXEs 3.46–3.56 unverändert.
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Commit und Push auf `main`; kein Tag/Release (keine Freigabe).
