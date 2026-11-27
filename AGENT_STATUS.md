# AGENT_STATUS — mkv2mp4

**Stand:** 2026-11-27, v3.03. **Harness:** OpenCode.

## Ziel

MKV-Dateien verlustfrei in MP4 umpacken (Remux, `-c copy`), damit Kodi beim Spulen nicht ruckelt.
Kein Neukodieren: Bitrate, Auflösung und Bildrate bleiben unverändert.

## Stand

- WPF-Oberfläche (`src/WpfMain.cs`), DPI-unabhängig, Fenster 820×380 logisch.
- Quelle/Ziel getrennt, Unterordner, 1–3 parallele Prozesse, Pause, Abbruch.
- Fortschritt je Datei aus `ffmpeg -progress`; Gesamtbalken und Zähler laufen mit (Dispatcher).
- Prüfung je Datei: Videopaketzahl gleich, Dauer ±0,5 s.
- Untertitelspuren: Hinweis je Datei („Fertig (ohne UT)") und Anzahl in der Statuszeile.
- „Start" setzt nach Abbruch oder Fehler alle offenen Dateien fort (kein Neu-Einlesen).
- Build: `build.ps1` → `dist\mkv2mp4_v<version>.exe`; `dist/` ist nicht mehr versioniert
  (Release-Asset).

## v3.03 — behobene Befunde

1. `.gitignore`: `dist/` komplett ignoriert; `dist` aus dem Index entfernt; EXE am Release.
2. Gesamtfortschritt: Prozent-Update ruft `StatistikAktualisieren()` über den Dispatcher.
3. Start nach Abbruch/Fehler: alle offenen Jobs werden eingereiht, Zieldatei vorher gelöscht.
4. Untertitel: per ffprobe gezählt, „Fertig (ohne UT)" + Statuszeile; kein stilles Verwerfen.
5. Pause-Text: „Pausiert – laufende Dateien laufen zu Ende".
6. Kopfzeile „MP4 – Zieldateien (n)"; `j.Status = j.Status` durch `StatusAuffrischen()` ersetzt.

## Belege (2026-11-27, Testdateien mit ffmpeg in einem Temp-Ordner)

- Gesamtfortschritt v3.03 (1,76-GB-Datei, Abfrage per UI Automation, 25 ms): 0 % → 45 % → 91 %
  → 99 % → 100 % während des Laufs. Gegenprobe v3.02: 0 % bis 100 %, kein Zwischenwert.
- Abbruch/Start: „vor Abbruch 42 % | Aktiv: 1/3"; Abbruch → „Abgebrochen", Zieldatei gelöscht;
  Start → „0 % | Aktiv: 1/3"; Ende „Fertig: 1", MP4 vorhanden.
- Paketzahlen (ffprobe -count_packets): test-mkv 480→480, test-ts 480→480, test-ut 480→480;
  Dauer jeweils ±0,5 s. Alle drei MP4 entstanden.
- Untertitel: Quelle test-ut.mkv hat `subrip,subtitle`; Oberfläche zeigt „Fertig (ohne UT)",
  Statuszeile „1 Datei(en) ohne Untertitelspur(en)".
- Pause: Statuszeile „Pausiert – laufende Dateien laufen zu Ende", Knopf „Fortsetzen".
- Fenster bei 175 % Skalierung: 1435×665 physisch (Screenshot DPI-fähig).

## Repo

- https://github.com/immerzu/mkv2mp4 (Branch main), Release v3.03 mit EXE als Asset.
- Vor dem Push geprüft: keine IP-, Benutzer- oder lokalen Pfadangaben in den Dateien.

## Offen

- **Zweisprachigkeit (Auftrag Nutzer, 2026-11-27):** Oberfläche/Repo von rein deutsch auf
  deutsch + englisch umstellen. Noch nicht begonnen.
- **Release-Seite:** Titel nur `v3.03` bzw. `v<version>`, keine weiteren Texte in den Versionen
  (ab v3.03 umgesetzt, bei künftigen Releases beibehalten).
- Lauf über die echten Serienordner (Nutzer) und Spultest in Kodi.
- Untertitel werden nicht übernommen (MP4 kann kein PGS); nur Hinweis, kein Abbruch.
- Pause hält nur den Nachschub an; laufende Dateien laufen weiter.
