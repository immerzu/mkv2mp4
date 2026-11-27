# AGENT_STATUS — fortlaufender Arbeitsstand

**Pflege:** nach jedem wesentlichen Arbeitsschritt aktualisieren; nur Offenes und Entscheidungen,
keine Wiederholung der Notizen. Inhaltliche Quelle bleibt `memory/` (`README.md` = Index).
**Stand:** 2026-11-27. **Harness:** OpenCode (`anomalyco/opencode`), nicht DSH.

## Gesamtziel

`01_Helfer` ist das Doku-/Wissens-Backend für das DSH-Setup (keine Codebasis). Echte Projekte
liegen als Schwesterordner unter `F:\001_Coding_Projekte\`.

## Aktueller Auftrag

OpenCode-Desktop: Fenster soll beim Klick auf „X" in den Tray/Infobereich wandern statt zu beenden —
**abgeschlossen** (Feature fehlt; Request #58035 offen, 👍 gesetzt). Zuletzt: Kostenvergleich
Screenshot „Usage" gegen eigene Abrechnung.

## Erledigt

- 2026-11-27 (Einlesen, vor Arbeitsbeginn): **Projekt vollständig gelesen** — globale + Projekt-`AGENTS.md`,
  `AGENT_STATUS.md`, `memory/` (59 Dateien, alle gelesen), `docs/specs/`, `werkzeuge/` (alle Skripte),
  beide projektlokalen Skills; die gitignorierten Ordner (`_analyse/`, `out/`, `.reasonix/`,
  `.playwright-mcp/`) sind über Dateiliste und Notizen erfasst, nicht zeilenweise gelesen.
  Belege: 79 getrackte Dateien [M: `git ls-files`], 78 aktive Dateien / 705.325 B [M], 59 `memory/*.md` [M].
  **Befund:** `.reasonix/` ist gitignoriert, aber `.reasonix/skills/deepseek-peak/SKILL.md` ist
  versioniert (Altbestand, vor der Ignore-Regel committet) — unverändert gelassen.
- 2026-11-27 (Kodi, Fortsetzung): **24p-Ruckeln gelöst, Spulen offen.**
  - Einstellungen: Oberfläche 4K, Whitelist 2160p+1080p mit 24,000/23,976, Pulldown und
    Verdopplung an, `adjustrefreshrate = 2` (Beim Starten/Stoppen). Ohne „Beim Starten/Stoppen"
    bleibt das Menü auf 24 Hz und zittert.
  - Messungen: Wiedergabe 4K@24 → 2 Display-Resets in 4 min; ohne Umschaltung (59,94) → 0 Resets,
    0 Renderer-Fehler, 0 Sync-Fehler. HDMI-Portwechsel brachte keine Änderung.
  - Spulen: reproduzierbar schlecht. 21.3 → `ReleaseOutputBuffer error` bei jedem Seek, Freeze;
    22.0-RC2 → `InstanceGuard locked` + `could not open video codec`, Bild bleibt schwarz.
    Kein erneuter Öffnungsversuch. Ursache sind bekannte Kodi-Bugs: #30059, #30134, #30262
    (behoben mit Milestone 23.0, Backports #30118/#30364) und offen #29057 (InstanceGuard).
    Ein 22.0 final existiert noch nicht; 21.3 hat die Flush-Fixes nicht.
  - Beobachtung in #29057 veröffentlicht: <https://github.com/xbmc/xbmc/issues/29057#issuecomment-7212744986>
  - Sicherung Einstellungen (21.3): `!Wichtiges\Kodi_Backup\2026-11-27_0715`.
  - **Entscheidung des Nutzers: bei 21.3 bleiben, kein Update.** Spulen bleibt damit beim bekannten
    Aussetzer/Hänger; bei Hänger hilft nur Stopp und Neu-Start der Folge.
  - Testdatei `remux_test.mkv` auf dem Cube gelöscht, lokale Temp-Kopien ebenfalls entfernt.
  - Tablet (192.168.1.39) ist per Ping erreichbar, aber **kein ADB-Port offen** (46849 und 5555 zu,
    auch kein mDNS-Eintrag) — WLAN-Debugging am Gerät aus oder Port geändert; vom Agenten nichts
    verändert, alle Befehle liefen mit `-s 192.168.1.27:5555`.
- 2026-11-26 (Kodi, Fire TV Cube „raven" = 192.168.1.27): **Ruckeln behoben.** Kodi 22.0-BETA1, 32-bit,
  Film 24,000 fps auf 3840×2160@59,94 → ungleichmäßige Frame-Verteilung; zusätzlich
  `OutputPicture - timeout waiting for buffer` und `Flush - timed out` im Log. Nach Umstellung auf
  1080p + Bildwiederholrate 24 Hz (adjustrefreshrate 2, Pulldown und Verdopplung an) 31 Minuten
  Wiedergabe ohne einen einzigen Timeout (Log-Mitschnitt 20:01–20:46). Datei selbst geprüft:
  65.286 Frames, alle 41,7 ms, kein Drop; Kodi-Overlay drop 0 / skip 0.
  Seek-Problem: Datei ok (64–237 ms), Ursache Flush-Timeout des Renderers — Fix laut Changelog in
  22.0 RC2 („stale MediaCodec buffers after flushing"). 21.3 Omega ist die stabile Reihe.
  Sicherung der Einstellungen + aller Datenbanken: `!Wichtiges\Kodi_Backup\2026-11-26_2020`.
- 2026-11-23: **Go-Usage-Widget fertig** (`xOpenCode_Costs\widget\go_usage.py`): 227×114 px
  (exakt Gadget-Breite, DPI 175 % gemessen), runde Ecken, Segoe UI Semibold 9, drei Werte
  (5 h/Woche/Monat) mit Prozent und Restzeit; Klick öffnet die Console-Activity, Ziehen verschiebt,
  Rechtsklick-Menü; Abfrage alle 5 Minuten (API liefert nur 1-%-Schritte).
  Offen/nur optional: Autostart-Verknüpfung in `shell:startup`; kein Installer.
- 2026-11-24: **Gadget-Version** für die Windows-Sidebar (`OpenCodeGo.gadget`): 130×90 logisch, Zeilen wie Vorlage: Label 9 pt, Prozent 13 pt, Rest 9 pt
  (= 227×114 px bei 175 % DPI), drei Zeilen mit Prozent und Restzeit, Klick öffnet Console,
  5-Minuten-Abfrage. Installiert unter `%LOCALAPPDATA%\…\Gadgets\OpenCodeGo.gadget`, Verteildatei
  `E:\Sicherheit\!Windows_11\Widget\OpenCodeGo.gadget`. Restzeit brauchte einen eigenen ISO-Parser
  (alte IE-Engine kann `Date.parse` mit ISO nicht). Das Python-Fenster läuft nicht mehr.

- 2026-11-22: Projekt vollständig eingelesen; Statuszahlen durch Prüf-Unteragenten bestätigt (6/6).
- 2026-11-22: Dauerregeln in `~\.dsh\AGENTS.md` (Rotation/Sperre, `AGENT_STATUS.md`).
- 2026-11-22: Projekt-`AGENTS.md` auf Ist-Stand; vier Dateien versioniert (Commit `7db40e9`).
- 2026-11-23: Tray-Frage geprüft — **keine Einstellung vorhanden**:
  - Docs V2 (`llms.txt`, Intro, Config, Schema `config.json`, 74.717 B): keine Desktop-/Tray-Seite,
    kein Tray-Feld.
  - Installiertes Bundle 2.3.2 (`app.asar`, 252.970.927 B): 0 Treffer für `closeToTray`,
    `minimizeToTray`, `hideOnClose`, `runInBackground`, `runInTray`, `trayIcon`; die 31 Treffer
    auf `Tray` sind Fremdfirmen (u. a. „Tray Commerce"), `tray` nur in Tracker-Domains und „stray".
  - `%APPDATA%\ai.opencode.desktop\opencode.settings` (134 B) enthält nur Onboarding-Flag,
    Fenster-IDs und Hintergrundfarbe.
- 2026-11-23: Schließen-Pfad im Bundle belegt: `window.close` → `close()`; `window-all-closed`-
  Handler registriert; `window.minimize` → `minimize()` existiert (Titelleisten-Button),
  `setSkipTaskbar` = 0 → kein Verstecken/Minimieren beim Schließen.
- 2026-11-23: Kostenvergleich (Screenshot „Usage" vs. CSV): Bild 30 Tage 80,91 USD / 48.951 Requests /
  6,170B Tokens; eigene Abrechnung 1.–23.11. 70,48 USD / 35.417 Requests (DSH 54,68 · OpenCode 15,68 ·
  OpenClaw 0,12 · Cherry 0,00), Oktober 72,73 USD / 33.234 (nur DSH). Raten: 3,06 gegen 2,70 USD/Tag.
  Prüf-Unteragent bestätigte alle Werte; korrigiert: Suchtools 0,0952 statt 0,08, modellbezogene
  Tagesrate des Bildes 2,44 statt 2,70.
- 2026-11-23: Tagesauswertung nach Harness-Wechsel: DSH letztmals 19.11. (365 Req / 1,30 USD), ab
  20.11. nur OpenCode; Kontext je Anfrage DSH Ø 430k, OpenCode Ø 419k; Cache-Quote 99,6–99,8 %;
  Output je Anfrage 645 gegen 743; USD je Anfrage 0,00180 gegen 0,0021.

- 2026-11-24: G-Helper-Akkulimit (70 %) wird nach Shutdown/Sleep nicht eingehalten (Akku 96 % beim
  Laden, Log zeigt `BatteryLimit = 70 : OK`); keine offene Meldung vorhanden, deshalb Issue
  **#6373** angelegt (https://github.com/seerge/g-helper/issues/6373).
- 2026-11-24: **Antwort auf #6373 erhalten, Issue geschlossen (`answered`)**, Kommentar von `seerge`
  09:20 UTC: G-Helper setzt das Limit bei jedem Boot/Aufwachen neu (die `OK`-Zeilen), aber
  **ASUSOptimization und weitere ASUS-Dienste können es danach überschreiben**; Rat: Dienste über
  `Extra` → `Asus Services Running` → `Stop` beenden und **80 % statt 70 %** testen (viele Modelle
  können nur 60/80 %). FAQ: BIOS setzt beim Neustart zurück, bis G-Helper startet lädt das Gerät
  weiter — laut FAQ „normal".
  Eigene Messung danach: `charge_limit` 70, sieben ASUS-Dienste `Running`, Akku **70 %** bei
  `BatteryStatus 2` (am Netz) — Limit greift aktuell. Dienste-Stopp und 80 % **nicht** ausgeführt
  (Regel „G-Helper nur lesen"), warten auf Nutzerentscheidung.
- 2026-11-24 (nur lesend): **Störquelle eingegrenzt — `ASUSOptimization`.** Belege:
  `C:\ProgramData\ASUS\ASUS System Control Interface\AsusOptimization\Customization.ini` →
  `[BatteryHealthCharging] version=3 value=100` (Zeitstempel 18.11. 18:43); Strings in
  `AsusOptimization.exe` (`BatteryHealthCharging`, `GetBatteryHealthMode`, `SetBatteryHealth`,
  `BatteryCare`) und im Kindprozess `AsusOptimizationStartupTask.exe`
  (`BatteryHealthChargingStartupTask`, `ShowBatteryHealthChargingFullChargeToast`); Kette
  `services.exe` → `AsusOptimization.exe` (05:30:29) → `AsusOptimizationStartupTask.exe` (05:30:30,
  kein Task-Scheduler-Eintrag); Registry `InstantFullChargeTime`/`-Timeout` = 86400 s.
  Sechs der sieben Dienste stehen auf der FAQ-Stopp-Liste (nicht: `AsusPTPService`), MyASUS/Armoury
  Crate nicht installiert. Zeitlinie 24.11.: 05:30:30 ASUS-Task → 05:30:41/42 `BatteryLimit = 70 : OK`
  → 07:23 Sleep → 08:06:38 erneut 70 → 08:46 Akku 96 % ⇒ G-Helper schreibt korrekt, wird danach
  überschrieben. G-Helper 0.291 installiert; 0.295 (22.11.) ohne Akkulimit-Fix. Limit inzwischen
  80 (11:23:02), Akku 76 % am Netz.
- 2026-11-24: **Dienste-Stopp ist dauerhaft** (Quellcode `app/Helpers/AsusService.cs` und
  `ProcessHelper.cs`): `StopAsusServices()` ruft je Dienst
  `Stop-Service -Force | Set-Service -StartupType Disabled` (AC-Dienste „Manual"), setzt
  `services_disabled = 1` in `config.json`; `StopOnStartup()` stoppt bei jedem G-Helper-Start erneut
  (Log „ASUS services revived, re-stopping on startup"), nur mit Adminrechten und nur solange
  `services_skip` nicht gesetzt ist. Rückweg über „Starten" → `StartupType Automatic` + Start.
  Aktuell kein `services_disabled` in der Config (Dienste laufen noch).
- 2026-11-24 11:43: **Nutzer hat die sechs Dienste über „Beenden" gestoppt** (Log zeigt je Dienst
  `Stop-Service -Force | Set-Service -StartupType Disabled`, 11:43:07–11:43:10). Ist-Stand geprüft:
  alle sechs `Stopped` + `Disabled` (`ASUSOptimization`, `AsusAppService`, `ASUSSoftwareManager`,
  `ASUSSwitch`, `ASUSSystemAnalysis`, `ASUSSystemDiagnosis`), `services_disabled = 1`,
  `charge_limit = 80`. Weiter aktiv: `AsusPTPService` (Touchpad, absichtlich nicht in der Liste) und
  `AsusSurvey.exe` (PID 12744, Telemetrie, nicht akkurelevant). Nächster Schritt: Shutdown/Sleep-Test.
- 2026-11-24 (Nachmittag): **Beide Sidebar-Gadgets repariert und ausgebaut.**
  - `xDSH_Costs\gadget\DeepSeekCosts.gadget` (130×57): Token fehlte. Neu `sync-token.ps1` holt den
    Web-Session-Token selbst aus der Local-Storage-LevelDB des Browsers (FileShare.ReadWrite, Wertform
    `{"value":"…","__version":"0"}`, Prüfung gegen `get_user_summary`); Aufruf nur bei fehlendem oder
    abgelehntem Token. Getestet: Datei gelöscht → Sidebar neu → Datei wieder da, `refresh ok`.
  - `xOpenCode_Costs\gadget\OpenCodeGo.gadget` (130×136): vierte Zeile **Credits links / Kosten rechts**
    (zwei vorpositionierte Textobjekte je Spalte, weil `x` nach dem Anlegen nicht änderbar ist), darunter
    **Stunden-Diagramm**. Neu `chart.ps1` zeichnet 24 Balken als PNG (`chartA/B.png` abwechselnd, weil die
    Sidebar Bilder cached), Achse 06–20 Uhr als **Textelemente** (im Bild wäre sie hochskaliert und unscharf).
  Beim Überfahren eines Balkens erscheinen unter der Achse Uhrzeit und Betrag; ohne Maus bleibt die Zeile
  leer (die Engine ignoriert einen leeren String, ein Leerzeichen leert das Feld).
    Neu `sync-key.py` holt den Go-Schlüssel aus `opencode.db` (Tabelle `credential`,
    `integration_id='opencode-go'`) nach `~\.config\opencode\go-usage.key`.
  - Erkenntnis: `addTextObject`-Größen sind **Pixel**, nicht Punkt; Consolas rendert die Blockzeichen
    unterschiedlich breit (6,57 gegen 4,95 px) → Balken aus Zeichen scheiden aus.
  - Sicherungen: `E:\Sicherheit\!Windows_11\Widget\{DeepSeekCosts,OpenCodeGo}.gadget` (ZIP, **ohne Datum**,
    neue Sicherung überschreibt). Nach jeder Gadget-Änderung: Sidebar beenden, `ClearMyTracksByProcess 8`,
    Sidebar starten — sonst zeigt sie die alte Fassung.
- 2026-11-24: **`opencode.jsonc`**: `agent.build` = Modell + `variant: high`, zusätzlich
  `providers.opencode-go.models.deepseek-v4.1-flash.settings.reasoningEffort: high`. Die Leiste zeigt in
  neuen Sitzungen „High"; eine selbst gewählte Stufe sticht die Vorgabe.
- 2026-11-24: **Preismechanik belegt**: Die Cost-Spalte der Console entspricht den DeepSeek-Preisen
  (Peak 0,30/0,006/1,20 · Nebenzeit 0,15/0,003/0,60 je 1M); das Go-Kontingent verbraucht **60 %** davon
  (Meter 3,7762 gegen Cost 6,2879 = 0,6006, über alle 1.929 Requests nachgerechnet). Monatslimit Flash
  $100 = Meter $60; V4 Pro nur $15. Peak = Mo–Fr 06–10 und 01–04 UTC.
- 2026-11-24: **Ursache der Kosten spitze 09 Uhr lokal** (1,07 USD): 253 Requests aus fünf parallelen
  Sitzungen (UTTranslator_03, LoloChat_02/03, UTTranslator_04, 01_Helfer), zwei Einzelanfragen mit
  803.989/791.027 frischen Input-Token bei 640 Cache-Treffern, und Peak-Zeit (2× Preis).

- 2026-11-25: **G-Helper-Config gegen die Wiki-Seite „Power user settings" abgeglichen (nur lesend).**
  Von den optionalen Schlüsseln der Seite ist genau **einer** gesetzt: `clamshell_default_lid_action: 3`
  (= Herunterfahren beim Zuklappen, sobald Clamshell aus ist) — vom Nutzer am 25.11. **als Absicht
  bestätigt**, bleibt so. `cpu_temp_1: 96` ist **inaktiv**: Der Regler steht auf „Default", die Anzeige
  nennt 95 °C — der 96er-Wert ist nur ein gespeicherter Alt-Wert (25.11. im UI bestätigt).
  Ergebnis: **keine Änderung nötig**.
  Empfehlungen (nicht ausgeführt): `reapply_time: 30` nur bei zurückfallendem AMD-Limit,
  `usbc_profile` nur bei USB-C-Laden (Nutzer lädt am runden Stecker → entfällt). Für dieses Gerät gegenstandslos: XG-Mobile-, AnimeMatrix-,
  Tablet- und `stop_ac`-Schlüssel.
- 2026-11-25: **Akkulimit-Problem gelöst** (Nutzerbestätigung): ASUS-Dienste über
  *Extra → Beenden* gestoppt, danach hält das Limit; Screenshot zeigt „ASUS Dienste laufen: 0".
- 2026-11-26: **OpenCode-Issues: MCP-Leak gemeldet.** 👍 bei **#50633** (Tray + sauberes Beenden des
  Dienstes, Windows) und **#52965** (doppelte MCP-Server). Kommentar mit Windows-Datenpunkt in
  **#52965**: 12 × `uv run … blender-mcp` → 12 × `blender-mcp.exe` + 12 `conhost`, 405 MB, Parent
  `opencode-cli.exe` (Desktop 2.4.2); Nebeneffekt: laufendes `uv.exe` blockiert `winget upgrade
  astral-sh.uv` (0x8a150003). Link: <https://github.com/anomalyco/opencode/issues/52965#issuecomment-7190781086>.
  Verwandt und offen: #63336 (Leak pro Sitzung), #37844, #53068, #66454 (V2 `/api/vcs` startet alle
  MCP-Server je Projekt). Eigene Beobachtung: `opencode-beenden.ps1` deckt `uv.exe`/`blender-mcp.exe`
  nicht ab — Ergänzung angeboten, vom Nutzer nicht gewünscht.
- 2026-11-26: **UniGetUI aufgeräumt:** Npm war rot wegen `glab@1.0.2` (am 30.05.2026 aus npm entfernt →
  `ENOVERSIONS` bei `npm outdated -g`); Paket entfernt, Abfrage läuft wieder. PowerShell 5.x rot wegen
  defektem `PowerShellGet` 1.0.0.1 (PSModule.psm1 aus 2.x, `Telemetry`-Typ fehlt → `TypeNotFound` in
  `$Error`); `Microsoft.PowerShell.PSResourceGet` 1.3.1 nachinstalliert (PSModulePath zeigt auf
  `D:\Dokumente`). Quelle „PowerShell 5.x" in UniGetUI deaktiviert (`DisabledManagers.json`).
- 2026-11-25 18:50: **Bug in der Geld-Zeile behoben:** `setMoney()` leerte das nicht benutzte der beiden
  vorpositionierten Textobjekte mit `""` — die Engine ignoriert leere Strings, also blieb der alte Betrag
  stehen und überlappte den neuen (Screenshot: „Kosten" doppelt). Jetzt wird mit `" "` geleert (gleiche
  Mechanik wie die Hover-Zeile). Ursache des Sichtbarwerdens: Wechsel von schmalem Wert (`$2.42`) auf
  breiten (`$19.90`), also Objekt 0 → Objekt 1. **Vom Nutzer per Screenshot bestätigt** ($10.14, keine
  Überlappung).
- 2026-11-25: **Ampel strenger + klickbar.** Gelb jetzt auch bei **offenem Go-Vorfall**, selbst wenn der
  Dienst schon wieder „operational" meldet (Nachbeobachtung) — live bestätigt: `lamp=yellow`,
  `text=langsam 16m` bei `go=operational`. Klick auf die Statuszeile (ab y = 127) öffnet
  `https://status.opencode.ai/`, jeder andere Klick die Console. Synthetische Klicks (`mouse_event`)
  erreichen das Gadget nicht — **echter Klick vom Nutzer am 25.11. bestätigt**, Statuszeile öffnet
  die Statusseite korrekt.
- 2026-11-25: **Ampel-Takt auf Variante B umgestellt:** `status.ps1` läuft jetzt **in** `chart.ps1`
  (jede Minute, kein zusätzlicher Prozess) und **vor** dem Schlüssel-Check — geprüft, dass die
  Statusdatei auch bei fehlendem Go-Schlüssel aktualisiert wird (`chart.ps1` endet dann mit Exit 1,
  `status.json` ist trotzdem frisch). `status.ps1` hat kein `exit` mehr (würde den Aufrufer beenden).
  Gemessen: Statusdatei 11:13:48 und 11:14:50, also minütlich. Skill `sidebar-gadget` um die Regel
  ergänzt und gespiegelt.
- 2026-11-25: **Skill `sidebar-gadget` angelegt** (`~\.dsh\skills\sidebar-gadget\`, Masterkopie in
  `!Wichtiges\Meine _Skills\dsh_global`): Maße (130 px breit, OpenCodeGo 150 / DeepSeekCosts 57 hoch,
  Radius 6, 1 px Rand), alle Koordinaten und Schriften der Anzeige, die sieben Engine-Fallstricke
  (ES3/kein JSON.parse, Leerstring ignoriert, x/y unveränderlich, Bild-Cache, WinHttp/MSXML,
  PowerShell 5.1 statt 7, `$MODEL`/`$model` kollidieren), Arbeitsablauf inkl. Sidebar-Neustart und
  Screenshot-Prüfung, Vorlage für neue Gadgets. Testwerkzeug `scripts\capture-gadget.ps1`.
  Skill-Lint: 31 Skills, 0 Fehler, 0 Warnungen.
- 2026-11-25: **Statuszeile im Gadget `OpenCodeGo`** (130 × 150): unten links „Status", daneben drei
  LEDs grün/gelb/rot. Neu `status.ps1` liest `https://status.opencode.ai/api/status` (öffentlich, kein
  Schlüssel, 88 KB) und schreibt `src\status.json`. **Takt seit 25.11. abends jede Minute** (in
  `chart.ps1` eingehängt, siehe Eintrag oben); **streng seit 25.11.**: `go` **und**
  `deepseek-v4.1-flash` operational **und kein offener Go-Vorfall** → grün, `degraded` **oder** offener
  Vorfall → gelb, `outage` → rot, Daten > 10 min alt oder Abruf tot → keine LED.
  Verifiziert per Screenshot: grün (echter Zustand) und gelb (erzwungen und live);
  rot und „veraltet" per Test-JSON geprüft. Hintergründe auf 150 px neu erzeugt, Sicherung als ZIP
  erneuert. Fallstrick: `$MODEL` und `$model` sind in PowerShell **dieselbe** Variable —
  der Modellname wurde still zu „unknown"; jetzt `$MODEL_ID`/`$modelStatus`.
- 2026-11-25 10:40: **Statusseite ausgewertet** (`/api/status`): Gesamt degraded seit 15.10. (Console).
  Go ist degraded **allein wegen `deepseek-v4.1-flash`** (TTFT 6,7 s); die übrigen Go-Modelle operational
  (3,5–6,0 s), derselbe DeepSeek über Pay-as-you-go operational mit 5,8 s. Go letzte 7 Tage: 30 Vorfälle,
  15,6 h; davon DeepSeek 7 Vorfälle / 3,7 h (24 %). 30 Tage: 10 Vorfälle, Median 4 min, längster 120 min
  (25.11. 08:19–10:19), danach offener Vorfall ab 10:36. Ausfallzeit-Rang 7 Tage: glm-5.3 5,2 h ·
  DeepSeek 3,7 h · gpt-6-luna 3,4 h · mimo 1,7 h. Keine Ursachenangaben zu den DeepSeek-Vorfällen.
- 2026-11-25 10:19–10:22: **Lasttest mit Temperaturmessung abgeschlossen** (3:23 min 4K-x265,
  7,0 fps). Werte aus PrintWindow-Schnappschüssen des G-Helper-Fensters (kein UI-Automation-Zugriff):
  CPU 73 °C → 81 → 80 → 81 °C, Lüfter 3400 → 3600 → 4300 → 4300 RPM, GPU konstant 47 °C, Modus
  durchgehend „Turbo + 85 W". Plateau ~14 °C unter dem 95-°C-Limit ⇒ keine thermische Drosselung,
  kein Hinweis auf zurückfallendes SPL ⇒ **`reapply_time` wird nicht gesetzt**. Das G-Helper-Log
  schreibt seit 10:00:55 überhaupt keine Zeilen mehr (auch nicht bei offenem Fenster), daher keine
  Watt-Werte; UI-Automation bleibt gesperrt (Absturz 09:23:19 durch UIA-Elementabfragen).
- 2026-11-25 (Lasttest, lesend): **4K-x265-Konvertierung als Dauerlast** auf „Van Helsing (2004).mp4"
  (3840×2160, 8,7 GB, 2 h 11 min). Zwei Läufe: 9,5 min + 6,3 min, `ffmpeg -c:v libx265 -preset medium
  -f null` (keine Ausgabedatei). Ergebnis: 8,2–8,5 fps, nach Anlauf **85–90 % Auslastung** über 16 Kerne,
  Turbo-Limits beim Start 85/85/85 W · 95 °C, keine Drosselung erkennbar. **Nicht messbar:** Takt/Watt/
  Temperatur unter Last — `AsusHWMonitorWMI` verlangt Admin, UIA sieht das erhöht laufende G-Helper-Fenster
  nicht, Windows-Zähler liefern nur Nominaltakt 2501 MHz. Erster Lauf: `Export-Counter`-Fehler, Zählerdaten
  verloren (ffmpeg-Log blieb). `reapply_time` bleibt ungesetzt; Nachweis bräuchte „Limits lesen" während
  der Last. Rechengröße für echte Konvertierung: 0,355× Echtzeit → ~6,2 h auf der CPU.
- 2026-11-25 06:49 (lesend geprüft): ASUS-Dienste nach dem Reboot **weiterhin** gestoppt und
  `Disabled` (6 von 7; `AsusPTPService` läuft), `services_disabled = 1` in der Config erhalten,
  `charge_limit = 70`, Akku 70 % am Netz (`BatteryStatus 2`). `stop_ac` und `services_skip` sind
  **nicht** gesetzt. Dauerhaftigkeit über Shutdown/Sleep weiterhin offen.
- 2026-11-24 (Reddit): **Beitrag in r/opencode veröffentlicht** —
  <https://www.reddit.com/r/opencode/comments/1y4g0f7/> · Account `Even_Command_5636` · 15:23 UTC.
  Inhalt: eigene Messung aus `~/.local/share/opencode/opencode.db` (`session_message`,
  `time.firstToken - time.created`), gleiches Modell `deepseek-v4.1-flash` über `opencode-go`:
  23.11. n=1.062 · median 4,9 s · p90 18,6 s · p99 53,7 s · max 81,8 s · >60 s 8 (0,8 %);
  24.11. n=1.296 · median 7,4 s · p90 23,0 s · p99 **111,0 s** · max **138,5 s** · >60 s **36 (2,8 %)**.
  Vergleich `deepseek/deepseek-flash` heute (offizielle API, gleiche App): n=219 · median 4,6 s · p99 7,3 s · max 9,1 s.
  Statusseite 15:17 UTC: degraded, „slow responses" seit 14:10 UTC offen; Tagesstörungen Go 08:52–09:55,
  Upstream 09:50–12:21, Free 11:00–11:56, Go 13:13–13:24, Pay-as-you-go 00:03–02:19.
  **Fallstrick:** Neue Reddit-Submit-UI (Markdown-Editor) scheitert bei `fill` — Text erscheint im
  Accessibility-Baum, ist aber nicht im contenteditable-Node → „Der Beitragstext konnte nicht verarbeitet werden".
  Gepostet über `old.reddit.com/r/opencode/submit` (`text`-Tab, `textarea[name="text"]`), Newlines korrekt.

## Repo

- https://github.com/immerzu/mkv2mp4 (main), Release v3.02.
- Vor dem Push geprueft: keine IP-, Benutzer- oder lokalen Pfadangaben in den Dateien.

## Offene Aufgaben

1. **Tray:** Feature existiert nur als offener Request **#58035** („close-to-tray option", seit
   22.10.2026; Bot: „maintainers will consider it", Autor bietet v2-Portierung an). Vorgänger
   #18134/#27463/#35775/#42349 geschlossen ohne Lösung; v1-PR #41520 und Tray-Companion-PR #52365
   geschlossen; #60428/#61256/#58516 als Duplikat zu. Mit Bordmitteln nicht umschaltbar;
   Alternative: Fenster **minimieren**.
2. **OpenCode beobachten:** #64866 (GUI-Plugins unter Windows), #65069 (Fertig-Signal bei Shell-Job).
3. **Feiertagsplan 2028** für die Peak-Erkennung des Gadgets ergänzen.
4. **Aufräum-Entscheidungen:** zwei `opencode.jsonc.bak-*`; Plugin `xc-costs` (installiert, deaktiviert).
5. ~~**`F:\001_Coding_Projekte\_CacheTest`**~~ — am 26.11.2026 geprüft: **existiert nicht mehr**, erledigt.
6. ~~**G-Helper #6373**~~ — **2026-11-25 gelöst und vom Nutzer bestätigt:** Die ASUS-Dienste
   im Programm über *Extra → Beenden* gestoppt; seither hält das Akkulimit (heute 06:49: 70 %,
   `BatteryStatus 2`; Dienste nach dem Reboot weiter `Stopped` + `Disabled`). `stop_ac` ist damit
   **unnötig** — der eingebaute Button stoppt die sechs AC-Dienste selbst. Kein Shutdown-Test mehr
   erforderlich; nur beobachten, ob ASUS-Dienste nach einem großen Windows-Update wieder auftauchen.
7. ~~**Gadget `OpenCodeGo`: Takt von `chart.ps1`**~~ — entschieden: **jede Minute** bleibt, weil die
   Ampel minütlich aktualisieren soll (Variante B, siehe Erledigt-Eintrag).
8. **`uv` aktualisieren:** `winget upgrade astral-sh.uv` scheitert, solange OpenCode läuft — die 12
   MCP-Kinder halten `uv.exe` im WinGet-Ordner offen (`0x8a150003`). Ablauf: OpenCode vollständig
   beenden (`werkzeuge\opencode-beenden\`), dann `winget upgrade astral-sh.uv`, danach OpenCode starten.
9. **UniGetUI/PowerShell 5.x:** Quelle deaktiviert (`DisabledManagers.json`), Meldung damit erledigt.
   Die defekte `PowerShellGet` 1.0.0.1 in `C:\Program Files` bliebe nur mit Adminrechten reparierbar
   (offizielles 1.0.0.1-Paket, Sicherung vorhanden) — optional.
10. **Kodi-Spulen beobachten:** Bleibt bei 21.3. Fixes für `ReleaseOutputBuffer`/SPS-PPS erst im
    23.0-Zweig (Backports #30118/#30364 in 22.0-RC2), dort blockiert der **offene** Bug #29057 den
    Codec-Neuaufbau (`InstanceGuard locked`). Kommentar veröffentlicht. Nächster Anlass: Antwort in
    #29057 oder ein 22.0 final. Keine Einstellung behebt das.
11. **Tablet-WLAN-Debugging:** Am Gerät prüfen (Entwickleroptionen → Debugging über WLAN, „IP-Adresse &
    Port"). Aktueller Port ist unbekannt, alte Angabe `192.168.1.39:46849` funktioniert nicht mehr.

## Entscheidungen

- **Gerätetests (Stand 25.11.2026, siehe `~\.dsh\AGENTS.md`):** freigegeben sind **ingo** und **alice**;
  ist ingo nicht erreichbar, ohne Rückfrage **alice** oder **bernd**; `tablette` und `Inge` nur auf
  ausdrückliche Nennung. Immer datenbewahrend (`install -r`), Serials vorher mit `adb devices -l`.
- **G-Helper nur lesen** (Nutzer ändert selbst); keine Fremdplugins ohne Prüfung; keine Eingriffe in
  Bildschirmsperre/Rotation; kein `adb shell monkey`; keine UI-Automation gegen G-Helper (Absturz
  25.11. 09:23).

## Nächster Schritt

Kodi: nichts mehr ändern — 21.3 bleibt, Einstellungen stehen, Sicherung liegt. Beobachten: Antwort in
#29057 bzw. ein 22.0 final (dann wäre ein neuer Seek-Test sinnvoll).

Danach wie bisher: `uv`-Update bei geschlossenem OpenCode (Punkt 8), Tray-Befund abwarten,
OpenCode-Issues #64866/#65069 sowie der MCP-Leak (#52965/#63336) beobachten.

## Belege (26.11.2026)

- Projekt: `git ls-files` 79 Dateien · 0,67 MB · `memory/` 59 `.md` (58 Notizen + Index, keine toten Links)
  · Skill-Lint 31 Skills, 0 Fehler, 0 Warnungen.
- Aufräumen: `.playwright-mcp/` geleert (93 Sitzungsdateien, 1,3 MB), `_CacheTest` nicht mehr vorhanden,
  `.reasonix/` (4,1 MB) und `_analyse/` (2,5 MB) bewusst behalten.




