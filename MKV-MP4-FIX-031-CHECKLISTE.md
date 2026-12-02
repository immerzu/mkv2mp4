# mkv2mp4 — Arbeitscheckliste FIX-031 (Restkorrekturen v3.44)

Ausgangscommit `6a017625b4f843b40011bd7467df2b644d4a13c7` · Version 3.45 · 2026-12-02

| Bereich | Status | Ergebnis / Nachweis |
|---|---|---|
| **1. AUD-001 Dateisicherheit** | **behoben** | `Bereitstellen` bindet die Freigabe an Größe/mtime der beim Start vorgefundenen Zieldatei (`j.Ueberschreiben`, `ZielAltGroesse/ZielAltMtime`); zwischenzeitlich neue/geänderte MP4 wird nicht ersetzt (Meldung, temp verworfen). Temp-/Sicherungsnamen enthalten PID + GUID, Sicherungen werden nie überschrieben. Abbruch/Lauf-ID wird unmittelbar vor dem Bereitstellen geprüft. `TempLoeschen` meldet Fehler. Praktisch: nachträglich erzeugte MP4 blieb SHA-identisch (Status „Fertig mit 1 Fehler"), Überschreiben lokal und auf Z: weiter erfolgreich. |
| **2. AUD-002 Timeouts** | **behoben** | `ZaehlePakete`: Wächter-Timer beendet ffprobe auch bei blockierendem stdout; `WaitForExit(5000)` mit Kill; Timeout ⇒ Rückgabe `false` (keine „vollständige" Paketprüfung). `Helfer.Run` mit `timeoutMs`-Überladung. Praktisch: hängender `ping` ohne stdout → Rückkehr nach **1505 ms**, `code=-1`, Meldung „Zeitlimit 1500 ms überschritten". |
| **3. AUD-003 Einlesen** | **behoben** | `_einleseLaeuft` als Zustand; `Starten` blockiert während des Einlesens; `_einleseId` entwertet veraltete Läufe (keine Übernahme in die Liste); `DateienHinzufuegen` analysiert im Hintergrund (`HinzugefuegtUebernehmen`), Drag & Drop/Mehrfachauswahl blockieren nicht mehr. 150 Dateien: Zähler 150, Audio-Prüfung parallel, keine Blockade. |
| **4. AUD-004 Diagnosedateien** | **behoben** | Rotation der `ffmpeg_*.txt` läuft unabhängig von der Log-Rotation (kein `return` mehr), 20 Dateien; `SchreibeEindeutig` behält die Endung (`.txt`); Löschfehler werden protokolliert. Praktisch: 5 Logs + 45 Diagnosedateien → nach Lauf **20**. |

## Regression
- Reguläres Remuxing und Audio-Schnellprüfung weiter geprüft (Läufe mit 1–2 Dateien, 100 %, Audio 110–190 ms).
- Nicht blockierende Audio-/Integritätsprüfung unverändert.

## Verbleibende Einschränkungen
- Der Abbruch **während** der Integritätsprüfung wurde in v3.44 (250 ms) belegt; in v3.45 ist der Codepfad unverändert (Bereitstellen erst nach Prüfung und nach erneutem Abbruch-Check).
- Ein fehlgeschlagener Ersatz mit erhaltener Sicherung wurde über den Schreibfehler-Test (Rechte) belegt; ein gezielter Rollback-Fehler ist nicht reproduziert.
