# mkv2mp4 — Bericht FIX-039 (Task-Isolation und Überschreibfreigabe)

Datum: 2026-12-04 · Version 3.53 · Ausgangscommit `b211343dffd523aebf4cac08afc58c4b28d33396`

## A01 — Vollständige Task-Isolation

**Ursache:** Zwischen der ersten Gültigkeitsprüfung und der Übernahme der Analyseergebnisse
konnten ein Abbruch/Neustart und der Task parallel laufen. Der Task schrieb `j.Dauer`, `j.Temp`,
`j.PruefWarnung` (und weitere Zustände) ohne gemeinsame Sperre; die Lauf-ID-Prüfung erfolgte erst
danach. Eine Kette einzelner Abfragen konnte das Fenster nicht schließen.

**Korrektur (synchronisiert, nicht nur geprüft):**
- Neues `_laufLock` (Z. 1076) serialisiert Laufwechsel und Änderungen gemeinsamer Job-Daten.
  `Starten` (Z. 2357–2361), `Abbrechen` (Z. 4341) und der Spurauswahl-Direktstart (Z. 4215) ändern
  `_laufId`/`_abbrechen` unter diesem Lock.
- `LaufAktuell` (Z. 2446) und `HatFreigabe` (Z. 2452); `Arbeite` (Z. 2457) setzt `j.Dauer`,
  `j.Temp`, `j.PruefWarnung`, `j.Prozent`, `j.Status`, `j.Hinweis` nur unter dem Lock und nur bei
  gültigem Lauf.
- Prozessstart und Registrierung bleiben im `_prozessLock` (FIX-038); die Bereitstellung läuft
  unter `_laufLock` und erhält die Lauf-ID.
- Task-eigene Temp wird im `finally` gelöscht; `Abbrechen` beendet Prozesse und löscht Temp,
  `OnClosing` schließt danach.

**Nachweise:**
| Test | Ergebnis |
|---|---|
| Abbruch während der Dauerermittlung (Delay-Testbuild, 3 s) + Neustart | ein Start, MP4, **0 Temp**, 0 Fehler |
| Abbruch während der Paketprüfung (3-s-Prüfungsfenster) + Neustart | Abbruch „Bereit.“, danach Fertig, MP4, **0 Temp**, **0 ffmpeg-Prozesse** |
| Geschützte Datei | `gross.mp4` SHA-256-identisch; `kaputt.mp4` unverändert |

## A02 — Gültigkeit der Überschreibfreigabe

**Ursache:** Der Spurauswahl-Direktstart setzte eine frühere `Ueberschreiben`-Freigabe nicht
zurück; die Freigabe war zudem nicht an den Lauf gebunden. Eine vorhandene MP4 konnte dadurch ohne
aktuelle Bestätigung ersetzt werden.

**Korrektur:**
- `Job.UeberschreibLauf` (Z. 516) bindet die Freigabe an den Lauf; `Starten` setzt sie auf den
  beginnenden Lauf (Z. 2326), bei jedem neuen Lauf werden `Ueberschreiben`/`UeberschreibLauf`
  zurückgesetzt (Z. 2298, 4220, 4385).
- `Bereitstellen(j, temp, lauf)` (Z. 2927) prüft `UeberschreibLauf == lauf` und die vor der Abfrage
  erfassten Merkmale. Ohne aktuelle Freigabe bleibt die vorhandene MP4 unverändert.
- Der Direktstart erhöht die Lauf-ID und setzt die Freigabe zurück; nachträglich hinzugefügte
  Dateien haben keine Freigabe und werden nicht ersetzt.

**Nachweise:**
| Test | Ergebnis |
|---|---|
| Überschreiben bestätigt → Abbruch → Spurauswahl-Direktstart | **keine Übernahme**; Status Fehler, `gross.mp4` SHA-256-identisch, 0 Temp |
| Reguläres Überschreiben (Ziel vorher durch andere MP4 ersetzt, „Ja“) | MP4 ersetzt, 302,7 MB, neuer Hash |
| Beschädigte Ausgabe + vorhandene MP4 + „Ja“ | MP4 unverändert, Fehler |

## Regression und Build

| | |
|---|---|
| Regression | Multi-Spur/Kapitel/Forced ohne Codec-Warnung; beschädigte Quelle mit Prüfwarnung; Forced-SRT `forced=1`; 12er-Stapel 12×1 Start, 0 Fehler |
| Performance | Remux/Prüfung ~0,4 s (unverändert); Locks nur um kurze Zustands-/Dateioperationen |
| Build | `build.ps1`, 3.53.0.0; ältere EXEs 3.46–3.52 unverändert |
| EXE | `1Ausgabe\mkv2mp4_v3.53.exe` · 735.744 B |
| SHA-256 | `56D97ECADFBE12BE58AE41D70AC7396A1766B009CB2BA9781B97F7CBFB85EEBA` |
| Duplikations-Audit | `jscpd` min-lines 4/min-tokens 60: **0 Klone** |

## Verbleibende Einschränkungen

- Die Abbruch-Tests während Dauerermittlung/Prüfung nutzen den Testhaken `AUDIT_DELAY` (nur
  Testbuild); der Release-Code enthält die Sperren ohne Verzögerung.
- Kodi-Wiedergabe und Netzwerkdateien bleiben offene praktische Prüfungen.
- Keine Änderung an Oberfläche, Abhängigkeiten oder Kodierung; kein Tag/Release.
