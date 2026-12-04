# mkv2mp4 — Arbeitscheckliste FIX-045

Ausgangscommit `00ba8e2346e5035fe99155a9949098f5b9562298` · Version 3.59 · 2026-12-04

## Umsetzung

| Punkt | Status | Beleg |
|---|---|---|
| Vorzeitigen Rücksprung korrigiert | erledigt | `PruefePakete`: Quellzählung gescheitert → `unvollstaendig` setzen, weiter zur Zielzählung. |
| Ziel vollständig prüfen | erledigt | `ZaehlePakete(j, ziel, …)` läuft auch bei unvollständiger Quelle; Test A: 422.407 Pakete. |
| Zielprüfung nach bestehendem Schutz | erledigt | Zielzählung fehlgeschlagen → `Texte.ZielPruefung`, blockiert Ersetzen. |
| Vergleich nur bei zwei vollständigen Zählungen | erledigt | `if (!quelleVollstaendig) return null;` vor dem Paketvergleich. |
| Warnung bei unvollständiger Quelle + erfolgreichem Ziel | erledigt | Hinweis „Prüfung unvollständig: Quellpakete nicht vollständig lesbar“, MP4 wird bereitgestellt. |
| Keine unbewiesene Verlustfreiheit | erledigt | INFO „Quellvergleich nicht moeglich“; keine „kein Verlust“-Aussage. |
| Vorhandene MP4 schützen | erledigt | Test B: Fehler, SHA-256 der vorhandenen MP4 unverändert. |
| Abbruch vs. unvollständige Prüfung | erledigt | `IsAbgebrochen` → `null` ohne Hinweis; Test: Status „Bereit.“, keine MP4, 0 Temp. |

## Praktische Nachweise

| Punkt | Status | Ergebnis |
|---|---|---|
| 1. Gemeldete Datei: Quelle unvollständig, Ziel vollständig | erledigt | `Fertig: 1`, `Fehler: 0`; Prüfung 2,8 s; Log `Zieldatei vollstaendig gezaehlt (422407 Pakete) - Quellvergleich nicht moeglich`; Warnhinweis. |
| 2. Kontrolliert fehlgeschlagene Quell- und Zielzählung | erledigt | Testbuild `AUDIT_ZIELFEHLER`: `Fehler: 1`, „vorhandene MP4 bleibt erhalten“; SHA-256 unverändert, 2.904.768.504 B. |
| 3. Reguläre fehlerfreie MKV | erledigt | `komplett.mkv`: vollständige Prüfung, keine Warnung. |
| 4. Verkürzte beschädigte Quelle | erledigt | `kaputt.mkv`: Prüfwarnung; mit vorhandener MP4 Fehler, alte Datei unverändert (200.990 B). |

## Abschluss

- [x] Endgültigen Quellcode kontrolliert (`SELFTEST` 0; Testhaken nur im Testbuild).
- [x] Gezielte Regressionstests (Multi-Spur/Forced, beschädigte Quelle, 12er-Stapel).
- [x] Duplikations-Audit: 0 Klone.
- [x] Dokumentation und `AGENT_STATUS.md` aktualisiert.
- [x] Version 3.59 gebaut (`739.328 B`, 3.59.0.0); vorhandene ältere EXEs 3.54–3.58 unverändert,
  3.59 neu abgelegt.
- [x] Commit und Push auf `main`; kein Tag/Release/Force-Push.
