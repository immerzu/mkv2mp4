using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace Mkv2Mp4
{
    internal enum JobStatus { Wartet, Bereit, Aktiv, Pruefung, Fertig, Fehler, Vorhanden, Abgebrochen, Auswahl }

    // Eine Spur der Quelldatei mit Kompatibilitaetsbewertung fuer MP4.
    internal sealed class Spur : INotifyPropertyChanged
    {
        private bool _ausgewaehlt;
        private string _spracheCode;
        private string _titel;
        private bool _standard;

        public string Typ { get; set; }          // video, audio, subtitle, attachment, data
        public int TypNr { get; set; }           // Index innerhalb des Typs (0,1,2 ...)
        public string Bezeichnung { get; set; }  // "Video 1", "Audio 2", "Untertitel 1"
        public string Codec { get; set; }
        public string Details { get; set; }      // Auflösung/FPS bzw. Kanäle/Bitrate
        public string Sprache { get { return Helfer.SpracheName(_spracheCode); } }  // z. B. "Deutsch"
        public string SpracheCode
        {
            get { return _spracheCode; }
            set
            {
                if (_spracheCode == value) return;
                _spracheCode = value;
                Melde("SpracheCode");
                Melde("Sprache");
            }
        }
        public string Titel
        {
            get { return _titel; }
            set
            {
                if (_titel == value) return;
                _titel = value;
                Melde("Titel");
            }
        }
        public bool Standard
        {
            get { return _standard; }
            set
            {
                if (_standard == value) return;
                _standard = value;
                Melde("Standard");
            }
        }
        // Zusaetzliche Audiodatei (null = Spur der Videodatei selbst) und der absolute
        // Streamindex in dieser Datei. TypNr bleibt der Index innerhalb des Typs.
        public string Datei { get; set; }
        public int DateiIndex { get; set; }
        public double Dauer { get; set; }        // Laufzeit der Spur in Sekunden (0 = unbekannt)
        // Rohwerte aus der ersten ffprobe-Abfrage (fuer die 23,9-Hz-Pruefung ohne weitere Probe).
        public string RFrameRate { get; set; }
        public string AvgFrameRate { get; set; }
        public string TimeBase { get; set; }
        public bool Angehaengt { get; set; }     // Titelbild/Cover (disposition attached_pic), keine Hauptvideospur
        // Zustand der externen Datei bei der Auswahl (Aenderungserkennung vor dem Lauf).
        public long ExternGroesse { get; set; }
        public DateTime ExternMtime { get; set; }
        // Zeitversatz in Millisekunden (positiv oder negativ); nur fuer externe Tonspuren.
        public int VersatzMs { get; set; }
        public string VersatzText { get; set; }

        public bool Extern { get { return !string.IsNullOrEmpty(Datei); } }
        public bool Bearbeitbar { get { return Extern && Typ == "audio"; } }
        public Visibility BearbeitenSichtbar { get { return Bearbeitbar ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility AnzeigeSichtbar { get { return Bearbeitbar ? Visibility.Collapsed : Visibility.Visible; } }
        public string HerkunftText
        {
            get { return Extern ? Path.GetFileName(Datei) : Texte.Hauptdatei; }
        }
        public string DauerText
        {
            get
            {
                if (Dauer <= 0) return "-";
                TimeSpan t = TimeSpan.FromSeconds(Dauer);
                return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"mm\:ss");
            }
        }
        // Erzwungene Untertitel (disposition:forced) - unabhaengig von Standard/default.
        public bool Forced { get; set; }
        // Spurtitel deutet auf erzwungene Untertitel, ohne nachgewiesene Forced-Kennzeichnung.
        public bool ForcedVerdacht { get; set; }
        // Textuntertitel, der fuer MP4 nach mov_text konvertiert werden muss (nur forced).
        public bool Konvertieren { get; set; }
        public bool Kompatibel { get; set; }
        public bool Ignorierbar { get; set; }   // technischer Zusatzstrom (z. B. timed_id3), blockiert nicht
        public string Grund { get; set; }        // bei inkompatibel: konkreter Grund
        private bool _extrahieren;

        // Untertitel optional als eigene Datei speichern (nur Untertitelspuren).
        public bool Extrahieren
        {
            get { return _extrahieren; }
            set
            {
                if (_extrahieren == value) return;
                _extrahieren = value;
                PropertyChangedEventHandler h = PropertyChanged;
                if (h != null) h(this, new PropertyChangedEventArgs("Extrahieren"));
            }
        }

        public bool KannExtrahieren { get { return Typ == "subtitle" && !string.Equals(Codec, "dvd_subtitle", StringComparison.OrdinalIgnoreCase); } }
        public Visibility ExtrahierenSichtbar { get { return Typ == "subtitle" ? Visibility.Visible : Visibility.Hidden; } }

        public bool Ausgewaehlt
        {
            get { return _ausgewaehlt; }
            set
            {
                if (_ausgewaehlt == value) return;
                _ausgewaehlt = value;
                PropertyChangedEventHandler h = PropertyChanged;
                if (h != null) h(this, new PropertyChangedEventArgs("Ausgewaehlt"));
            }
        }

        public string KompatibilitaetText
        {
            get { return Kompatibel ? Texte.KompatibelText : Texte.InkompatibelText(Grund); }
        }

        public Brush ZeilenFarbe
        {
            get { return Kompatibel ? Helfer.Text : Helfer.Rot; }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public override string ToString() { return Bezeichnung ?? ""; }

        // Unabhaengige Arbeitskopie (fuer Dialog-Arbeitslisten und Analyse-Cache).
        public Spur Kopie()
        {
            Spur k = new Spur();
            k.Typ = Typ;
            k.TypNr = TypNr;
            k.Bezeichnung = Bezeichnung;
            k.Codec = Codec;
            k.Details = Details;
            k.SpracheCode = SpracheCode;
            k.Titel = Titel;
            k.Standard = Standard;
            k.Forced = Forced;
            k.ForcedVerdacht = ForcedVerdacht;
            k.Konvertieren = Konvertieren;
            k.Kompatibel = Kompatibel;
            k.Ignorierbar = Ignorierbar;
            k.Grund = Grund;
            k.Datei = Datei;
            k.DateiIndex = DateiIndex;
            k.Dauer = Dauer;
            k.RFrameRate = RFrameRate;
            k.AvgFrameRate = AvgFrameRate;
            k.TimeBase = TimeBase;
            k.Angehaengt = Angehaengt;
            k.ExternGroesse = ExternGroesse;
            k.ExternMtime = ExternMtime;
            k.VersatzMs = VersatzMs;
            k.VersatzText = VersatzMs != 0 ? VersatzMs.ToString(CultureInfo.InvariantCulture) : "";
            k.Ausgewaehlt = Ausgewaehlt;
            k.Extrahieren = Extrahieren;
            return k;
        }

        private void Melde(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }


    // Alle sichtbaren Texte: deutsch bei deutscher Windows-Sprache, sonst englisch.
    // Mit "-sprache de|en" übersteuerbar.
    internal static class Texte
    {
        private static string _sprache;

        public static bool Setze(string sprache)
        {
            if (string.Equals(sprache, "de", StringComparison.OrdinalIgnoreCase)) { _sprache = "de"; return true; }
            if (string.Equals(sprache, "en", StringComparison.OrdinalIgnoreCase)) { _sprache = "en"; return true; }
            return false;
        }

        public static bool De
        {
            get
            {
                if (_sprache != null) return _sprache == "de";
                return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
            }
        }

        public static string W(string de, string en) { return De ? de : en; }

        public static string Titel { get { return "MKV → MP4 Converter"; } }
        public static string Quelle { get { return W("Quelle:", "Source:"); } }
        public static string Ziel { get { return W("Ziel:", "Target:"); } }
        public static string Durchsuchen { get { return W("Durchsuchen …", "Browse …"); } }
        public static string Unterordner { get { return W("Unterordner", "Subfolders"); } }
        public static string Parallel { get { return W("Parallele Prozesse:", "Parallel jobs:"); } }
        public static string NeuEinlesen { get { return W("Neu einlesen", "Rescan"); } }
        public static string MkvKopf { get { return Header("Quelldateien (MKV/MP4/TS)", "Source files (MKV/MP4/TS)"); } }
        public static string Mp4Kopf { get { return Header("MP4 – Zieldateien", "MP4 – output files"); } }
        public static string SpalteName { get { return W("Dateiname", "File name"); } }
        public static string SpalteGroesse { get { return W("Größe", "Size"); } }
        public static string SpalteFortschritt { get { return W("Fortschritt", "Progress"); } }
        public static string SpalteStatus { get { return W("Status", "Status"); } }
        public static string GesamtKurz { get { return W("Gesamt:", "Total:"); } }
        public static string Start { get { return W("Start", "Start"); } }
        public static string Pause { get { return W("Pause", "Pause"); } }
        public static string Fortsetzen { get { return W("Fortsetzen", "Resume"); } }
        public static string Abbruch { get { return W("Abbruch", "Cancel"); } }
        public static string Bereit { get { return W("Bereit.", "Ready."); } }
        public static string ProzentNull { get { return "0 %"; } }

        public static string Header(string de, string en) { return De ? de : en; }
        public static string MitAnzahl(string kopf, int n) { return kopf + " (" + n + ")"; }

        public static string OrdnerWaehlen { get { return W("Ordner wählen", "Choose folder"); } }
        public static string DateienWaehlen { get { return W("Videodateien auswählen", "Select video files"); } }
        public static string MkvFilter { get { return W("Videodateien (*.mkv;*.mp4;*.ts)|*.mkv;*.mp4;*.ts|Alle Dateien (*.*)|*.*", "Video files (*.mkv;*.mp4;*.ts)|*.mkv;*.mp4;*.ts|All files (*.*)|*.*"); } }
        public static string Hinzugefuegt(int n) { return De ? n + " Datei(en) hinzugefügt." : n + " file(s) added."; }
        public static string NichtsHinzugefuegt { get { return W("Keine neuen Dateien hinzugefügt.", "No new files added."); } }

    public static string Entfernt(int n) { return De ? n + " Datei(en) aus der Liste entfernt." : n + " file(s) removed from the list."; }
    public static string EntferntGeschuetzt(int n)
    {
        return De ? n + " Datei(en) laufen gerade und wurden nicht entfernt."
                  : n + " file(s) are running and were not removed.";
    }

        public static string QuellordnerFehlt { get { return W("Quellordner nicht erreichbar.", "Source folder not reachable."); } }
        public static string EinleseFehler(string msg) { return W("Fehler beim Einlesen: ", "Scan error: ") + msg; }
        public static string KeineMkv { get { return W("Keine MKV-/MP4-/TS-Dateien gefunden.", "No MKV/MP4/TS files found."); } }
        public static string Eingelesen(int n) { return De ? n + " Datei(en) eingelesen." : n + " file(s) loaded."; }
        public static string EinlesenLaeuft { get { return W("Einlesen laeuft - bitte warten ...", "Scanning - please wait ..."); } }

        // Kopf-/Titelleisten-Zaehler, z. B. "5 Dateien eingelesen - 3 MP4-Dateien umgewandelt".
        // bug = Anzahl der Dateien mit erkanntem 23,9-Hz-Bug (Zeitstempel-Rasterfehler).
        public static string Zaehler(int dateien, int mp4, int bug)
        {
            string text;
            if (De)
                text = (dateien == 1 ? "1 Datei eingelesen" : dateien + " Dateien eingelesen")
                     + " - "
                     + (mp4 == 1 ? "1 MP4-Datei umgewandelt" : mp4 + " MP4-Dateien umgewandelt");
            else
                text = (dateien == 1 ? "1 file loaded" : dateien + " files loaded")
                     + " - "
                     + (mp4 == 1 ? "1 MP4 file converted" : mp4 + " MP4 files converted");
            if (bug > 0) text += De ? " · " + bug + " mit 23,9-Hz-Bug" : " · " + bug + " with 23.9 Hz bug";
            return text;
        }

        // 23,9-Hz-Bug (Zeitstempel-Rasterfehler): Inhalt mit einer Standardrate (z. B. 23,976 fps),
        // dessen Paket-Zeitstempel in einem groeberen Raster (z. B. 30 fps) liegen.
        private static string FpsText(double fps)
        {
            return fps.ToString("0.###", CultureInfo.CurrentCulture);
        }
        public static string BugHinweis(int p, int q, double rasterFps)
        {
            string ziel = FpsText((double)p / q);
            string raster = Math.Round(rasterFps).ToString("0", CultureInfo.CurrentCulture);
            return W("23,9-Hz-Bug: " + ziel + " fps Inhalt im " + raster + "-fps-Zeitstempelraster – Zeitstempel werden beim Umpacken auf " + ziel + " fps korrigiert.",
                     "23.9 Hz bug: " + ziel + " fps content in a " + raster + " fps timestamp grid – timestamps are corrected to " + ziel + " fps while remuxing.");
        }
        public static string BugHinweisNachEinlesen(int n, string namen)
        {
            string text = n == 1
                ? W(" – 1 Datei mit 23,9-Hz-Bug", " – 1 file with 23.9 Hz bug")
                : W(" – " + n + " Dateien mit 23,9-Hz-Bug", " – " + n + " files with 23.9 Hz bug");
            return text + (string.IsNullOrEmpty(namen) ? "" : ": " + namen);
        }
        public static string BugProtokoll(string name, int p, int q, double avgFps, double rasterFps)
        {
            string ziel = FpsText((double)p / q);
            string avg = FpsText(avgFps);
            string raster = Math.Round(rasterFps).ToString("0", CultureInfo.CurrentCulture);
            return W("23,9-Hz-Bug erkannt: " + name + ": " + ziel + " fps Inhalt (gemessen " + avg + " fps), Zeitstempel im " + raster + "-fps-Raster. "
                     + "Beim Umpacken werden die Zeitstempel auf " + ziel + " fps (" + p + "/" + q + ") korrigiert (Stream Copy, Videodaten unveraendert).",
                     "23.9 Hz bug detected: " + name + ": " + ziel + " fps content (measured " + avg + " fps), timestamps in a " + raster + " fps grid. "
                     + "Timestamps are corrected to " + ziel + " fps (" + p + "/" + q + ") while remuxing (stream copy, video data unchanged).");
        }
        public static string ZeitstempelKorrigiert(string name, string zielName, int p, int q)
        {
            return W("Zeitstempel korrigiert: " + name + " -> " + zielName + " auf " + p + "/" + q + " fps (Stream Copy, Videodaten unveraendert).",
                     "Timestamps corrected: " + name + " -> " + zielName + " to " + p + "/" + q + " fps (stream copy, video data unchanged).");
        }
        public static string Mp4FpsModFehlt
        {
            get { return W("mp4fpsmod nicht gefunden (PATH und Programmordner geprüft) – Zeitstempel können nicht korrigiert werden.",
                           "mp4fpsmod not found (PATH and program folder checked) – timestamps cannot be corrected."); }
        }
        public static string Mp4FpsModFehler(string grund)
        {
            return W("mp4fpsmod fehlgeschlagen: " + grund, "mp4fpsmod failed: " + grund);
        }
        public static string BugKurz { get { return W("23,9-Hz-Bug", "23.9 Hz bug"); } }
        public static string OkKurz { get { return "OK"; } }
        public static string UngeprueftKurz { get { return W("23,9-Hz ungeprüft", "23.9 Hz unchecked"); } }
        public static string ZeitNichtPruefbar { get { return W("23,9-Hz-Prüfung nicht abschließend möglich (zu wenige Video-Zeitstempel oder fehlende Metadaten) – kein OK-Nachweis.", "23.9 Hz check could not be completed (too few video timestamps or missing metadata) – not verified OK."); } }
        public static string Mp4NichtBestaetigt { get { return W("MP4 ohne bestätigten 23,9-Hz-Rasterfehler – keine Konvertierung/Reparatur freigegeben.", "MP4 without confirmed 23.9 Hz grid defect – conversion/repair not approved."); } }
        public static string BugDialogTitel { get { return W("23,9-Hz-Bug erkannt", "23.9 Hz bug detected"); } }
        public static string BugDialogText(List<string> namen, int inOrdnung)
        {
            StringBuilder b = new StringBuilder();
            b.Append(W("Folgende Dateien haben den 23,9-Hz-Bug und sollten korrigiert werden",
                       "The following files have the 23.9 Hz bug and should be corrected"));
            b.Append(W(" (Zeitstempel im groeberen Raster statt der Inhaltsrate, z. B. 30-fps-Raster bei 23,976 fps):",
                       " (timestamps in a coarser grid instead of the content rate, e.g. 30 fps grid at 23.976 fps):"));
            b.Append("\n\n");
            for (int i = 0; i < namen.Count; i++) b.Append("  \u2022 " + namen[i] + "\n");
            b.Append("\n");
            if (inOrdnung > 0)
                b.Append(W("In Ordnung (kein Bug): " + inOrdnung + " Datei(en).", "OK (no bug): " + inOrdnung + " file(s).") + "\n\n");
            b.Append(W("Die betroffenen Dateien werden beim Umpacken ohne Neukodierung korrigiert (Stream Copy).",
                       "The affected files are corrected while remuxing without re-encoding (stream copy)."));
            return b.ToString();
        }
        public static string OrdnerUebersprungen(int n)
        {
            return De ? " " + n + " Ordner ohne Zugriff übersprungen."
                      : " " + n + " folders skipped (no access).";
        }

        public static string StatistikGesamt(int n, string groesse)
        {
            return De ? "Gesamt: " + n + " Dateien / " + groesse : "Total: " + n + " files / " + groesse;
        }

        public static string Statistik(int art, int a, int b)
        {
            switch (art)
            {
                case 0: return W("Fertig: ", "Done: ") + a;
                case 1: return W("Aktiv: ", "Active: ") + a + "/" + b;
                case 2: return W("Wartend: ", "Pending: ") + a;
                default: return W("Fehler: ", "Errors: ") + a;
            }
        }

        public static string FfmpegFehlt { get { return W("ffmpeg/ffprobe nicht gefunden.", "ffmpeg/ffprobe not found."); } }
        public static string ZielFehlt(string msg) { return W("Zielordner nicht erreichbar: ", "Target folder not reachable: ") + msg; }
        public static string NichtsZuTun { get { return W("Nichts zu tun – alle Dateien sind fertig oder vorhanden.", "Nothing to do – all files are done or present."); } }
        public static string NichtsZuTunVorhanden(int n)
        {
            return De ? n + " Datei(en) sind bereits als MP4 vorhanden – nichts zu tun."
                      : n + " file(s) already exist as MP4 – nothing to do.";
        }
        public static string UeberschreibenFrage(int n)
        {
            return De ? n + " Datei(en) sind bereits als MP4 vorhanden.\n\nSollen sie überschrieben werden?"
                      : n + " file(s) already exist as MP4.\n\nOverwrite them?";
        }

        // Spurauswahl-Dialog
        public static string SpurenTitel { get { return W("Spuren auswählen", "Select tracks"); } }
        public static string SpurenWaehlen { get { return W("Tonspuren hinzufügen/ auswählen", "Add/ select audio tracks"); } }
        public static string HinweisVideoWaehlen
        {
            get { return W("Bitte wählen Sie zuerst eine Videodatei aus.", "Please select a video file first."); }
        }

        // Externe Audiodateien (FEATURE-046)
        public static string AudioHinzufuegen { get { return W("Audiodateien hinzufügen …", "Add audio files …"); } }
        public static string AudioEntfernen { get { return W("Hinzugefügte Spur entfernen", "Remove added track"); } }
        public static string AudioFilter
        {
            get
            {
                return W(
                    "Audiodateien (*.mkv;*.mka;*.mp4;*.m4a;*.mp3;*.aac;*.ac3;*.eac3;*.dts;*.flac;*.opus;*.ogg;*.wav;*.m4v;*.mov;*.ts;*.webm)|*.mkv;*.mka;*.mp4;*.m4a;*.mp3;*.aac;*.ac3;*.eac3;*.dts;*.flac;*.opus;*.ogg;*.wav;*.m4v;*.mov;*.ts;*.webm|Alle Dateien (*.*)|*.*",
                    "Audio files (*.mkv;*.mka;*.mp4;*.m4a;*.mp3;*.aac;*.ac3;*.eac3;*.dts;*.flac;*.opus;*.ogg;*.wav;*.m4v;*.mov;*.ts;*.webm)|*.mkv;*.mka;*.mp4;*.m4a;*.mp3;*.aac;*.ac3;*.eac3;*.dts;*.flac;*.opus;*.ogg;*.wav;*.m4v;*.mov;*.ts;*.webm|All files (*.*)|*.*");
            }
        }
        public static string SpalteHerkunft { get { return W("Herkunft", "Origin"); } }
        public static string SpalteTitel { get { return W("Titel", "Title"); } }
        public static string SpalteStandard { get { return W("Standard", "Default"); } }
        public static string SpalteLaufzeit { get { return W("Laufzeit", "Duration"); } }
        public static string SpalteVersatz { get { return W("Versatz (ms)", "Offset (ms)"); } }
        public static string Hauptdatei { get { return W("Hauptdatei", "Main file"); } }
        public static string Extern { get { return W("extern", "external"); } }
        public static string VersatzTip { get { return W("Zeitversatz in Millisekunden, z. B. 250 oder -250", "Time offset in milliseconds, e.g. 250 or -250"); } }
        public static string SprachCodeTip { get { return W("Sprachcode nach ISO 639-2, z. B. deu, eng, fra", "Language code per ISO 639-2, e.g. deu, eng, fra"); } }
        public static string VersatzUngueltig(string spur)
        {
            return W("Zeitversatz ungültig (ganze Millisekunden, z. B. 250 oder -250): " + spur,
                     "Invalid time offset (whole milliseconds, e.g. 250 or -250): " + spur);
        }
        public static string AudioKeineSpur(string datei)
        {
            return W("Keine Audiospur gefunden: " + System.IO.Path.GetFileName(datei),
                     "No audio track found: " + System.IO.Path.GetFileName(datei));
        }
        public static string AudioAnalyseFehler(string datei, string grund)
        {
            return W("Audiodatei nicht lesbar: " + System.IO.Path.GetFileName(datei) + (string.IsNullOrEmpty(grund) ? "" : " (" + grund + ")"),
                     "Audio file not readable: " + System.IO.Path.GetFileName(datei) + (string.IsNullOrEmpty(grund) ? "" : " (" + grund + ")"));
        }
        public static string AudioBereitsVorhanden(string datei, string spur)
        {
            return W("Bereits hinzugefügt: " + System.IO.Path.GetFileName(datei) + " – " + spur,
                     "Already added: " + System.IO.Path.GetFileName(datei) + " – " + spur);
        }
        public static string AudioIstQuelle
        {
            get { return W("Die Videodatei selbst kann nicht als zusätzliche Audiodatei dienen.", "The video file itself cannot be used as an additional audio file."); }
        }
        public static string AudioNichtsMarkiert
        {
            get { return W("Bitte zuerst eine hinzugefügte Audiospur in der Liste markieren.", "Select an added audio track in the list first."); }
        }
        public static string AudioHinzugefuegt(int n)
        {
            return W(n == 1 ? "1 Audiospur hinzugefügt." : n + " Audiospuren hinzugefügt.",
                     n == 1 ? "1 audio track added." : n + " audio tracks added.");
        }
        public static string AudioEntfernt(int n)
        {
            return W(n == 1 ? "1 hinzugefügte Audiospur entfernt." : n + " hinzugefügte Audiospuren entfernt.",
                     n == 1 ? "1 added audio track removed." : n + " added audio tracks removed.");
        }
        public static string ExternFehlt(string datei)
        {
            return W("Externe Audiodatei nicht gefunden: " + datei, "External audio file not found: " + datei);
        }
        public static string ExternGeaendert(string datei)
        {
            return W("Externe Audiodatei wurde seit der Auswahl geändert – bitte erneut hinzufügen: " + datei,
                     "External audio file changed since selection – please add it again: " + datei);
        }
        public static string ZielIstQuelle(string ziel, string quelle)
        {
            return W("Zieldatei ist gleichzeitig Quelldatei: " + ziel + " (Quelle: " + quelle
                     + "). Die Datei wird nicht überschrieben.",
                     "Target is also a source file: " + ziel + " (source: " + quelle
                     + "). The file will not be overwritten.");
        }
        public static string ZielIstQuelleLauf(string ziel)
        {
            return W("Zieldatei ist eine Quelldatei dieses Laufs und wird nicht überschrieben: " + ziel
                     + " Die erzeugte Ausgabe wird verworfen.",
                     "Target is a source file of this run and will not be overwritten: " + ziel
                     + " The generated output is discarded.");
        }
        public static string AudioIstZiel(string datei)
        {
            return W("Diese Datei ist die Zieldatei des Jobs und kann nicht als Audioquelle dienen: " + datei,
                     "This file is the job's target and cannot be used as an audio source: " + datei);
        }
        public static string QuellkonfliktKurz(int n)
        {
            return W(n + " Datei(en) nicht gestartet: Zieldatei ist gleichzeitig Quelldatei.",
                     n + " file(s) not started: target is also a source file.");
        }
        public static string QuelleIstAktivesZiel(string datei)
        {
            return W("Diese Datei ist gerade Zieldatei eines laufenden Jobs und kann nicht als Audioquelle hinzugefügt werden: " + datei,
                     "This file is currently the target of a running job and cannot be added as an audio source: " + datei);
        }
        public static string ZielWirdBereitsErzeugt(string ziel)
        {
            return W("Zieldatei wird bereits von einem laufenden Job erzeugt: " + ziel,
                     "Target file is already being produced by a running job: " + ziel);
        }
        public static string ZielIstReservierteQuelle(string ziel)
        {
            return W("Zieldatei ist eine gerade im Spurdialog ausgewählte Quelle: " + ziel,
                     "Target file is a source currently selected in the track dialog: " + ziel);
        }
        public static string QuelldateiPruefung(string datei)
        {
            return W("Prüfung der Quelldatei nicht möglich: " + System.IO.Path.GetFileName(datei),
                     "cannot verify source file: " + System.IO.Path.GetFileName(datei));
        }

        // Protokoll
        public static string Protokoll { get { return W("Protokoll", "Log"); } }
        public static string ProtokollTitel { get { return W("Protokoll — mkv2mp4", "Log — mkv2mp4"); } }
        public static string Kopieren { get { return W("Kopieren", "Copy"); } }
        public static string Speichern { get { return W("Speichern …", "Save …"); } }
        public static string Schliessen { get { return W("Schließen", "Close"); } }
        public static string SpeicherDialog { get { return W("Protokoll speichern", "Save log"); } }
        public static string ZielNebenMkv { get { return W("MP4 wird neben der Quelle gespeichert (MP4-Reparatur: Name_korrigiert.mp4)", "MP4 is saved next to the source (MP4 repair: Name_korrigiert.mp4)"); } }
        public static string InfoMkv { get { return W("Dateiinformationen (Quelle)", "File information (source)"); } }
        public static string InfoMp4 { get { return W("Dateiinformationen (Ziel)", "File information (target)"); } }
        public static string ExpMkv { get { return W("Im Explorer anzeigen (Quelle)", "Show in Explorer (source)"); } }
        public static string ExpMp4 { get { return W("Im Explorer anzeigen (MP4)", "Show in Explorer (MP4)"); } }
        public static string DateiFehlt(string pfad)
        {
            return De ? "Datei nicht gefunden:\n" + pfad : "File not found:\n" + pfad;
        }
        public static string InfoTitel { get { return W("Dateiinformationen", "File information"); } }
        public static string DateiInfoLaeuft { get { return W("Dateiinformationen werden ermittelt …", "Loading file information …"); } }
        public static string DateiInfoGeaendert
        {
            get { return W("Datei wurde zwischenzeitlich geändert – bitte erneut öffnen.", "File changed in the meantime – please open again."); }
        }
        public static string AudioAnalyseLaeuft { get { return W("Audiodateien werden analysiert …", "Analyzing audio files …"); } }
        public static string AudioAnalyseUnvollstaendig
        {
            get { return W("Bitte warten – die Audioanalyse ist noch nicht abgeschlossen.", "Please wait – audio analysis is not finished yet."); }
        }
        public static string AnalyseDateiGeaendert(string datei)
        {
            return W("Datei wurde während der Analyse geändert – bitte erneut hinzufügen: " + System.IO.Path.GetFileName(datei),
                     "File changed during analysis – please add it again: " + System.IO.Path.GetFileName(datei));
        }
        public static string AudioDateiGeaendert(string datei)
        {
            return W("Audiodatei wurde während der Analyse geändert oder entfernt – bitte erneut hinzufügen: " + System.IO.Path.GetFileName(datei),
                     "Audio file changed or removed during analysis – please add it again: " + System.IO.Path.GetFileName(datei));
        }
        public static string InfoKapitel(int n) { return De ? "Kapitel: " + n : "Chapters: " + n; }
        public static string InfoKeineSpur { get { return W("keine Spurdaten", "no track data"); } }
        public static string Restzeit(int sekunden)
        {
            string zeit = sekunden >= 3600
                ? (sekunden / 3600) + ":" + ((sekunden / 60) % 60).ToString("00") + ":" + (sekunden % 60).ToString("00")
                : (sekunden / 60).ToString("00") + ":" + (sekunden % 60).ToString("00");
            return De ? "Restzeit: ca. " + zeit : "Remaining: approx. " + zeit;
        }
        public static string RestzeitErmitteln { get { return W("Restzeit: wird ermittelt …", "Remaining: estimating …"); } }
        public static string RestzeitPausiert { get { return W("Restzeit: pausiert", "Remaining: paused"); } }
        public static string Tempo(double bytesProSek)
        {
            return De ? "Geschwindigkeit: " + Helfer.Groesse((long)bytesProSek) + "/s"
                      : "Speed: " + Helfer.Groesse((long)bytesProSek) + "/s";
        }
        public static string TempoErmitteln { get { return ""; } }
        public static string ProtokollHinweis { get { return W("Wird beim Abschluss eines Laufs im Ordner log neben der EXE gespeichert.", "Saved in the log folder next to the EXE when a run finishes."); } }
        // Portable Schreibfehler: verstaendlicher Hinweis im Fensterprotokoll, keine Ausweichablage.
        public static string ProgrammordnerUnbekannt { get { return W("Programmordner nicht bestimmbar", "program folder cannot be determined"); } }
        public static string LetzterOrdnerNichtSpeicherbar(string grund)
        {
            return W("Zuletzt verwendeter Ordner nicht speicherbar: " + grund,
                     "Could not save last used folder: " + grund);
        }
        public static string ProtokollNichtSpeicherbar(string ordner, string grund)
        {
            return W("Protokoll nicht speicherbar (" + ordner + "): " + grund + " - Eintraege bleiben nur im Fenster.",
                     "Log cannot be saved (" + ordner + "): " + grund + " - entries remain in the window only.");
        }
        public static string DiagnoseNichtSpeicherbar(string ordner, string grund)
        {
            return W("ffmpeg-Diagnose nicht speicherbar (" + ordner + "): " + grund,
                     "ffmpeg diagnostics cannot be saved (" + ordner + "): " + grund);
        }
    public static string ProtokollOeffnenTip { get { return W("Protokoll öffnen", "Open log"); } }
        public static string SpalteAuswahl { get { return W("Auswahl", "Include"); } }
        public static string SpalteSpur { get { return W("Spur", "Track"); } }
        public static string SpalteSprache { get { return W("Sprache", "Language"); } }
        public static string SpalteCodec { get { return W("Codec", "Codec"); } }
        public static string SpalteDetails { get { return W("Details", "Details"); } }
        public static string SpalteKompatibel { get { return W("Kompatibilität", "Compatibility"); } }
        public static string SpalteUt { get { return W("UT separat", "Sub separate"); } }
        public static string UtTip { get { return W("Untertitel als eigene Datei neben der Quelldatei speichern", "Save subtitle as separate file next to the source file"); } }
        public static string UtErgebnis(int ok, int fehler)
        {
            string s = De ? ok + " Untertiteldatei(en) gespeichert" : ok + " subtitle file(s) saved";
            if (fehler > 0) s += De ? ", " + fehler + " fehlgeschlagen" : ", " + fehler + " failed";
            return s;
        }
        public static string AlleKompatiblen { get { return W("Alle kompatiblen auswählen", "Select all compatible"); } }
        public static string Fortfahren { get { return W("Mit ausgewählten Spuren fortfahren", "Continue with selected tracks"); } }
        public static string Abbrechen { get { return W("Abbrechen", "Cancel"); } }
        public static string KapitelHinweis(int n)
        {
            return De ? "Kapitel: " + n + " (werden übernommen)" : "Chapters: " + n + " (kept)";
        }
        public static string Entfaellt(string was)
        {
            return De ? "Nicht übernommen: " + was : "Not copied: " + was;
        }
        public static string EntfaelltFrage(string liste)
        {
            return De ? "Folgende Inhalte entfallen:\n\n" + liste + "\n\nTrotzdem fortfahren?"
                      : "The following content will be lost:\n\n" + liste + "\n\nContinue anyway?";
        }
        public static string AuswahlNichtBestaetigt
        {
            get { return W("Diese Datei wartet auf die Spurauswahl.", "This file waits for track selection."); }
        }
        public static string WartenAufAuswahl(int n)
        {
            return De ? n + " Datei(en) warten auf die Spurauswahl."
                      : n + " file(s) waiting for track selection.";
        }

        public static string Abgewaehlt { get { return W("abgewählt", "deselected"); } }
        public static string Ja { get { return W("Ja", "Yes"); } }
        public static string Nein { get { return W("Nein", "No"); } }
        public static string Ok { get { return W("OK", "OK"); } }
        public static string MindestensEinVideo
        {
            get { return W("Mindestens eine Videospur muss ausgewählt bleiben.", "At least one video track must stay selected."); }
        }
        public static string SpurenGeltenFuerDatei
        {
            get
            {
                return W("Hinweis: Audio- und Untertitelspuren gelten für die gesamte Datei – sie gehören nicht zu einer einzelnen Videospur.",
                         "Note: audio and subtitle tracks apply to the whole file – they are not tied to a single video track.");
            }
        }
        public static string Laeuft { get { return W("Konvertierung läuft", "Conversion running"); } }
        public static string Pruefung(string name) { return W("Prüfung: ", "Verifying: ") + name; }
        public static string Pausiert { get { return W("Pausiert – laufende Dateien laufen zu Ende", "Paused – running files finish first"); } }
        public static string AbgebrochenKurz { get { return W("Abgebrochen", "Cancelled"); } }
        public static string NichtGeloescht(int n, string name)
        {
            return De ? n + " Datei(en) konnten nicht gelöscht werden (z. B. " + name + ")."
                      : n + " file(s) could not be deleted (e.g. " + name + ").";
        }
        public static string AbbruchLaeuft { get { return W("Abbruch läuft...", "Cancelling..."); } }
        public static string BereinigungLaeuft { get { return W("Bereinigung läuft - bitte warten ...", "Cleanup running - please wait ..."); } }

        public static string Abschluss(int fehler)
        {
            return fehler > 0
                ? (De ? "Fertig mit " + fehler + " Fehler(n)" : "Finished with " + fehler + " error(s)")
                : W("Konvertierung abgeschlossen", "Conversion finished");
        }

        public static string AbschlussLinks(int fertig, int gesamt, int ohneUt, int mitUt, int utExport, int ohneVideo,
            int mitAudioVerworfen, int warnungen)
        {
            string s = De ? "Fertig: " + fertig + " von " + gesamt + " Datei(en)."
                          : "Done: " + fertig + " of " + gesamt + " file(s).";
            if (ohneUt > 0) s += De ? " " + ohneUt + " Datei(en) ohne Untertitelspur(en)."
                                   : " " + ohneUt + " file(s) without subtitle tracks.";
            if (mitUt > 0) s += De ? " " + mitUt + " Datei(en) mit übernommenen Untertiteln."
                                  : " " + mitUt + " file(s) with included subtitles.";
            if (utExport > 0) s += De ? " " + utExport + " Datei(en) mit separat gespeicherten Untertiteln."
                                     : " " + utExport + " file(s) with separately saved subtitles.";
            if (ohneVideo > 0) s += De ? " " + ohneVideo + " Datei(en) mit verworfener Videospur."
                                      : " " + ohneVideo + " file(s) with dropped video track.";
            if (mitAudioVerworfen > 0) s += De ? " " + mitAudioVerworfen + " Datei(en) mit verworfener Tonspur."
                                              : " " + mitAudioVerworfen + " file(s) with dropped audio track.";
            if (warnungen > 0) s += De ? " " + warnungen + " Datei(en) mit Pruefwarnung."
                                       : " " + warnungen + " file(s) with verification warning.";
            return s;
        }

        public static string FehlerDetail(string name, string grund)
        {
            return De ? " Fehler bei '" + name + "': " + grund
                      : " Error in '" + name + "': " + grund;
        }

        // Hinweis für den Tooltip: uebernommene und verworfene Spuren wahrheitsgemaess getrennt.
        public static string Verworfen(int untertitel, int video, int daten, int utUebernommen,
            int audioInkompatibel, int audioAbgewaehlt)
        {
            string s = "";
            if (utUebernommen > 0) s += De ? utUebernommen + " Untertitelspur(en) in MP4 übernommen."
                                          : utUebernommen + " subtitle track(s) included in the MP4.";
            if (untertitel > 0) s += (s.Length > 0 ? " " : "") + (De ? untertitel + " Untertitelspur(en) nicht übernommen."
                                                                    : untertitel + " subtitle track(s) not copied.");
            if (video > 0) s += (s.Length > 0 ? " " : "") + (De ? video + " weitere Videospur(en) nicht übernommen."
                                                                : video + " extra video track(s) not copied.");
            if (audioInkompatibel > 0) s += (s.Length > 0 ? " " : "") + (De ? audioInkompatibel + " Tonspur(en) nicht MP4-fähig und nicht übernommen."
                                                                        : audioInkompatibel + " audio track(s) not MP4-compatible and not copied.");
            if (audioAbgewaehlt > 0) s += (s.Length > 0 ? " " : "") + (De ? audioAbgewaehlt + " Tonspur(en) bewusst abgewählt und nicht übernommen."
                                                                      : audioAbgewaehlt + " audio track(s) deliberately deselected and not copied.");
            if (daten > 0) s += (s.Length > 0 ? " " : "") + (De ? daten + " Datenstrom/Datenströme nicht übernommen (z. B. timed_id3)."
                                                                : daten + " data stream(s) not copied (e.g. timed_id3).");
            return s;
        }

        public static string Verbunden(string pfad) { return W("Zielordner verbunden: ", "Target folder connected: ") + pfad; }

        // Status einer Datei. UT-Status nur, wenn tatsaechlich keine Untertitel uebernommen
        // oder exportiert wurden; Audio-Verwurf (inkompatibel/abgewaehlt) wird ausgewiesen.
        public static string Status(JobStatus s, int slot, int utUebernommen, int utExportiert, int utFehlend,
            int audioInkompatibel, int audioAbgewaehlt, int video)
        {
            switch (s)
            {
                case JobStatus.Aktiv: return W("Aktiv ", "Active ") + slot;
                case JobStatus.Pruefung: return W("Prüfung", "Verifying");
                case JobStatus.Fertig:
                    if (audioInkompatibel > 0) return W("Fertig (Audio verworfen)", "Done (audio dropped)");
                    if (audioAbgewaehlt > 0) return W("Fertig (Audio abgewählt)", "Done (audio deselected)");
                    if (utUebernommen > 0) return W("Fertig", "Done");
                    if (utExportiert > 0) return W("Fertig (UT separat)", "Done (subs separate)");
                    if (utFehlend > 0) return W("Fertig (ohne UT)", "Done (no subs)");
                    if (video > 0) return W("Fertig (1. Video)", "Done (1st video)");
                    return W("Fertig", "Done");
                case JobStatus.Fehler: return W("Fehler", "Error");
                case JobStatus.Auswahl: return W("Auswahl", "Select");
                case JobStatus.Vorhanden: return W("Vorhanden", "Present");
                case JobStatus.Abgebrochen: return W("Abbruch", "Cancelled");
                case JobStatus.Bereit: return W("Bereit", "Ready");
                default: return W("Wartet", "Waiting");
            }
        }

        // Fehlertexte der Prüfung
        public static string VideoPasstNicht(string codec) { return W("Videocodec '" + codec + "' passt nicht in MP4", "video codec '" + codec + "' does not fit MP4"); }
        public static string TonPasstNicht(string codec) { return W("Tonspur-Codec '" + codec + "' passt nicht in MP4", "audio codec '" + codec + "' does not fit MP4"); }
        // Dynamische Texte des Spurdialogs und der Dateiinformationen (DE/EN, AUD3-007).
        public static string KompatibelText { get { return W("Kompatibel", "Compatible"); } }
        public static string InkompatibelText(string grund) { return W("Inkompatibel: ", "Incompatible: ") + grund; }
        public static string Kanaele(string ch) { return W(ch + " Kanäle", ch + " channels"); }
        public static string GrundCover { get { return W("Titelbild (Cover) kann MP4 nicht als Cover aufnehmen", "cover picture cannot be stored as cover art in MP4"); } }
        public static string GrundTonCodec(string codec) { return W("Tonspur-Codec '" + codec + "' lässt sich nicht per Stream Copy in MP4 schreiben", "audio codec '" + codec + "' cannot be written to MP4 via stream copy"); }
        public static string GrundForcedKonvertiert(string codec) { return W("Erzwungener Textuntertitel ('" + codec + "') wird nach mov_text konvertiert", "forced text subtitle ('" + codec + "') is converted to mov_text"); }
        public static string GrundUtCodec(string codec) { return W("Untertitel-Codec '" + codec + "' passt nicht in MP4 (nur mov_text/tx3g)", "subtitle codec '" + codec + "' does not fit MP4 (mov_text/tx3g only)"); }
        public static string GrundAnhang { get { return W("Anhang (z. B. Schriftart) kann MP4 nicht aufnehmen", "attachment (e.g. font) cannot be stored in MP4"); } }
        public static string GrundDatenstrom(string codec) { return W("Datenstrom ('" + codec + "') wird nicht übernommen", "data stream ('" + codec + "') is not copied"); }
        public static string GrundBildForcedUnsicher { get { return W("; einzelne Forced-Einblendungen nicht abschliessend pruefbar", "; individual forced events cannot be fully verified"); } }
        public static string SpurTypName(string typ)
        {
            switch (typ)
            {
                case "video": return W("Video", "Video");
                case "audio": return W("Audio", "Audio");
                case "subtitle": return W("Untertitel", "Subtitle");
                case "attachment": return W("Anhang", "Attachment");
                default: return W("Daten", "Data");
            }
        }
        public static string SpurName(string typ, int nummer) { return SpurTypName(typ) + " " + nummer; }
        public static string InfoDatei { get { return W("Datei:", "File:"); } }
        public static string InfoPfad { get { return W("Pfad:", "Path:"); } }
        public static string InfoGroesse { get { return W("Größe:", "Size:"); } }
        public static string InfoLaufzeit { get { return W("Laufzeit:", "Duration:"); } }
        public static string InfoErstellt { get { return W("Erstellt:", "Created:"); } }
        public static string InfoGeaendert { get { return W("Geändert:", "Modified:"); } }
        public static string InfoStandard { get { return W("  [Standard]", "  [Default]"); } }
        public static string InfoVersatz(int ms) { return W("  [Versatz " + ms + " ms]", "  [Offset " + ms + " ms]"); }
        public static string InfoNichtMp4(string grund)
        {
            string zusatz = string.IsNullOrEmpty(grund) ? "" : ": " + grund;
            return W("  (nicht MP4-fähig" + zusatz + ")", "  (not MP4-compatible" + zusatz + ")");
        }
        public static string InfoAbgewaehlt { get { return W("  (abgewählt)", "  (deselected)"); } }
        public static string AudioanalyseMeldung(string text) { return W("Audioanalyse: ", "Audio analysis: ") + text; }
        public static string DateiInfoMeldung(string text) { return W("Dateiinformationen: ", "File information: ") + text; }
        public static string ProtokollFilter { get { return W("Protokoll (*.log)|*.log|Textdatei (*.txt)|*.txt", "Log (*.log)|*.log|Text file (*.txt)|*.txt"); } }
        public static string UtZielNichtAnlegbar(string kandidat) { return W("Ziel nicht anlegbar: " + kandidat, "cannot create target: " + kandidat); }
        public static string UtKeinFreierName { get { return W("kein freier Dateiname gefunden", "no free file name found"); } }
        public static string UtKeineFortschrittsmeldung(int sekunden)
        {
            return W("Keine Fortschrittsmeldung seit " + sekunden + " s - Prozess beendet.",
                     "No progress message for " + sekunden + " s - process terminated.");
        }
        public static string ZielNichtErstellbar(string ziel, string grund)
        {
            return W("Ziel nicht erstellbar (" + ziel + "): " + grund,
                     "Target cannot be created (" + ziel + "): " + grund);
        }
        public static string ZielZwischenzeitlichGeaendert(string ziel)
        {
            return W("Zieldatei wurde zwischenzeitlich erstellt oder geaendert - nicht ersetzt (" + ziel
                     + "); die erzeugte Ausgabe wird verworfen, die Zieldatei bleibt unveraendert.",
                     "Target file was created or changed in the meantime - not replaced (" + ziel
                     + "); the generated output is discarded, the target file remains unchanged.");
        }
        public static string SicherungOrt(string sicherung, bool vorhanden)
        {
            return vorhanden ? W("Sicherung erhalten: " + sicherung, "Backup kept: " + sicherung)
                             : W("Sicherung nicht mehr vorhanden.", "Backup no longer available.");
        }
        public static string ErsetzenFehlgeschlagen(string ersatz, string fallback, string ort)
        {
            return W("Vorhandene MP4 konnte nicht sicher ersetzt werden: " + ersatz + " / " + fallback + " - " + ort,
                     "Existing MP4 could not be safely replaced: " + ersatz + " / " + fallback + " - " + ort);
        }
        public static string KeinVideo { get { return W("keine Videospur", "no video track"); } }
        public static string ProbeFehlt { get { return W("ffprobe konnte die Datei nicht lesen", "ffprobe could not read the file"); } }
        public static string AnalyseKeinVideo(string datei)
        {
            return W("Keine Hauptvideospur in " + datei + " gefunden (Container gelesen, aber keine verwertbare Videospur).",
                     "No main video track found in " + datei + " (container readable, but no usable video track).");
        }
        // Fehlende eigene Tonspur: sichtbarer Fehlerstatus, nie konvertieren.
        public static string FehlerOhneTonspur { get { return W("Fehlerhaft – ohne Tonspur", "Defective – no audio track"); } }
        public static string OhneTonspurGrund { get { return W("Ohne Tonspur", "No audio track"); } }
        public static string OhneTonspurHinweis
        {
            get { return W("Ohne Tonspur – die Videodatei enthält keine eigene Audiospur und kann nicht konvertiert werden.",
                          "No audio track – the video file has no audio stream of its own and cannot be converted."); }
        }
        public static string AnalyseZeitlimit(string datei, int zeitlimitMs)
        {
            int s = Math.Max(1, (zeitlimitMs + 999) / 1000);
            return W("Analysezeit überschritten (" + s + " s) bei " + datei
                     + ": Datei nicht lesbar oder Antwort zu langsam; Analyse abgebrochen.",
                     "Analysis timed out after " + s + " s for " + datei
                     + ": file unreadable or response too slow; analysis aborted.");
        }
        public static string AnalyseBeschaedigt(string datei, string grund)
        {
            return W("Datei beschädigt oder kein gültiges Videoformat: " + datei
                     + (string.IsNullOrEmpty(grund) ? "" : " (ffprobe: " + grund + ")"),
                     "File damaged or not a valid video format: " + datei
                     + (string.IsNullOrEmpty(grund) ? "" : " (ffprobe: " + grund + ")"));
        }
        public static string AnalyseNichtErreichbar(string datei, string grund)
        {
            return W("Datei nicht erreichbar oder nicht lesbar: " + datei
                     + (string.IsNullOrEmpty(grund) ? "" : " (" + grund + ")"),
                     "File unreachable or unreadable: " + datei
                     + (string.IsNullOrEmpty(grund) ? "" : " (" + grund + ")"));
        }
        public static string AnalyseTechnischerFehler(string datei, int code, string grund)
        {
            return W("Technischer Analysefehler bei " + datei + " (ffprobe-Code " + code + "): "
                     + (string.IsNullOrEmpty(grund) ? "keine Meldung" : grund),
                     "Technical analysis error for " + datei + " (ffprobe code " + code + "): "
                     + (string.IsNullOrEmpty(grund) ? "no message" : grund));
        }
        public static string FensterTitel()
        {
            return Titel + " – v" + Helfer.ProgrammVersion();
        }
        public static string FfmpegCode(int code) { return W("ffmpeg endete mit Code ", "ffmpeg exited with code ") + code; }

        // Verstaendliche Gruende aus den ffmpeg-Meldungen (nur was die Meldungen hergeben).
        public static string FehlerAac { get { return W("Ungültige AAC-Audiodaten – MP4-Erstellung fehlgeschlagen.", "Invalid AAC audio data – MP4 creation failed."); } }
        public static string FehlerTs { get { return W("Beschädigter MPEG-TS-Datenstrom – ffmpeg fand keine gültigen Pakete.", "Damaged MPEG-TS stream – ffmpeg found no valid packets."); } }
        public static string FehlerUngueltigeDaten { get { return W("Ungültige Daten in der Quelldatei – ffmpeg konnte nicht weiterverarbeiten.", "Invalid data in the source file – ffmpeg could not continue."); } }
        public static string FehlerKeinPlatz { get { return W("Kein Speicherplatz am Ziel.", "No space left on the target."); } }
        public static string FehlerRechte { get { return W("Keine Schreibrechte am Ziel.", "No write permission on the target."); } }
        public static string FehlerUnvollstaendig { get { return W("Quelldatei ist unvollständig (moov fehlt).", "Source file is incomplete (moov missing)."); } }
        public static string FehlerQuelleFehlt { get { return W("Quelldatei nicht gefunden.", "Source file not found."); } }
        public static string QuelleVorVerarbeitungNichtErreichbar(string name)
        {
            return W("Quelle nicht erreichbar oder nicht lesbar: " + name
                     + " – Analyse kann nicht verwendet werden; bitte Datei erneut einlesen.",
                     "Source unreachable or unreadable: " + name
                     + " – analysis cannot be used; please add the file again.");
        }
        public static string QuelleSeitAnalyseGeaendert(string name)
        {
            return W("Quelle wurde seit der Analyse geändert: " + name
                     + " – Spurdaten/Zeitstempel sind veraltet; bitte Datei erneut einlesen.",
                     "Source changed since analysis: " + name
                     + " – track data/timestamps are stale; please add the file again.");
        }
        public static string FehlerAudioParameter { get { return W("Audiospur ohne gueltige Parameter (Abtastrate/Kanaele fehlen) - MP4 nicht erstellbar.", "audio track without valid parameters (sample rate/channels missing) - MP4 cannot be created."); } }
        public static string FehlerOhneMeldung { get { return W("ffmpeg brach ohne eigene Meldung ab.", "ffmpeg stopped without a message."); } }
        public static string FehlerMp4Fehlt { get { return W("MP4 wurde nicht erzeugt.", "MP4 was not created."); } }
        public static string FehlerZeile(string datei, string grund) { return W("Fehler: ", "Error: ") + datei + ": " + grund; }
        public static string FehlendeProgramme { get { return W("ffmpeg/ffprobe nicht gefunden – Umwandlung nicht möglich.", "ffmpeg/ffprobe not found – cannot convert."); } }
        public static string FfprobeFehler(string datei, string grund) { return W("Quelle nicht lesbar (" + datei + "): ", "Source not readable (" + datei + "): ") + grund; }
        // Audio-Schnellpruefung (FEATURE-029)
        public static string PruefungZeit { get { return W("Zeitlimit erreicht - Pruefung nicht vollstaendig.", "time limit reached - check incomplete."); } }
        public static string PruefungGeaendert { get { return W("Datei waehrend der Pruefung geaendert - Ergebnis verworfen.", "file changed during the check - result discarded."); } }
        public static string PruefungAbgebrochen { get { return W("Pruefung abgebrochen.", "check cancelled."); } }
        public static string PruefungNichtPruefbar { get { return W("mit diesem Verfahren nicht pruefbar (Codec-Parameter beim Sprung nicht verfuegbar).", "not checkable with this method (codec parameters unavailable at seek)."); } }
        // Forced-Untertitel (FEATURE-033, FIX-035)
        public static string ForcedBildFrage(string details)
        {
            return De
                ? "Folgende erzwungene oder nicht abschliessend pruefbare Untertitel koennen nicht in die MP4 uebernommen werden:\n\n"
                  + details + "\n\n"
                  + "Ja: betroffene Datei(en) ohne diese Untertitel umwandeln\n"
                  + "Nein: betroffene Datei(en) ueberspringen\n"
                  + "Abbrechen: keinen Lauf starten"
                : "The following forced or not fully verifiable subtitles cannot be stored in the MP4:\n\n"
                  + details + "\n\n"
                  + "Yes: convert the affected file(s) without these subtitles\n"
                  + "No: skip the affected file(s)\n"
                  + "Cancel: do not start";
        }
        public static string ForcedBildHinweis { get { return W("Erzwungene bzw. nicht abschliessend pruefbare bildbasierte Untertitel sind nicht in der MP4 enthalten (technisch nicht moeglich).", "Forced or not fully verifiable image-based subtitles are not included in the MP4 (not technically possible)."); } }
        public static string ForcedAusgelassenHinweis { get { return W("Forced-Untertitel bewusst nicht uebernommen.", "Forced subtitles deliberately not included."); } }
        public static string AbschlussUebersprungen(int n)
        {
            return De ? n + " Datei(en) uebersprungen (Forced-Untertitel)"
                      : n + " file(s) skipped (forced subtitles)";
        }
        public static string AudioBefund(double position, string spur, string grund)
        {
            string pos = position.ToString("0", CultureInfo.InvariantCulture) + " s";
            return W("Audiofehler bei ", "Audio error at ") + pos
                + (string.IsNullOrEmpty(spur) ? "" : " (" + spur + ")") + ": " + grund;
        }
        public static string QuellePruefung { get { return W("Prüfung der Quelle nicht möglich", "cannot verify source"); } }
        public static string ZielPruefung { get { return W("Prüfung der Zieldatei nicht möglich", "cannot verify output"); } }
        public static string PruefungUnvollstaendigQuelle { get { return W("Prüfung unvollständig: Quellpakete nicht vollständig lesbar", "verification incomplete: source packets not fully readable"); } }
        public static string PaketeWeichen(long a, long b) { return W("Videopakete weichen ab: ", "video packets differ: ") + a + " → " + b; }
        public static string SpurPaketeWeichen(string spur, long a, long b)
        {
            return W("Pakete weichen ab (" + spur + "): ", "packets differ (" + spur + "): ") + a + " → " + b;
        }
        public static string SpurzahlWeicht(int a, int b) { return W("Spuranzahl weicht ab: Quellauswahl ", "track count differs: selection ") + a + " → " + b; }
        public static string SpurWeicht(string a, string b) { return W("Spur-Codec weicht ab: ", "track codec differs: ") + a + " → " + b; }
        public static string DauerWeicht(double a, double b) { return W("Dauer weicht ab: ", "duration differs: ") + a + " → " + b; }
    }

    // Einheitlicher Knopf-Stil fuer alle Fenster (abgerundet, leichter 3D-Effekt).
    internal static class XamlStil
    {
        public const string Btn = @"<Style x:Key='Btn' TargetType='Button'>
    <Setter Property='Width' Value='120'/>
    <Setter Property='Height' Value='28'/>
    <Setter Property='Foreground' Value='#1F2937'/>
    <Setter Property='BorderBrush' Value='#C9D0D9'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Background'>
      <Setter.Value>
        <LinearGradientBrush StartPoint='0,0' EndPoint='0,1'>
          <GradientStop Color='#FFFFFF' Offset='0'/>
          <GradientStop Color='#E6EBF1' Offset='1'/>
        </LinearGradientBrush>
      </Setter.Value>
    </Setter>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='B' CornerRadius='4' Background='{TemplateBinding Background}'
                  BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
            <Border.Effect>
              <DropShadowEffect Color='#000000' Opacity='0.12' BlurRadius='3' ShadowDepth='1' Direction='270'/>
            </Border.Effect>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='B' Property='Background' Value='#F3F6FA'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='B' Property='Background' Value='#DCE2EA'/>
              <Setter TargetName='B' Property='Effect' Value='{x:Null}'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter TargetName='B' Property='Opacity' Value='0.55'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>";
    }

    // Gemeinsamer Fensterkopf der Dialoge (Stil des Hauptfensters), ersetzt $FENSTERKOPF$.
    internal static class FensterStil
    {
        public const string Kopf = @"WindowStartupLocation='CenterOwner' FontFamily='Segoe UI' FontSize='12'
        Background='#FAFBFD' UseLayoutRounding='True' SnapsToDevicePixels='True'>";
    }

    // Befund der Zeitstempel-Rasterpruefung ("23,9-Hz-Bug"): Inhalt mit einer Standardrate
    // (z. B. 23,976 fps), dessen Paket-Zeitstempel in einem groeberen Raster (z. B. 30 fps)
    // liegen. P/Q ist die Zielrate (z. B. 24000/1001), auf die die Zeitstempel neu geschrieben werden.
    internal sealed class ZeitBefund
    {
        public bool Betroffen { get; set; }
        // true = Stichprobe war ausreichend und die Pruefung ist abgeschlossen (Betroffen oder
        // nachweislich kein Rasterfehler). false = nicht abschliessend pruefbar, nie als "OK" zeigen.
        public bool Geprueft { get; set; }
        // Unterscheidbarer technischer Pruefstatus fuer Protokoll/Diagnose:
        // betroffen, geprueft_ok, zu_wenige_video_pts, nachanalyse_zeitlimit,
        // nachanalyse_fehler, keine_kompatible_hauptvideospur, mehrere_hauptvideospuren,
        // metadaten_rundenrate_fehlt, metadaten_timebase_fehlt, kein_eindeutiges_raster,
        // muster_nicht_eindeutig.
        public string PruefCode { get; set; }
        public int P { get; set; }
        public int Q { get; set; }
        public double AvgFps { get; set; }
        public double RasterFps { get; set; }
    }

    internal sealed class Job : INotifyPropertyChanged
    {
        private int _prozent;
        private bool _unbestimmt;
        private JobStatus _status = JobStatus.Wartet;
        private string _fehler;
        private string _hinweis;

        // Grund, warum der Job nicht gestartet werden darf (z. B. Zieldatei ist Quelldatei).
        // Wird vor jedem Lauf neu ermittelt; eine Ueberschreibfreigabe hebt sie nie auf.
        public string Sperre { get; set; }
        public string Name { get; set; }
        public string ZielName { get; set; }
        public string Quelle { get; set; }
        public string Ziel { get; set; }
        // Ueberschreibfreigabe fuer genau diese Datei (beim Start bestaetigt) und die beim Start
        // vorgefundene Zieldatei, damit eine zwischenzeitlich neue MP4 nicht ersetzt wird.
        public bool Ueberschreiben { get; set; }
        // Ziel war bei einem Startversuch noch als Quelle reserviert: Eintrag bleibt in der
        // Liste (nicht als "bereits vorhanden" entsorgen), naechster Start prueft erneut.
        public bool ReserviertBlockiert { get; set; }
        // Lauf, fuer den die Ueberschreibfreigabe erteilt wurde (0 = keine).
        public int UeberschreibLauf { get; set; }
        public long ZielAltGroesse { get; set; }
        public DateTime ZielAltMtime { get; set; }
        // Ergebnis der abschliessenden Paketpruefung (null = ohne Befund); bleibt als
        // sichtbarer Hinweis bis zum Abschluss der Datei erhalten.
        public string PruefWarnung { get; set; }
        // True, wenn die Datei erzwungene oder nicht abschliessend pruefbare bildbasierte
        // Untertitel enthaelt, die MP4 nicht aufnehmen kann (Entscheidung des Benutzers noetig).
        public bool ForcedBild { get; set; }
        // Beschreibung der betroffenen Spuren (Dialog und Protokoll).
        public string ForcedDetails { get; set; }
        // Bleibt bis zum Abschluss am Job und wird von HinweisAuswahl nicht ueberschrieben.
        public string ForcedWarnung { get; set; }
        // Forced-Untertitel, die bewusst oder nach Freigabe nicht in die MP4 gelangen.
        public string ForcedAusgelassen { get; set; }
        // Forced-Spuren, die der Benutzer im Spurdialog selbst abgewaehlt hat.
        public string ForcedAuswahlVerlust { get; set; }
        public long Groesse { get; set; }
        // Dateizeitpunkt bei der Analyse (fuer Cache-/Wiederverwendungspruefung).
        public DateTime QuelleMtimeUtc { get; set; }
        public double Dauer { get; set; }
        public int Slot { get; set; }
        public int Untertitel { get; set; }
        public int WeitereVideo { get; set; }
        public List<Spur> Spuren { get; set; }
        // Befund der Zeitstempel-Rasterpruefung (null = nicht geprueft/kein Befund).
        public ZeitBefund Befund { get; set; }
        public bool AuswahlBestaetigt { get; set; }
        // Fehlende eigene Tonspur: Datei wird als "Fehlerhaft – ohne Tonspur" gefuehrt.
        public bool OhneTonspur { get; set; }
        public int Kapitel { get; set; }
        // Gehoert dieser Job zum urspruenglichen CLI-Startimport (-autostart)? Nur diese Jobs
        // duerfen durch dessen Abschluss automatisch gestartet werden, nie gleichzeitig manuell
        // hinzugefuegte Dateien.
        public bool StartimportZugehoerig { get; set; }
        // Lauf-ID, die beim Ausloesen einer manuellen Zugabe bereits lief (0 = kein laufender
        // Auftrag). Nur Zugaben, die bewusst waehrend genau dieses Laufs ausgeloest wurden,
        // duerfen nach ihrem Analyseabschluss in dessen Warteschlange wandern.
        public int AusloeseLaufId { get; set; }
        public string UtHinweis { get; set; }   // Ergebnis der Untertitel-Extraktion
        public int UtExportOk { get; set; }     // erfolgreich separat exportierte Untertitel
        public int UtExportFehler { get; set; } // fehlgeschlagene Untertitel-Exporte
        public bool HatUtSpuren
        {
            get { if (Spuren == null) return false; foreach (Spur s in Spuren) if (s.Typ == "subtitle") return true; return false; }
        }
        public int UtUebernommen
        {
            get { int n = 0; if (Spuren != null) foreach (Spur s in Spuren) if (s.Typ == "subtitle" && s.Ausgewaehlt) n++; return n; }
        }
        public int UtAbgewaehlt
        {
            get { int n = 0; if (Spuren != null) foreach (Spur s in Spuren) if (s.Typ == "subtitle" && !s.Ausgewaehlt) n++; return n; }
        }
        public int AudioInkompatibel
        {
            get { int n = 0; if (Spuren != null) foreach (Spur s in Spuren) if (s.Typ == "audio" && !s.Kompatibel && !s.Ausgewaehlt) n++; return n; }
        }
        public int AudioAbgewaehlt
        {
            get { int n = 0; if (Spuren != null) foreach (Spur s in Spuren) if (s.Typ == "audio" && s.Kompatibel && !s.Ausgewaehlt) n++; return n; }
        }
        public bool HatVerworfeneTonspuren { get { return AudioInkompatibel > 0 || AudioAbgewaehlt > 0; } }

        public string GroesseText
        {
            get { return Helfer.Groesse(Groesse); }
        }

        public int Prozent
        {
            get { return _prozent; }
            set
            {
                if (_prozent == value) return;
                _prozent = value;
                Melde("Prozent");
                Melde("ProzentText");
            }
        }

        public JobStatus Status
        {
            get { return _status; }
            set
            {
                if (_status == value) return;
                _status = value;
                Melde("Status");
                Melde("StatusText");
                Melde("StatusBrush");
                Melde("BalkenBrush");
            }
        }

        public string Fehler
        {
            get { return _fehler; }
            set { _fehler = value; Melde("Fehler"); }
        }

        // Grund für den Tooltip: Fehlermeldung oder Hinweis auf verworfene Spuren.
        public string Hinweis
        {
            get { return _hinweis; }
            set
            {
                if (_hinweis == value) return;
                _hinweis = value;
                Melde("Hinweis");
            }
        }

        public string ProzentText
        {
            get { return Helfer.Prozent(_prozent); }
        }

        // Waehrend der Paketpruefung: echte Aktivitaetsanzeige statt vorgetaeuschtem Fortschritt.
        public bool Unbestimmt
        {
            get { return _unbestimmt; }
            set
            {
                if (_unbestimmt == value) return;
                _unbestimmt = value;
                Melde("Unbestimmt");
            }
        }

        public string StatusText
        {
            get
            {
                // Fehlende Tonspur ist ein eigener, dauerhaft roter Fehlerstatus; weder "OK"
                // noch 23,9-Hz-Hinweise duerfen ihn ueberlagern.
                if (OhneTonspur) return Texte.FehlerOhneTonspur;
                string t = Texte.Status(_status, Slot, UtUebernommen, UtExportOk, UtAbgewaehlt + UtExportFehler,
                    AudioInkompatibel, AudioAbgewaehlt, WeitereVideo);
                // Jede gepruefte Datei zeigt in der Statusspalte, ob der 23,9-Hz-Bug vorliegt.
                // "OK" nur nach ausreichender, abgeschlossener Pruefung - nie bei fehlender Stichprobe.
                if (Befund != null && Befund.Betroffen) t += " \u00b7 " + Texte.BugKurz;
                else if (Spuren != null && Befund != null && Befund.Geprueft) t += " \u00b7 " + Texte.OkKurz;
                else if (Spuren != null) t += " \u00b7 " + Texte.UngeprueftKurz;
                return t;
            }
        }

        // Status-Text/Anzeige neu melden, wenn sich nur der Slot ändert.
        public void StatusAuffrischen()
        {
            Melde("StatusText");
            Melde("StatusBrush");
        }

        public Brush StatusBrush
        {
            get
            {
                switch (_status)
                {
                    case JobStatus.Aktiv:
                    case JobStatus.Pruefung: return Helfer.Blau;
                    case JobStatus.Fertig: return Helfer.Gruen;
                    case JobStatus.Fehler: return Helfer.Rot;
                    default: return Helfer.Grau;
                }
            }
        }

        public Brush BalkenBrush
        {
            get
            {
                switch (_status)
                {
                    case JobStatus.Aktiv:
                    case JobStatus.Pruefung: return Helfer.Blau;
                    case JobStatus.Fertig:
                    case JobStatus.Vorhanden: return Helfer.Gruen;
                    case JobStatus.Fehler: return Helfer.Rot;
                    default: return Helfer.Grau;
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public override string ToString() { return Name ?? ""; }

        private void Melde(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }

    internal static class Helfer
    {
        // Eingefrorene Pinsel: duerfen auch von Hintergrundthreads (z. B. Job-Erzeugung) beruehrt
        // werden, ohne dass WPF-Bindings an einen falschen Dispatcher-Thread gebunden werden.
        private static Brush Pinsel(byte r, byte g, byte b)
        {
            SolidColorBrush pinsel = new SolidColorBrush(Color.FromRgb(r, g, b));
            pinsel.Freeze();
            return pinsel;
        }

        public static readonly Brush Blau = Pinsel(59, 130, 246);
        public static readonly Brush Gruen = Pinsel(46, 160, 67);
        public static readonly Brush Grau = Pinsel(156, 163, 175);
        public static readonly Brush Rot = Pinsel(220, 38, 38);
        public static readonly Brush Text = Pinsel(31, 41, 55);
        public static readonly Brush TextGrau = Pinsel(75, 85, 99);

        // Uebernimmt die Eigenschaften eines geparsten Fensters auf das eigene Fenster.
        public static void UebernehmeFenster(Window ziel, Window quelle)
        {
            ziel.Content = quelle.Content;
            ziel.Title = quelle.Title;
            ziel.Width = quelle.Width;
            ziel.Height = quelle.Height;
            ziel.SizeToContent = quelle.SizeToContent;
            ziel.MinWidth = quelle.MinWidth;
            ziel.MinHeight = quelle.MinHeight;
            ziel.WindowStartupLocation = quelle.WindowStartupLocation;
            ziel.FontFamily = quelle.FontFamily;
            ziel.FontSize = quelle.FontSize;
            ziel.Background = quelle.Background;
            ziel.UseLayoutRounding = quelle.UseLayoutRounding;
            ziel.SnapsToDevicePixels = quelle.SnapsToDevicePixels;
        }

        public static string Groesse(long bytes)
        {
            string[] e = new string[] { "B", "KB", "MB", "GB", "TB" };
            CultureInfo c = Texte.De ? CultureInfo.CurrentCulture : CultureInfo.InvariantCulture;
            double v = bytes;
            int i = 0;
            while (v >= 1024 && i < 4) { v /= 1024; i++; }
            if (i == 0) return bytes.ToString(c) + " B";
            return v.ToString("N1", c) + " " + e[i];
        }

        // Verbindlicher Programmordner: das Verzeichnis der gestarteten EXE (portabel).
        // Keine Abhaengigkeit vom aktuellen Arbeitsverzeichnis; leer = nicht bestimmbar.
        public static string ProgrammOrdner()
        {
            string basis = null;
            try { basis = AppDomain.CurrentDomain.BaseDirectory; } catch { }
            if (string.IsNullOrEmpty(basis))
            {
                try { basis = Path.GetDirectoryName(typeof(Helfer).Assembly.Location); } catch { }
            }
            return ProgrammOrdnerAus(basis);
        }

        // Entfernt nur ueberzaehlige Trennzeichen am Ende; eine Laufwerkswurzel wie "C:\" bleibt
        // erhalten (sonst wuerde daraus das laufwerksrelative "C:" und log/lastdir landeten woanders).
        public static string ProgrammOrdnerAus(string basis)
        {
            if (string.IsNullOrEmpty(basis)) return "";
            string b = basis.TrimEnd('\\');
            if (b.Length == 2 && b[1] == ':') return b + "\\";
            return b;
        }

        // Zuletzt verwendeter Ordner - liegt neben der EXE (portabel).
        private static string LetzterOrdnerDatei()
        {
            string basis = ProgrammOrdner();
            if (string.IsNullOrEmpty(basis)) return null;
            return Path.Combine(basis, "lastdir.txt");
        }

        // Obergrenze fuer lastdir.txt: eine Pfadangabe ist deutlich kuerzer. Eine beschaedigte
        // oder aufgeblaehte Datei darf nicht unbegrenzt in den Speicher gelesen werden.
        private const long LetzterOrdnerMaxBytes = 64 * 1024;

        public static string LetzterOrdner()
        {
            try
            {
                string p = LetzterOrdnerDatei();
                if (string.IsNullOrEmpty(p)) return null;
                FileInfo fi = new FileInfo(p);
                if (!fi.Exists || fi.Length > LetzterOrdnerMaxBytes) return null;
                return File.ReadAllText(p).Trim();
            }
            catch { return null; }
        }

        // Schreibfehler nicht verschlucken: Hinweis ins Fensterprotokoll, keine Ausweichdatei.
        public static void LetzterOrdnerMerken(string ordner)
        {
            string p = LetzterOrdnerDatei();
            if (string.IsNullOrEmpty(p))
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung,
                    Texte.LetzterOrdnerNichtSpeicherbar(Texte.ProgrammordnerUnbekannt));
                return;
            }
            try
            {
                File.WriteAllText(p, ordner);
            }
            catch (Exception ex)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung, Texte.LetzterOrdnerNichtSpeicherbar(ex.Message));
            }
        }

        public static string Q(string s)
        {
            // Windows-Kommandozeile: Backslashes vor einem Anfuehrungszeichen und am Ende
            // muessen verdoppelt werden, sonst wird die schliessende Quote escaped.
            StringBuilder b = new StringBuilder((s ?? "").Length + 8);
            b.Append('"');
            int backslashes = 0;
            foreach (char c in s ?? "")
            {
                if (c == '\\') { backslashes++; continue; }
                if (c == '"')
                {
                    b.Append('\\', backslashes * 2 + 1);
                    b.Append('"');
                    backslashes = 0;
                    continue;
                }
                if (backslashes > 0) { b.Append('\\', backslashes); backslashes = 0; }
                b.Append(c);
            }
            if (backslashes > 0) b.Append('\\', backslashes * 2);
            b.Append('"');
            return b.ToString();
        }

        // Begrenzt einen Wert auf 0..max.
        public static int Klemme(int wert, int max)
        {
            if (wert < 0) return 0;
            if (wert > max) return max;
            return wert;
        }

        public static string Prozent(int wert)
        {
            return wert + " %";
        }

        // Anzeigename einer Sprachkennung (tag:language).
        public static string SpracheName(string code)
        {
            switch ((code ?? "").ToLowerInvariant())
            {
                case "ger": case "deu": case "de": return Texte.W("Deutsch", "German");
                case "eng": case "en": return Texte.W("Englisch", "English");
                case "fre": case "fra": case "fr": return Texte.W("Französisch", "French");
                case "spa": case "es": return Texte.W("Spanisch", "Spanish");
                case "ita": case "it": return Texte.W("Italienisch", "Italian");
                case "rus": case "ru": return Texte.W("Russisch", "Russian");
                case "pol": case "pl": return Texte.W("Polnisch", "Polish");
                case "tur": case "tr": return Texte.W("Türkisch", "Turkish");
                case "": case "und": return "-";
                default: return code;
            }
        }

        // Zerlegt ffprobe-Ausgaben der Form "schluessel=wert" (ein Paar je Zeile).
        public static Dictionary<string, string> Werte(string stdout)
        {
            Dictionary<string, string> werte = new Dictionary<string, string>();
            if (stdout == null) return werte;
            foreach (string roh in stdout.Split('\n'))
            {
                string line = roh.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                werte[line.Substring(0, eq)] = line.Substring(eq + 1);
            }
            return werte;
        }

        // Laufende Analyseprozesse dieser Programminstanz (Helfer.Run ohne LaufKontext), threadsicher.
        public static readonly List<Process> Prozesse = new List<Process>();
        public static readonly object ProzessLock = new object();
        private static readonly ManualResetEventSlim ProzesseLeer = new ManualResetEventSlim(true);
        private static bool _programmendeEingeleitet;

        public static bool ProgrammendeEingeleitet
        {
            get { lock (ProzessLock) return _programmendeEingeleitet; }
        }

        // Programmende: keine neuen Analyseprozesse mehr annehmen und die laufenden zurueckgeben.
        public static List<Process> ProgrammendeEinleiten()
        {
            lock (ProzessLock)
            {
                _programmendeEingeleitet = true;
                return new List<Process>(Prozesse);
            }
        }

        // Wartet, bis Helfer.Run alle beendeten Prozesse aus der Registrierung entfernt hat.
        public static bool WartenAufProzesseBeendet(int timeoutMs)
        {
            return ProzesseLeer.Wait(timeoutMs);
        }

        public static int Run(string exe, string args, out string stdout, out string stderr, LaufKontext kontext = null)
        {
            return Run(exe, args, 60000, out stdout, out stderr, kontext);
        }

        // Wie Run, aber mit eigenem Zeitlimit (haengende Werkzeuge werden beendet). Mit Kontext
        // wird der Prozess nur im gueltigen Lauf gestartet und dort registriert. Ohne Kontext
        // sind Start und Registrierung atomar: Das Programmende sieht den Prozess entweder in
        // der Liste oder verhindert den Start; dazwischen liegt kein unregistriertes Zeitfenster.
        public static int Run(string exe, string args, int timeoutMs, out string stdout, out string stderr, LaufKontext kontext = null,
            CancellationToken token = default(CancellationToken))
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p;
            if (kontext != null)
            {
                if (ProgrammendeEingeleitet)
                {
                    stdout = "";
                    stderr = "Abgebrochen - Programm wird beendet.";
                    return -1;
                }
                p = kontext.Starten(psi);
            }
            else
            {
                lock (ProzessLock)
                {
                    if (_programmendeEingeleitet)
                    {
                        stdout = "";
                        stderr = "Abgebrochen - Programm wird beendet.";
                        return -1;
                    }
                    p = Process.Start(psi);
                    Prozesse.Add(p);
                    ProzesseLeer.Reset();
                }
            }
            if (p == null)
            {
                stdout = "";
                stderr = "Abgebrochen - kein Prozess gestartet.";
                return -1;
            }
            try
            {
                Task<string> o = p.StandardOutput.ReadToEndAsync();
                Task<string> e = p.StandardError.ReadToEndAsync();
                bool abgebrochen = false;
                bool zeitlimit = false;
                if (!token.CanBeCanceled)
                {
                    if (!p.WaitForExit(timeoutMs)) zeitlimit = true;
                }
                else
                {
                    Stopwatch uhr = Stopwatch.StartNew();
                    while (true)
                    {
                        if (token.IsCancellationRequested) { abgebrochen = true; break; }
                        int rest = timeoutMs - (int)uhr.ElapsedMilliseconds;
                        if (rest <= 0) { zeitlimit = true; break; }
                        if (p.WaitForExit(Math.Min(150, rest))) break;
                    }
                }
                if (abgebrochen)
                {
                    // Beim Programmende beendet AnalysenBeendenStarten die Prozessbaeume; hier
                    // wird nur noch auf das tatsaechliche Prozessende gewartet (kein doppeltes
                    // taskkill parallel zur Bereinigung).
                    if (!ProgrammendeEingeleitet)
                    {
                        try { MainWindow.ProzessBaumBeenden(p); } catch { }
                    }
                    try { p.WaitForExit(3000); } catch { }
                    stdout = "";
                    stderr = "Abgebrochen - Analyse abgebrochen.";
                    return -1;
                }
                if (zeitlimit)
                {
                    try { p.Kill(); } catch { }
                    try { p.WaitForExit(3000); } catch { }
                    stdout = "";
                    stderr = "Zeitlimit " + timeoutMs + " ms ueberschritten - Prozess beendet.";
                    return -1;
                }
                stdout = o.Result;
                stderr = e.Result;
                return p.ExitCode;
            }
            finally
            {
                if (kontext != null) kontext.ProzessEntfernen(p);
                else
                {
                    lock (ProzessLock)
                    {
                        Prozesse.Remove(p);
                        if (Prozesse.Count == 0) ProzesseLeer.Set();
                    }
                }
                p.Dispose();
            }
        }

        // Angezeigte Version aus der Assembly (VersionInfo.cs, gesetzt beim Build).
        public static string ProgrammVersion()
        {
            System.Version v = typeof(Helfer).Assembly.GetName().Version;
            if (v == null) return "-";
            return v.Major + "." + v.Minor.ToString("00");
        }

        // Logo aus der eingebetteten Ressource (build.ps1: /resource:src\logo.png,Mkv2Mp4.logo.png)
        public static ImageSource Logo()
        {
            try
            {
                using (Stream s = typeof(Helfer).Assembly.GetManifestResourceStream("Mkv2Mp4.logo.png"))
                {
                    if (s == null) return null;
                    BitmapImage b = new BitmapImage();
                    b.BeginInit();
                    b.CacheOption = BitmapCacheOption.OnLoad;
                    b.StreamSource = s;
                    b.EndInit();
                    b.Freeze();
                    return b;
                }
            }
            catch { return null; }
        }

        public static string FindTool(string name)
        {
            try
            {
                string dir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                string local = Path.Combine(dir, name + ".exe");
                if (File.Exists(local)) return local;
            }
            catch { }

            // Jeder PATH-Eintrag wird einzeln geprueft: Ein Eintrag in Anfuehrungszeichen oder
            // mit ungueltigen Zeichen darf die Suche in den uebrigen Eintraegen nicht abbrechen.
            string path = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string p in path.Split(';'))
            {
                string eintrag = p.Trim().Trim('"');
                if (eintrag.Length == 0) continue;
                try
                {
                    string cand = Path.Combine(eintrag, name + ".exe");
                    if (File.Exists(cand)) return cand;
                }
                catch { }
            }
            return null;
        }

        // Stabile Dateiidentitaet fuer den Quellenschutz: Volumen-Seriennummer + Dateiindex.
        // Damit werden derselbe Datentraeger und dieselbe Datei auch bei anderer Schreibweise,
        // Gross-/Kleinschreibung, kurzem Namen, Hardlink oder Symlink erkannt. Fehlt die Datei,
        // dient der normalisierte vollstaendige Pfad als Rueckfall.
        [StructLayout(LayoutKind.Sequential)]
        private struct ByHandleFileInformation
        {
            public uint FileAttributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
            public uint VolumeSerialNumber;
            public uint FileSizeHigh;
            public uint FileSizeLow;
            public uint NumberOfLinks;
            public uint FileIndexHigh;
            public uint FileIndexLow;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr security,
            uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandle(IntPtr handle, out ByHandleFileInformation info);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        public static string DateiIdentitaet(string pfad)
        {
            if (string.IsNullOrEmpty(pfad)) return "";
            try
            {
                IntPtr h = CreateFileW(pfad, 0x0080 /* FILE_READ_ATTRIBUTES */, 0x0007 /* share read/write/delete */,
                    IntPtr.Zero, 3 /* OPEN_EXISTING */, 0x02000000 /* FILE_FLAG_BACKUP_SEMANTICS */, IntPtr.Zero);
                if (h != new IntPtr(-1))
                {
                    try
                    {
                        ByHandleFileInformation info;
                        if (GetFileInformationByHandle(h, out info))
                            return "id:" + info.VolumeSerialNumber.ToString("X8") + ":"
                                + info.FileIndexHigh.ToString("X8") + info.FileIndexLow.ToString("X8");
                    }
                    finally { CloseHandle(h); }
                }
            }
            catch { }
            try
            {
                return "path:" + Path.GetFullPath(pfad).TrimEnd('\\').ToLowerInvariant();
            }
            catch { return "path:" + (pfad ?? "").ToLowerInvariant(); }        }

        public static bool PfadGleich(string a, string b)
        {
            return string.Equals(DateiIdentitaet(a), DateiIdentitaet(b), StringComparison.OrdinalIgnoreCase);
        }

        // Stabiler Pfadschluessel fuer Registrierungen: vollstaendiger, normalisierter Pfad.
        public static string PfadSchluessel(string pfad)
        {
            try { return Path.GetFullPath(pfad).TrimEnd('\\').ToLowerInvariant(); }
            catch { return (pfad ?? "").ToLowerInvariant(); }
        }

        // Liest Groesse und Aenderungszeit einer Datei (Dateisystemzugriff; nie unter einer
        // globalen Cache-Sperre aufrufen).
        public static bool DateiZustand(string pfad, out long groesse, out DateTime mtime)
        {
            groesse = 0;
            mtime = DateTime.MinValue;
            try
            {
                FileInfo fi = new FileInfo(pfad);
                if (!fi.Exists) return false;
                groesse = fi.Length;
                mtime = fi.LastWriteTimeUtc;
                return true;
            }
            catch { return false; }
        }

        public static bool DateiNochUnveraendert(string pfad, long groesse, DateTime mtime)
        {
            long jetztGroesse; DateTime jetztMtime;
            if (!DateiZustand(pfad, out jetztGroesse, out jetztMtime)) return false;
            return jetztGroesse == groesse && jetztMtime == mtime;
        }

        // Technische Standardbezeichnungen, die keine Benutzer-Spurbezeichnung sind.
        public static bool IstAllgemeineSpurbezeichnung(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string n = name.Trim();
            return string.Equals(n, "VideoHandler", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "SoundHandler", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "SubtitleHandler", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "DataHandler", StringComparison.OrdinalIgnoreCase);
        }
    }

    // Stabile Registrierungseintraege: Die Identitaet wird bei der Anmeldung festgehalten und
    // bei der Abmeldung ueber den Registrierungs-Token entfernt - unabhaengig davon, ob sich die
    // Datei zwischenzeitlich geaendert hat oder neu angelegt wurde.
    internal sealed class QuellEintrag
    {
        public int Id;
        public string PfadKey;
        public string DateiId;
    }

    internal sealed class QuellReservierung
    {
        public int Id;
    }

    internal sealed class Zielregistrierung
    {
        public int Id;
    }

    internal sealed class QuellschutzSitzung
    {
        // Reservierungen liegen im langlebigen Dialog-Kontext (ueberleben Laufwechsel);
        // aktive Ziele werden zusaetzlich im gerade laufenden Laufkontext geprueft.
        private readonly LaufKontext _kontext;
        private readonly LaufKontext _laufZiele;
        public QuellschutzSitzung(LaufKontext kontext, LaufKontext laufZiele = null)
        {
            _kontext = kontext;
            _laufZiele = laufZiele;
        }

        public QuellReservierung Reserviere(string pfad, out string grund)
        {
            grund = null;
            // Pruefung auf aktives Ziel und Reservierung unter demselben Lock wie ZielAnmelden:
            // eine Datei kann nicht gleichzeitig reserviert und als Ziel registriert werden.
            lock (LaufKontext.SchutzLock)
            {
                if (_laufZiele != null && _laufZiele != _kontext && _laufZiele.IstAktivesZiel(pfad))
                {
                    grund = Texte.QuelleIstAktivesZiel(pfad);
                    return null;
                }
                if (_kontext == null) return null;
                return _kontext.Reserviere(pfad, out grund);
            }
        }

        public void Freigeben(QuellReservierung r)
        {
            if (_kontext != null) _kontext.ReservierungFreigeben(r);
        }

        public void Uebernehmen(QuellReservierung r)
        {
            if (_kontext != null) _kontext.ReservierungUebernehmen(r, _laufZiele);
        }
    }

    // Ein Verarbeitungslauf: alle Prozesse und Tasks werden hier gebuendelt. Abbrechen und
    // Programmende warten auf die abgeschlossene Prozess- und Temp-Bereinigung.
    internal sealed class LaufKontext
    {
        private readonly object _lock = new object();
        // Gemeinsames Lock fuer Quellen-/Reservierungs-/Zielregistrierungen ALLER LaufKontexte:
        // Pruefung und Registrierung sind damit atomar, auch wenn Reservierungen im langlebigen
        // Dialog-Kontext und aktive Ziele im aktuellen Laufkontext liegen.
        internal static readonly object SchutzLock = new object();
        private readonly List<Process> _prozesse = new List<Process>();
        private readonly ManualResetEventSlim _leer = new ManualResetEventSlim(true);
        private readonly HashSet<string> _quellen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, QuellEintrag> _reservierungen = new Dictionary<int, QuellEintrag>();
        private readonly Dictionary<int, QuellEintrag> _ziele = new Dictionary<int, QuellEintrag>();
        private int _naechsteRegistrierung;
        private bool _abgebrochen;
        private int _offeneTasks;
        // Jobs, deren UI-Finalisierung (Zaehlung, Entfernen, Statistik) noch aussteht.
        private int _offeneFinalisierungen;

        public int Id { get; private set; }

        public LaufKontext(int id) { Id = id; }

        public bool IstAbgebrochen { get { lock (_lock) return _abgebrochen; } }
        public bool IstAktiv { get { lock (_lock) return !_abgebrochen; } }
        public bool IstBeendet { get { lock (_lock) return _offeneTasks == 0; } }
        // Ein Jobstatus "Fertig" allein genuegt nicht: erst nach der UI-Finalisierung ist der Job abgeschlossen.
        public bool IstAllesFinalisiert { get { lock (_lock) return _offeneFinalisierungen == 0; } }

        // Identitaet zum Zeitpunkt der Registrierung: Pfadschluessel und tatsaechliche Datei-ID.
        private static QuellEintrag Eintrag(string pfad)
        {
            QuellEintrag e = new QuellEintrag();
            e.PfadKey = Helfer.PfadSchluessel(pfad);
            e.DateiId = Helfer.DateiIdentitaet(pfad);
            if (string.IsNullOrEmpty(e.DateiId)) e.DateiId = e.PfadKey;
            return e;
        }

        // Treffer, wenn die Dateiidentitaet oder der registrierte Pfad uebereinstimmt. Damit bleibt
        // eine Registrierung auch nach Ersetzen/Neuanlegen der Datei unter demselben Pfad gueltig.
        private static bool Treffer(QuellEintrag registriert, QuellEintrag jetzt)
        {
            return string.Equals(registriert.DateiId, jetzt.DateiId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(registriert.PfadKey, jetzt.PfadKey, StringComparison.OrdinalIgnoreCase);
        }

        private void QuelleHinzufuegen(QuellEintrag e)
        {
            _quellen.Add(e.DateiId);
            _quellen.Add(e.PfadKey);
        }

        // Quelldateien dieses Laufs gegen versehentliches Ueberschreiben schuetzen.
        public void Schuetze(string pfad)
        {
            lock (SchutzLock)
            {
                QuelleHinzufuegen(Eintrag(pfad));
            }
        }

        // Eine im Spurdialog ausgewaehlte Datei ist ab der Auswahl geschuetzt, noch bevor der
        // Benutzer bestaetigt. Ist sie bereits Ziel eines laufenden Jobs, wird sie abgewiesen.
        // Der Token bleibt fuer die gesamte Sitzung stabil.
        public QuellReservierung Reserviere(string pfad, out string grund)
        {
            grund = null;
            lock (SchutzLock)
            {
                QuellEintrag jetzt = Eintrag(pfad);
                foreach (QuellEintrag ziel in _ziele.Values)
                {
                    if (Treffer(ziel, jetzt))
                    {
                        grund = Texte.QuelleIstAktivesZiel(pfad);
                        return null;
                    }
                }
                jetzt.Id = ++_naechsteRegistrierung;
                _reservierungen[jetzt.Id] = jetzt;
                return new QuellReservierung { Id = jetzt.Id };
            }
        }

        // Freigabe/Übernahme ausschliesslich ueber den Registrierungs-Token, nicht ueber eine
        // neu berechnete Dateiidentitaet.
        public void ReservierungFreigeben(QuellReservierung r)
        {
            if (r == null) return;
            lock (SchutzLock) { _reservierungen.Remove(r.Id); }
        }

        // Bestaetigte Reservierung: Schutz atomar auf den laufenden Laufkontext uebertragen
        // (dort bis Laufende wirksam) oder ohne laufenden Lauf freigeben; JobQuellen/Starten
        // schuetzen die ausgewaehlten externen Spuren. Nie dauerhaft im Dialog-Kontext ablegen.
        public void ReservierungUebernehmen(QuellReservierung r, LaufKontext laufZiel = null)
        {
            if (r == null) return;
            lock (SchutzLock)
            {
                QuellEintrag e;
                if (!_reservierungen.TryGetValue(r.Id, out e)) return;
                _reservierungen.Remove(r.Id);
                if (laufZiel != null) laufZiel.QuelleHinzufuegen(e);
            }
        }

        public Zielregistrierung ZielAnmelden(string pfad)
        {
            lock (SchutzLock)
            {
                QuellEintrag e = Eintrag(pfad);
                e.Id = ++_naechsteRegistrierung;
                _ziele[e.Id] = e;
                return new Zielregistrierung { Id = e.Id };
            }
        }

        public void ZielAbmelden(Zielregistrierung r)
        {
            if (r == null) return;
            lock (SchutzLock) { _ziele.Remove(r.Id); }
        }

        public bool IstAktivesZiel(string pfad)
        {
            lock (SchutzLock)
            {
                QuellEintrag jetzt = Eintrag(pfad);
                foreach (QuellEintrag ziel in _ziele.Values)
                    if (Treffer(ziel, jetzt)) return true;
                return false;
            }
        }

        public bool IstReserviert(string pfad)
        {
            lock (SchutzLock)
            {
                QuellEintrag jetzt = Eintrag(pfad);
                foreach (QuellEintrag r in _reservierungen.Values)
                    if (Treffer(r, jetzt)) return true;
                return false;
            }
        }

        public bool IstQuelle(string pfad)
        {
            lock (SchutzLock)
            {
                QuellEintrag jetzt = Eintrag(pfad);
                return _quellen.Contains(jetzt.DateiId) || _quellen.Contains(jetzt.PfadKey);
            }
        }

        private bool GeschuetztLocked(QuellEintrag jetzt)
        {
            if (_quellen.Contains(jetzt.DateiId) || _quellen.Contains(jetzt.PfadKey)) return true;
            foreach (QuellEintrag r in _reservierungen.Values)
                if (Treffer(r, jetzt)) return true;
            return false;
        }

        // Prueft den Quellenschutz (eigene Quellen/Reservierungen und optional weitere
        // Reservierungskontexte, z. B. den langlebigen Dialog-Kontext) und fuehrt die
        // Bereitstellung im selben kritischen Abschnitt unter SchutzLock aus. Registrierung
        // einer neuen Quelle/Reservierung und Ersetzen der Zieldatei koennen sich damit nicht
        // ueberholen; die Aktion ist ein kurzer Datei-Rename, keine Kopie.
        public string BereitstellenGeschuetzt(string ziel, Func<string> aktion, LaufKontext weitereQuellen = null)
        {
            lock (SchutzLock)
            {
                QuellEintrag jetzt = Eintrag(ziel);
                bool geschuetzt = GeschuetztLocked(jetzt)
                    || (weitereQuellen != null && weitereQuellen != this && weitereQuellen.GeschuetztLocked(jetzt));
                if (geschuetzt)
                    return Texte.ZielIstQuelleLauf(ziel);
                return aktion();
            }
        }

        // Startet einen Prozess nur, wenn der Lauf noch nicht abgebrochen ist, und registriert
        // ihn im selben kritischen Abschnitt. null = Abbruch, kein Prozess gestartet.
        public Process Starten(ProcessStartInfo psi)
        {
            lock (_lock)
            {
                if (_abgebrochen) return null;
                Process p = Process.Start(psi);
                _prozesse.Add(p);
                return p;
            }
        }

        public void ProzessEntfernen(Process p)
        {
            if (p == null) return;
            lock (_lock) { _prozesse.Remove(p); }
        }

        public void Abbrechen()
        {
            List<Process> kopie;
            lock (_lock)
            {
                if (_abgebrochen) return;
                _abgebrochen = true;
                kopie = new List<Process>(_prozesse);
            }
            foreach (Process p in kopie)
            {
                try { MainWindow.ProzessBaumBeenden(p); } catch { }
            }
        }

        public void TaskAnmelden()
        {
            lock (_lock) { _offeneTasks++; _leer.Reset(); }
        }

        public void TaskAbmelden()
        {
            lock (_lock)
            {
                if (_offeneTasks > 0) _offeneTasks--;
                if (_offeneTasks == 0) _leer.Set();
            }
        }

        public bool WartenAufEnde(int ms) { return _leer.Wait(ms); }

        // Vor Task.Run angemeldet, erst nach der UI-Finalisierung des Jobs abgemeldet.
        public void FinalisierungAnmelden()
        {
            lock (_lock) { _offeneFinalisierungen++; }
        }

        public void FinalisierungAbmelden()
        {
            lock (_lock) { if (_offeneFinalisierungen > 0) _offeneFinalisierungen--; }
        }
    }

    internal sealed class MainWindow : Window
    {
        private const string Xaml = @"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='$TITEL$' Width='820' Height='416' MinWidth='760' MinHeight='376'
        WindowStartupLocation='CenterScreen' FontFamily='Segoe UI' FontSize='12'
        Background='#FAFBFD' UseLayoutRounding='True' SnapsToDevicePixels='True'>
<Window.Resources>
$BTNSTYLE$
</Window.Resources>

  <Grid Margin='8'>
    <Grid.RowDefinitions>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='*'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>

    <Grid Grid.Row='0' Margin='0,0,0,8'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='*'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$APPTITEL$' FontSize='15' FontWeight='SemiBold' Foreground='#1F2937' VerticalAlignment='Center'/>
      <TextBlock x:Name='LblZaehler' Grid.Column='1' Text='' FontSize='12' Foreground='#4B5563' VerticalAlignment='Center' Margin='12,0'/>
      <Button x:Name='BtnProtokoll' Grid.Column='2' Content='$PROTOKOLL$' Style='{StaticResource Btn}' HorizontalAlignment='Right' VerticalAlignment='Center'/>
    </Grid>

    <Grid Grid.Row='1'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='56'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='128'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$QUELLE$' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBox x:Name='TxtQuelle' Grid.Column='1' Height='24' VerticalContentAlignment='Center' Padding='4,0'/>
      <Button x:Name='BtnQuelle' Grid.Column='2' Content='$DURCH$' Style='{StaticResource Btn}' HorizontalAlignment='Right' Margin='8,0,0,0'/>
    </Grid>

    <Grid Grid.Row='2' Margin='0,8,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='56'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='128'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$ZIEL$' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBox x:Name='TxtZiel' Grid.Column='1' Height='24' VerticalContentAlignment='Center' Padding='4,0'/>
      <Button x:Name='BtnZiel' Grid.Column='2' Content='$DURCH$' Style='{StaticResource Btn}' HorizontalAlignment='Right' Margin='8,0,0,0'/>
    </Grid>

    <Grid Grid.Row='3' Margin='0,8,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='Auto'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$PARALLEL$' Margin='0,0,6,0' VerticalAlignment='Center' Foreground='#4B5563'/>
      <ComboBox x:Name='CmbParallel' Grid.Column='2' Width='54' Height='24'></ComboBox>
      <Button x:Name='BtnSpuren' Grid.Column='3' Content='$SPUREN$' Style='{StaticResource Btn}' Width='260' HorizontalAlignment='Right' Margin='0,0,6,0'/>
      <Button x:Name='BtnNeu' Grid.Column='4' Content='$NEU$' Style='{StaticResource Btn}' Margin='0'/>
    </Grid>

    <Grid Grid.Row='4' Margin='0,8,0,2'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='43*'/>
        <ColumnDefinition Width='57*'/>
      </Grid.ColumnDefinitions>
      <TextBlock x:Name='LblMkvKopf' Text='$MKVKOPF$' FontWeight='Bold' Foreground='#1F2937'/>
      <TextBlock x:Name='LblMp4Kopf' Grid.Column='1' Text='$MP4KOPF$' FontWeight='Bold' Foreground='#1F2937'/>
    </Grid>

    <ListView x:Name='Liste' Grid.Row='5' BorderBrush='#D8DDE4' BorderThickness='1'
              SelectionMode='Extended'
              Background='White' FontFamily='Segoe UI' FontSize='12' ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
      <ListView.View>
        <GridView>
          <GridViewColumn Header='$NAME$' Width='170' DisplayMemberBinding='{Binding Name}'/>
          <GridViewColumn Header='$GROESSE$' Width='70'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding GroesseText}' TextAlignment='Right' Foreground='#4B5563'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$NAME$' Width='150' DisplayMemberBinding='{Binding ZielName}'/>
          <GridViewColumn Header='$FORT$' Width='200'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <Grid>
                  <Grid.ColumnDefinitions>
                    <ColumnDefinition Width='*'/>
                    <ColumnDefinition Width='52'/>
                  </Grid.ColumnDefinitions>
                  <ProgressBar Value='{Binding Prozent}' Maximum='100' Width='156' Height='10' Margin='4,0,6,0' HorizontalAlignment='Left'
                               Foreground='{Binding BalkenBrush}' Background='#E5E7EB' BorderThickness='0' VerticalAlignment='Center' IsIndeterminate='{Binding Unbestimmt}'/>
                  <TextBlock Grid.Column='1' Text='{Binding ProzentText}' VerticalAlignment='Center' Foreground='#4B5563'/>
                </Grid>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$STAT$' Width='180'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding StatusText}' Foreground='{Binding StatusBrush}' ToolTip='{Binding Hinweis}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
        </GridView>
      </ListView.View>
    </ListView>

    <Grid Grid.Row='6' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
      </Grid.ColumnDefinitions>
      <TextBlock x:Name='LblGesamt' Text='$GESAMT0$' Foreground='#1F2937' VerticalAlignment='Center'/>
      <TextBlock x:Name='LblFertig' Grid.Column='1' Text='$FERTIG0$' Foreground='#2E9E43' Margin='14,0,0,0'/>
      <TextBlock x:Name='LblAktiv' Grid.Column='2' Text='$AKTIV0$' Foreground='#3B82F6' Margin='14,0,0,0'/>
      <TextBlock x:Name='LblWartend' Grid.Column='3' Text='$WARTEND0$' Foreground='#4B5563' Margin='14,0,0,0'/>
      <TextBlock x:Name='LblFehler' Grid.Column='4' Text='$FEHLER0$' Foreground='#DC2626' Margin='14,0,0,0' Visibility='Collapsed'/>
    </Grid>

    <Grid Grid.Row='7' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='52'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='48'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$GESAMT$' VerticalAlignment='Center' Foreground='#4B5563'/>
      <ProgressBar x:Name='BarGesamt' Grid.Column='1' Height='12' VerticalAlignment='Center'
                   Foreground='#3B82F6' Background='#E5E7EB' BorderThickness='0'/>
      <TextBlock x:Name='LblProzent' Grid.Column='2' Text='$P0$' TextAlignment='Right' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBlock x:Name='LblRest' Grid.Column='3' Text='' Margin='12,0,0,0' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBlock x:Name='LblTempo' Grid.Column='4' Text='' Margin='12,0,0,0' VerticalAlignment='Center' Foreground='#4B5563'/>
      <Button x:Name='BtnStart' Grid.Column='5' Content='$START$' Style='{StaticResource Btn}' Margin='8,0,0,0'/>
      <Button x:Name='BtnPause' Grid.Column='6' Content='$PAUSE$' Style='{StaticResource Btn}' Margin='4,0,0,0' IsEnabled='False'/>
      <Button x:Name='BtnAbbruch' Grid.Column='7' Content='$ABBRUCH$' Style='{StaticResource Btn}' Margin='4,0,0,0' IsEnabled='False'/>
    </Grid>

    <Border Grid.Row='8' Margin='0,6,0,0' Background='#EEF1F5' BorderBrush='#D8DDE4' BorderThickness='0,1,0,0' Padding='6,3'>
      <Grid>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width='*'/>
          <ColumnDefinition Width='Auto'/>
        </Grid.ColumnDefinitions>
        <Grid x:Name='TickerKlick' Grid.Column='0' Background='Transparent'>
          <Canvas x:Name='TickerFlaeche' ClipToBounds='True' Height='16' VerticalAlignment='Center'>
            <TextBlock x:Name='StLinks' Canvas.Left='0' Canvas.Top='0' Text='' Foreground='#4B5563'/>
          </Canvas>
        </Grid>
        <TextBlock x:Name='StRechts' Grid.Column='1' Text='' Foreground='#4B5563'/>
      </Grid>
    </Border>
  </Grid>
</Window>";

        private readonly string _ffmpeg;
        private readonly string _ffprobe;
        private readonly string _mp4fpsmod;

        private readonly ObservableCollection<Job> _jobs = new ObservableCollection<Job>();
        private readonly Queue<Job> _warteschlange = new Queue<Job>();
        // Genau die Jobs des aktuellen Laufs (bei Laufstart aus der Warteschlange uebernommen).
        // Laufabschluss, Aufraeumen vorhandener Ziele und Zusammenfassung betreffen nur diese,
        // nie nicht teilnehmende manuelle Jobs, die waehrenddessen in der Liste stehen.
        private readonly HashSet<Job> _laufJobs = new HashSet<Job>();
        // Hoechstzahl gleichzeitig laufender Konvertierungen (Scheduler, Anzeige, Auswahlfeld).
        private const int MaxSlots = 3;

        private readonly bool[] _slots = new bool[MaxSlots];
        private readonly List<Job> _alleJobs = new List<Job>();
        private volatile int _laufId;
        // Schuetzt Laufwechsel und die daran gebundenen Aenderungen gemeinsamer Job-Daten.
        private readonly object _laufLock = new object();
        // Aktueller Verarbeitungslauf (Prozesse + Tasks); null zwischen den Laeufen.
        private LaufKontext _laufKontext;
        // Langlebiger Quellschutzkontext fuer Reservierungen aus dem Spurdialog: bleibt auch
        // ueber den Start eines neuen Laufs hinweg wirksam, bis die Analyse beendet ist.
        private readonly LaufKontext _dialogQuellen = new LaufKontext(0);
        // Programmende erst nach abgeschlossener Abbruchbereinigung.
        private bool _schliessenNachAbbruch;
        // Genau ein Abschlussvorgang je Abbruch.
        private bool _abbruchLaeuft;
        // Schliessvorgang: Analyseprozesse dieser Instanz werden asynchron beendet, erst danach Close().
        private bool _schliessenBegonnen;
        private bool _analyseBereinigungFertig;
        private bool _analyseBereinigungLaeuft;
        private bool _schliessenAbgeschlossen;

        // Threadsicherer Analyse-Cache fuer MKV-Quellen: nur erfolgreiche Analysen der gleichen
        // Datei (Groesse + Aenderungszeit) werden wiederverwendet. Fehler und abgebrochene Laeufe
        // werden nicht gespeichert; gleichzeitige Anfragen teilen sich das Ergebnis eines Laufs.
        private sealed class AnalyseCacheEintrag
        {
            public long Groesse;
            public DateTime Mtime;
            public List<Spur> Spuren;
            public int Kapitel;
            public double Dauer;
            public ZeitBefund Befund;
        }

        // Ein laufender Analyseversuch; Ergebnis wird unter _analyseCacheLock veroeffentlicht.
        private sealed class AnalyseLauf
        {
            public long Groesse;
            public DateTime Mtime;
            public bool Fertig;
            public bool Erfolg;
            public List<Spur> Spuren;
            public int Kapitel;
            public double Dauer;
            public ZeitBefund Befund;
            public string Fehler;
        }

        private readonly object _analyseCacheLock = new object();
        private readonly Dictionary<string, AnalyseCacheEintrag> _analyseCache =
            new Dictionary<string, AnalyseCacheEintrag>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AnalyseLauf> _analyseInFlight =
            new Dictionary<string, AnalyseLauf>(StringComparer.OrdinalIgnoreCase);

        // Info-Cache: nur physische Analyseergebnisse (Spuren/Kapitel/Dauer) je Pfad + Dateizustand.
        // Der Anzeigetext wird bei jeder Anfrage aus den aktuellen Spuren des Jobs gebaut, damit
        // Spurauswahl, externe Spuren, Sprache, Titel, Default und Versatz stets aktuell sind.
        private sealed class InfoCacheEintrag
        {
            public long Groesse;
            public DateTime Mtime;
            public List<Spur> Spuren;
            public int Kapitel;
            public double Dauer;
        }

        private readonly object _infoCacheLock = new object();
        private readonly Dictionary<string, InfoCacheEintrag> _infoCache =
            new Dictionary<string, InfoCacheEintrag>(StringComparer.OrdinalIgnoreCase);
        private int _infoAnfrageId;
        private bool _infoLaeuft;
        private string _infoLaufendPfad;
        private Job _infoLaufendJob;

        private TextBox _txtQuelle, _txtZiel;
        private ComboBox _cmbParallel;
        private ListView _liste;
        private TextBlock _lblMkvKopf, _lblMp4Kopf, _lblZaehler, _lblGesamt, _lblFertig, _lblAktiv, _lblWartend, _lblFehler, _lblProzent;
        private ProgressBar _barGesamt;
        private Button _btnStart, _btnPause, _btnAbbruch, _btnQuelle, _btnZiel, _btnNeu, _btnSpuren;
        private TextBlock _stLinks, _stRechts;
        private TextBlock _lblRest, _lblTempo;
        private double _rateBytesProSek;
        private long _messBytes;          // tatsaechlich geschriebene/gelesene Bytes seit dem letzten Messpunkt
        private double _restSek;
        private DateTime _letzteMessung = DateTime.MinValue;
        private MenuItem _miInfoMkv, _miInfoMp4, _miExpMkv, _miExpMp4;
        private Canvas _tickerFlaeche;
        private TranslateTransform _tickerTransform;
        private readonly Queue<TickerZeile> _tickerQueue = new Queue<TickerZeile>();
        private bool _tickerLaeuft;
        private Popup _hinweis;
        private TextBlock _hinweisText;
        private DateTime _hinweisZeit = DateTime.MinValue;
        private ProtokollFenster _protokollFenster;
        private DateTime _laufStart;

        private volatile bool _abbrechen;
        private bool _pausiert;
        private bool _laeuft;
        private string _startQuelle;
        private bool _autostart;
        private bool? _ueberschreiben;
        private string[] _startDateien;
        private bool _alleSpuren;

        // Gesamtzahlen bleiben erhalten, auch wenn fertige Dateien aus der Liste verschwinden.
        private int _anzahlGesamt, _anzahlFertig, _anzahlOhneUt, _anzahlMitUt, _anzahlUtExport, _anzahlMitAudioVerworfen, _anzahlMitVideo, _anzahlMitWarnung;
        private long _bytesGesamt;


        private static string XamlBauen()
        {
            return Xaml
                .Replace("$TITEL$", Texte.FensterTitel())
                .Replace("$APPTITEL$", Texte.Titel)
                .Replace("$PROTOKOLL$", Texte.Protokoll)
                .Replace("$QUELLE$", Texte.Quelle)
                .Replace("$ZIEL$", Texte.Ziel)
                .Replace("$DURCH$", Texte.Durchsuchen)
                .Replace("$PARALLEL$", Texte.Parallel)
                .Replace("$NEU$", Texte.NeuEinlesen)
                .Replace("$SPUREN$", Texte.SpurenWaehlen)
                .Replace("$BTNSTYLE$", XamlStil.Btn)
                .Replace("$MKVKOPF$", Texte.MkvKopf)
                .Replace("$MP4KOPF$", Texte.Mp4Kopf)
                .Replace("$NAME$", Texte.SpalteName)
                .Replace("$GROESSE$", Texte.SpalteGroesse)
                .Replace("$FORT$", Texte.SpalteFortschritt)
                .Replace("$STAT$", Texte.SpalteStatus)
                .Replace("$GESAMT0$", Texte.StatistikGesamt(0, "0 B"))
                .Replace("$FERTIG0$", Texte.Statistik(0, 0, 0))
                .Replace("$AKTIV0$", Texte.Statistik(1, 0, 3))
                .Replace("$WARTEND0$", Texte.Statistik(2, 0, 0))
                .Replace("$FEHLER0$", Texte.Statistik(3, 0, 0))
                .Replace("$GESAMT$", Texte.GesamtKurz)
                .Replace("$P0$", Texte.ProzentNull)
                .Replace("$START$", Texte.Start)
                .Replace("$PAUSE$", Texte.Pause)
                .Replace("$ABBRUCH$", Texte.Abbruch);
        }

        public MainWindow(string quelle, bool autostart, bool? ueberschreiben, bool alleSpuren, string[] dateien)
        {
            _startQuelle = quelle;
            _autostart = autostart;
            _ueberschreiben = ueberschreiben;
            _alleSpuren = alleSpuren;
            _startDateien = dateien;

            _ffmpeg = Helfer.FindTool("ffmpeg");
            _ffprobe = Helfer.FindTool("ffprobe");
            _mp4fpsmod = Helfer.FindTool("mp4fpsmod");

            Window w = (Window)XamlReader.Parse(XamlBauen());

            // Inhalte des geparsten Fensters übernehmen
            Helfer.UebernehmeFenster(this, w);


            _txtQuelle = (TextBox)w.FindName("TxtQuelle");
            _txtZiel = (TextBox)w.FindName("TxtZiel");
            _cmbParallel = (ComboBox)w.FindName("CmbParallel");
            for (int i = 1; i <= MaxSlots; i++) _cmbParallel.Items.Add(i.ToString());
            _cmbParallel.SelectedIndex = MaxSlots - 1;
            _liste = (ListView)w.FindName("Liste");
            _lblMkvKopf = (TextBlock)w.FindName("LblMkvKopf");
            _lblMp4Kopf = (TextBlock)w.FindName("LblMp4Kopf");
            _lblZaehler = (TextBlock)w.FindName("LblZaehler");
            _lblGesamt = (TextBlock)w.FindName("LblGesamt");
            _lblFertig = (TextBlock)w.FindName("LblFertig");
            _lblAktiv = (TextBlock)w.FindName("LblAktiv");
            _lblWartend = (TextBlock)w.FindName("LblWartend");
            _lblFehler = (TextBlock)w.FindName("LblFehler");
            _barGesamt = (ProgressBar)w.FindName("BarGesamt");
            _lblProzent = (TextBlock)w.FindName("LblProzent");
            _lblRest = (TextBlock)w.FindName("LblRest");
            _lblTempo = (TextBlock)w.FindName("LblTempo");
            _btnStart = (Button)w.FindName("BtnStart");
            _btnPause = (Button)w.FindName("BtnPause");
            _btnAbbruch = (Button)w.FindName("BtnAbbruch");
            _btnQuelle = (Button)w.FindName("BtnQuelle");
            _btnZiel = (Button)w.FindName("BtnZiel");
            _btnNeu = (Button)w.FindName("BtnNeu");
            _btnSpuren = (Button)w.FindName("BtnSpuren");
            _stLinks = (TextBlock)w.FindName("StLinks");
            _tickerFlaeche = (Canvas)w.FindName("TickerFlaeche");
            // Ein Linksklick auf die Laufschrift oeffnet dasselbe Protokollfenster wie der Knopf
            // (eine Instanz, erneuter Klick holt es nach vorn). Animation und Text bleiben unberuehrt.
            FrameworkElement tickerKlick = (FrameworkElement)w.FindName("TickerKlick");
            if (tickerKlick != null)
            {
                tickerKlick.Cursor = Cursors.Hand;
                tickerKlick.ToolTip = Texte.ProtokollOeffnenTip;
                tickerKlick.MouseLeftButtonUp += delegate { ProtokollOeffnen(); };
            }
            _tickerTransform = new TranslateTransform();
            _stLinks.RenderTransform = _tickerTransform;
            _stRechts = (TextBlock)w.FindName("StRechts");

            _liste.ItemsSource = _jobs;
            // Entf entfernt markierte, nicht laufende Dateien aus der Liste (nur Eintraege, nie Dateien).
            _liste.KeyDown += ListeEntfernen;
            // Kontextmenue der Liste: MKV/MP4 je nach Vorhandensein.
            _miInfoMkv = new MenuItem();
            _miInfoMkv.Header = Texte.InfoMkv;
            _miInfoMkv.Click += delegate { Job j = _liste.SelectedItem as Job; if (j != null) DateiInfoZeigen(j, false); };
            _miInfoMp4 = new MenuItem();
            _miInfoMp4.Header = Texte.InfoMp4;
            _miInfoMp4.Click += delegate { Job j = _liste.SelectedItem as Job; if (j != null) DateiInfoZeigen(j, true); };
            _miExpMkv = new MenuItem();
            _miExpMkv.Header = Texte.ExpMkv;
            _miExpMkv.Click += delegate { Job j = _liste.SelectedItem as Job; if (j != null) ImExplorer(j.Quelle); };
            _miExpMp4 = new MenuItem();
            _miExpMp4.Header = Texte.ExpMp4;
            _miExpMp4.Click += delegate { Job j = _liste.SelectedItem as Job; if (j != null) ImExplorer(j.Ziel); };
            ContextMenu menue = new ContextMenu();
            menue.Items.Add(_miInfoMkv);
            menue.Items.Add(_miInfoMp4);
            menue.Items.Add(new Separator());
            menue.Items.Add(_miExpMkv);
            menue.Items.Add(_miExpMp4);
            _liste.ContextMenu = menue;
            _liste.ContextMenuOpening += ListeKontextmenue;
            _liste.PreviewMouseDown += ListeRechtsklick;
            _liste.MouseDoubleClick += delegate { Job j = _liste.SelectedItem as Job; if (j != null) DateiInfoZeigen(j, false); };

            _btnQuelle.Click += delegate { DateienWaehlen(); };
            _btnNeu.Click += delegate { Einlesen(true); };
            _btnSpuren.Click += delegate { SpurenWaehlen(); };
            ((Button)w.FindName("BtnProtokoll")).Click += delegate { ProtokollOeffnen(); };
            _btnStart.Click += delegate { Starten(); };
            _btnPause.Click += delegate { PauseUmschalten(); };
            _btnAbbruch.Click += delegate { Abbrechen(); };
            Closing += OnClosing;
            ProtokollVerbinden();
            // F-006: Das beim Start per XamlReader erzeugte Hilfsfenster bleibt als unsichtbares
            // Window in Application.Windows registriert. Dadurch greift "OnLastWindowClose" nie
            // und der Prozess lief nach dem Schliessen weiter. Deshalb hier ausdruecklich beenden.
            Closed += delegate { _schliessenAbgeschlossen = true; Application.Current.Shutdown(); };
            // Drag und Drop fuer Ordner/Dateien, auch direkt in die Textfelder:
            // Preview-Ereignisse am Fenster laufen vor der TextBox und verhindern das Verbotsschild.
            AllowDrop = true;
            PreviewDragOver += OnDragOver;
            PreviewDrop += OnDrop;
            DndDiagnose.Schreibe("Fenster bereit: AllowDrop=" + AllowDrop);
            // Der Overlay-Hinweis am Spuren-Button verschwindet bei der naechsten echten
            // Mausbewegung. Die kurze Sperre verhindert, dass ein vom Popup erzeugtes
            // Move-Ereignis den Hinweis sofort wieder schliesst.
            PreviewMouseMove += delegate
            {
                if (_hinweis != null && _hinweis.IsOpen
                    && (DateTime.UtcNow - _hinweisZeit).TotalMilliseconds > 150)
                    _hinweis.IsOpen = false;
            };

            if (!string.IsNullOrEmpty(quelle)) _txtQuelle.Text = quelle;
            // Ziel ist fest: die MP4 entsteht immer neben ihrer MKV.
            _txtZiel.IsReadOnly = true;
            _txtZiel.Text = Texte.ZielNebenMkv;
            _btnZiel.IsEnabled = false;

            Loaded += delegate
            {
                if (_autostart)
                {
                    // Freigabe wird erst an den tatsaechlich gestarteten Einlesevorgang gebunden.
                    Einlesen(false, true);
                }
                else if (!string.IsNullOrEmpty(_startQuelle))
                {
                    // -quelle oder ein auf die EXE gezogener Ordner: sofort einlesen (ohne Start).
                    Einlesen(false);
                }
                if (_startDateien != null && _startDateien.Length > 0)
                    DateienHinzufuegen(_startDateien, false, _autostart && string.IsNullOrEmpty(_startQuelle));






#if DEBUG_INFO
                // Testbuild: Dateiinformationen sofort oeffnen (Maus-Automation ist unzuverlaessig).
                if (_jobs.Count > 0) DateiInfoZeigen(_jobs[0], false);
#endif
            };
        }

        // ------------------------------------------------------------ Ordner

        private void OrdnerWaehlen(TextBox feld)
        {
            if (_schliessenBegonnen) return;
            using (var d = new System.Windows.Forms.FolderBrowserDialog())
            {
                d.Description = Texte.OrdnerWaehlen;
                d.ShowNewFolderButton = true;
                if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    feld.Text = d.SelectedPath;
                    Einlesen(false);
                }
            }
        }

        // Linke Statuszeile: Text und Farbe an genau einer Stelle setzen.
        private void SetzeStatus(string text, Brush farbe)
        {
            TickerAnhaengen(text, farbe);
        }

        // ------------------------------------------------------------ Laufschrift

        // Eine Protokoll- oder Statuszeile fuer die Laufschrift (Anzeige, keine zweite Logik).
        private sealed class TickerZeile
        {
            public string Text;
            public Brush Farbe;
        }

        private void TickerAnhaengen(string text, Brush farbe)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_tickerFlaeche == null)
            {
                _stLinks.Text = text;
                _stLinks.Foreground = farbe;
                return;
            }
            while (_tickerQueue.Count >= 6) _tickerQueue.Dequeue();   // nicht endlos hinterherlaufen
            TickerZeile z = new TickerZeile();
            z.Text = text;
            z.Farbe = farbe;
            _tickerQueue.Enqueue(z);
            TickerStart();
        }

        // Zeigt die naechste Zeile als vertikale Laufschrift: von unten herein, kurz stehen,
        // nach oben hinaus; danach die naechste Zeile.
        private void TickerStart()
        {
            if (_tickerLaeuft || _tickerQueue.Count == 0) return;
            TickerZeile z = _tickerQueue.Dequeue();
            _stLinks.Text = z.Text;
            _stLinks.Foreground = z.Farbe;
            double hoehe = _tickerFlaeche.ActualHeight > 0 ? _tickerFlaeche.ActualHeight : 16.0;
            if (hoehe < 4)
            {
                _tickerLaeuft = false;
                return;
            }

            // Lesezeit nach Laenge: kurze Meldungen ~2 s, lange bis 8 s.
            double halte = Math.Max(2.0, Math.Min(8.0, 1.2 + z.Text.Length * 0.05));
            double ein = 0.25, aus = 0.25;

            _tickerTransform.BeginAnimation(TranslateTransform.YProperty, null);
            _tickerTransform.Y = hoehe;   // unterhalb der sichtbaren Zeile

            DoubleAnimationUsingKeyFrames seq = new DoubleAnimationUsingKeyFrames();
            seq.Duration = new Duration(TimeSpan.FromSeconds(ein + halte + aus));
            seq.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(ein))));
            seq.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(ein + halte))));
            seq.KeyFrames.Add(new LinearDoubleKeyFrame(-hoehe, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(ein + halte + aus))));
            seq.Completed += delegate
            {
                _tickerLaeuft = false;
                TickerStart();
            };
            _tickerLaeuft = true;
            _tickerTransform.BeginAnimation(TranslateTransform.YProperty, seq, HandoffBehavior.SnapshotAndReplace);
        }

        // Beim Start und nach Abbruch: nichts Veraltetes weiterlaufen lassen.
        private void TickerLeeren()
        {
            _tickerQueue.Clear();
            _tickerLaeuft = false;
            if (_tickerTransform != null)
                _tickerTransform.BeginAnimation(TranslateTransform.YProperty, null);
            if (_stLinks != null) _stLinks.Text = "";
        }

        // ------------------------------------------------------------ Drag und Drop

        private int _dndDragOverAnzahl;
        private DateTime _dndDragOverLetztesLog = DateTime.MinValue;

        private void OnDragOver(object sender, DragEventArgs e)
        {
            // Nur Format und erlaubten Effekt pruefen; Dateipfade erst beim echten Drop auslesen.
            bool hatDateien = e.Data.GetDataPresent(DataFormats.FileDrop);
            e.Effects = hatDateien ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
            _dndDragOverAnzahl++;
            if (DndDiagnose.Aktiv
                && (_dndDragOverAnzahl == 1 || (DateTime.UtcNow - _dndDragOverLetztesLog).TotalMilliseconds >= 500))
            {
                _dndDragOverLetztesLog = DateTime.UtcNow;
                DndDiagnose.Schreibe("DragOver Nr. " + _dndDragOverAnzahl + ": FileDrop=" + hatDateien
                    + ", Effects=" + e.Effects + ", Erlaubt=" + e.AllowedEffects);
            }
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            if (_schliessenBegonnen) return;
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                DndDiagnose.Schreibe("OnDrop ohne FileDrop-Format");
                return;
            }
            string[] pfade = null;
            try
            {
                pfade = e.Data.GetData(DataFormats.FileDrop) as string[];
            }
            catch (Exception ex)
            {
                // Fehler beim Auslesen des OLE-Datenobjekts sichtbar machen, nicht still verwerfen.
                DndDiagnose.Schreibe("OnDrop GetData Fehler: " + ex);
                Protokoll.Schreibe(ProtokollStufe.Fehler, "Drag & Drop: Dateipfade nicht lesbar: " + ex.Message);
                SetzeStatus(Texte.W("Drag & Drop fehlgeschlagen: Dateipfade nicht lesbar.",
                    "Drag & drop failed: could not read file paths."), Helfer.Rot);
                return;
            }
            if (pfade == null || pfade.Length == 0)
            {
                DndDiagnose.Schreibe("OnDrop: FileDrop leer");
                return;
            }
            _dndDragOverAnzahl = 0;
            DndDiagnose.Schreibe("OnDrop: " + pfade.Length + " Pfad(e), Effects=" + e.Effects
                + ", Allowed=" + e.AllowedEffects);
            foreach (string p in pfade) DndDiagnose.Schreibe("  Drop-Pfad: " + p);
            Protokoll.Schreibe(ProtokollStufe.Info, "Drag & Drop angenommen: " + pfade.Length + " Pfad(e)");
            SetzeStatus(Texte.W(pfade.Length + " Datei(en)/Ordner werden geprüft \u2026",
                pfade.Length + " file(s)/folder(s) being checked \u2026"), Helfer.TextGrau);

            // Keine Dateisystemzugriffe im UI-Thread: Klassifikation, rekursive Ordnersuche und
            // Analyse laufen vollstaendig im Hintergrund (DateienHinzufuegen).
            DateienHinzufuegen(pfade, true);
        }

        // Baut einen Job fuer eine Quell-Datei (Ziel, Groesse, Spurenanalyse).
        // MKV: Das Ziel liegt neben der Quelle (gleicher Name, nur Endung .mp4).
        // MP4: Reparatur der Zeitstempel; Ziel ist <Name>_korrigiert.mp4 neben der Quelle,
        // die Quelle selbst wird nie ueberschrieben.
        private static string ZielPfad(string quelle)
        {
            if (string.Equals(Path.GetExtension(quelle), ".mp4", StringComparison.OrdinalIgnoreCase))
            {
                string ordner = Path.GetDirectoryName(quelle);
                string name = Path.GetFileNameWithoutExtension(quelle) + "_korrigiert.mp4";
                return string.IsNullOrEmpty(ordner) ? name : Path.Combine(ordner, name);
            }
            return Path.ChangeExtension(quelle, ".mp4");
        }

        // Verbindliche Endungspruefung fuer alle Einlesepfade (exakt .mkv, .mp4 oder .ts, Gross/Klein egal).
        // TS (MPEG-Transportstrom) wird wie MKV behandelt: Ziel ist <Name>.mp4 neben der Quelle.
        private static bool IstQuelldatei(string pfad)
        {
            if (string.IsNullOrEmpty(pfad)) return false;
            string endung = Path.GetExtension(pfad);
            return string.Equals(endung, ".mkv", StringComparison.OrdinalIgnoreCase)
                || string.Equals(endung, ".mp4", StringComparison.OrdinalIgnoreCase)
                || string.Equals(endung, ".ts", StringComparison.OrdinalIgnoreCase);
        }

        internal static List<Spur> KopieListe(List<Spur> quellen)
        {
            if (quellen == null) return null;
            List<Spur> kopie = new List<Spur>();
            foreach (Spur s in quellen) kopie.Add(s.Kopie());
            return kopie;
        }

        // out mp4NachweislichUnauffaellig ist NUR true, wenn die Datei tatsaechlich vollstaendig
        // analysiert wurde und die 23,9-Hz-Pruefung abgeschlossen unauffaellig ergab. Nicht
        // erreichbare/verschwundene Dateien, Analysefehler und Abbrueche liefern null mit false.
        private Job ErzeugeJob(string f, out bool mp4NachweislichUnauffaellig)
        {
            mp4NachweislichUnauffaellig = false;
            if (!IstQuelldatei(f)) return null;
            long groesse; DateTime mtime;
            if (!Helfer.DateiZustand(f, out groesse, out mtime)) return null;
            string cacheKey = Helfer.PfadSchluessel(f);
            int kapitel = 0;
            double containerDauer = 0;
            string analyseFehler = null;
            List<Spur> spuren = null;
            bool erfolg = false;
            ZeitBefund befund = null;

            while (true)
            {
                AnalyseLauf lauf = null;
                AnalyseLauf wartelauf = null;
                lock (_analyseCacheLock)
                {
                    AnalyseCacheEintrag vorhanden;
                    if (_analyseCache.TryGetValue(cacheKey, out vorhanden)
                        && vorhanden.Groesse == groesse && vorhanden.Mtime == mtime)
                    {
                        kapitel = vorhanden.Kapitel;
                        containerDauer = vorhanden.Dauer;
                        spuren = KopieListe(vorhanden.Spuren);
                        befund = vorhanden.Befund;
                        erfolg = true;
                    }
                    else if (_analyseInFlight.TryGetValue(cacheKey, out wartelauf))
                    {
                        // Gleichzeitige identische Anforderung: auf das Ende des laufenden Versuchs
                        // warten; der Lock wird waehrend Monitor.Wait freigegeben.
                        Monitor.Wait(_analyseCacheLock);
                    }
                    else
                    {
                        lauf = new AnalyseLauf();
                        lauf.Groesse = groesse;
                        lauf.Mtime = mtime;
                        _analyseInFlight[cacheKey] = lauf;
                    }
                }
                if (erfolg)
                {
                    // Cache-Treffer nur verwenden, wenn die Datei unveraendert erreichbar ist.
                    // Ein voruebergehender Netzwerkfehler darf weder alten Cache als gueltig
                    // ausgeben noch einen vorhandenen Job entfernen.
                    long cacheGroesse; DateTime cacheMtime;
                    if (!Helfer.DateiZustand(f, out cacheGroesse, out cacheMtime)) return null;
                    if (cacheGroesse == groesse && cacheMtime == mtime) break;
                    groesse = cacheGroesse; mtime = cacheMtime;
                    kapitel = 0; containerDauer = 0; spuren = null; befund = null; erfolg = false;
                    continue;
                }

                if (wartelauf != null)
                {
                    // Dateizustand ausserhalb der globalen Cache-Sperre pruefen.
                    long neueGroesse; DateTime neueMtime;
                    if (!Helfer.DateiZustand(f, out neueGroesse, out neueMtime)) return null;
                    bool uebernehmen = false;
                    lock (_analyseCacheLock)
                    {
                        if (wartelauf.Fertig && wartelauf.Groesse == neueGroesse && wartelauf.Mtime == neueMtime)
                        {
                            uebernehmen = true;
                            if (wartelauf.Erfolg)
                            {
                                spuren = KopieListe(wartelauf.Spuren);
                                kapitel = wartelauf.Kapitel;
                                containerDauer = wartelauf.Dauer;
                                befund = wartelauf.Befund;
                                analyseFehler = null;
                                erfolg = true;
                            }
                            else
                            {
                                spuren = null;
                                kapitel = 0;
                                containerDauer = 0;
                                analyseFehler = wartelauf.Fehler;
                                erfolg = false;
                            }
                        }
                    }
                    groesse = neueGroesse;
                    mtime = neueMtime;
                    if (uebernehmen) break;
                    continue;   // Datei inzwischen geaendert: erneut pruefen/analysieren
                }

                // Eigener Analyseversuch (In-Flight-Eintrag gesetzt). Bei Aenderung waehrend der
                // Analyse wird das Ergebnis verworfen und hoechstens ein weiteres Mal analysiert.
                long versuchGroesse = groesse;
                DateTime versuchMtime = mtime;
                const int MaxVersuche = 2;
                try
                {
                    for (int versuch = 1; versuch <= MaxVersuche; versuch++)
                    {
                        int frischesKapitel = 0;
                        double frischeDauer = 0;
                        string fehler = null;
                        List<Spur> frisch = null;
                        ZeitBefund frischerBefund = null;
                        AnalyseRoh roh = null;
                        try
                        {
                            roh = AnalysiereVoll(f, out fehler);
                            if (roh != null)
                            {
                                frisch = roh.Spuren;
                                frischesKapitel = roh.Kapitel;
                                frischeDauer = roh.Dauer;
                            }
                        }
                        catch (Exception ex) { frisch = null; roh = null; fehler = ex.Message; }
                        if (frisch != null)
                        {
                            frischerBefund = ErmittleZeitBefund(f, frisch, roh);
                            DndDiagnose.Schreibe("Zeitpruefung: " + f + ": Geprueft="
                                + (frischerBefund != null && frischerBefund.Geprueft)
                                + ", Betroffen=" + (frischerBefund != null && frischerBefund.Betroffen)
                                + ", Code=" + (frischerBefund != null ? frischerBefund.PruefCode : "null"));
                        }

                        // Dateizustand nach der Analyse ausserhalb der Cache-Sperre pruefen.
                        long nachGroesse; DateTime nachMtime;
                        bool nochDa = Helfer.DateiZustand(f, out nachGroesse, out nachMtime);
                        bool unveraendert = nochDa && nachGroesse == versuchGroesse && nachMtime == versuchMtime;
                        if (nochDa && !unveraendert)
                        {
                            if (versuch < MaxVersuche)
                            {
                                // Kontrolliert neu analysieren (begrenzt auf zwei Versuche).
                                versuchGroesse = nachGroesse;
                                versuchMtime = nachMtime;
                                lock (_analyseCacheLock)
                                {
                                    lauf.Groesse = versuchGroesse;
                                    lauf.Mtime = versuchMtime;
                                }
                                continue;
                            }
                            frisch = null;
                            fehler = Texte.AnalyseDateiGeaendert(f);
                        }
                        else if (!nochDa)
                        {
                            frisch = null;
                            fehler = Texte.AnalyseDateiGeaendert(f);
                        }

                        bool versuchErfolg = frisch != null;
                        List<Spur> ergebnisSpuren = KopieListe(frisch);
                        lock (_analyseCacheLock)
                        {
                            // Nur vollstaendig gepruefte Analysen cachen. Eine voruebergehend
                            // fehlgeschlagene PTS-Nachanalyse (ungeprueft) darf den erneuten
                            // Import derselben unveraenderten Datei nicht dauerhaft blockieren.
                            bool cacheFaehig = versuchErfolg && frischerBefund != null && frischerBefund.Geprueft;
                            if (cacheFaehig)
                            {
                                AnalyseCacheEintrag neu = new AnalyseCacheEintrag();
                                neu.Groesse = versuchGroesse;
                                neu.Mtime = versuchMtime;
                                neu.Kapitel = frischesKapitel;
                                neu.Dauer = frischeDauer;
                                neu.Spuren = KopieListe(frisch);
                                neu.Befund = frischerBefund;
                                _analyseCache[cacheKey] = neu;
                            }
                            else
                            {
                                // Fehlgeschlagene/abgebrochene Analyse nie als gueltigen Cache-Eintrag behalten.
                                _analyseCache.Remove(cacheKey);
                            }
                            lauf.Groesse = versuchGroesse;
                            lauf.Mtime = versuchMtime;
                            lauf.Erfolg = versuchErfolg;
                            lauf.Spuren = ergebnisSpuren;
                            lauf.Kapitel = frischesKapitel;
                            lauf.Dauer = frischeDauer;
                            lauf.Fehler = versuchErfolg ? null : (fehler ?? "");
                            lauf.Befund = frischerBefund;
                            lauf.Fertig = true;
                            _analyseInFlight.Remove(cacheKey);
                            Monitor.PulseAll(_analyseCacheLock);
                        }
                        spuren = ergebnisSpuren;
                        kapitel = frischesKapitel;
                        containerDauer = frischeDauer;
                        befund = frischerBefund;
                        analyseFehler = versuchErfolg ? null : (fehler ?? "");
                        erfolg = versuchErfolg;
                        groesse = versuchGroesse;
                        mtime = versuchMtime;
                        break;
                    }
                }
                catch
                {
                    // Sicherheitsnetz: wartende Anforderungen nie dauerhaft blockieren.
                    lock (_analyseCacheLock)
                    {
                        _analyseInFlight.Remove(cacheKey);
                        Monitor.PulseAll(_analyseCacheLock);
                    }
                    throw;
                }
                break;
            }

            // Eigene Tonspur der Videodatei (keine spaeter hinzugefuegte externe Datei) pruefen.
            bool ohneTonspur = false;
            if (spuren != null)
            {
                bool hatEigeneAudio = false;
                foreach (Spur s in spuren)
                    if (s.Typ == "audio" && !s.Extern) { hatEigeneAudio = true; break; }
                ohneTonspur = !hatEigeneAudio;
            }

            // MP4-Quellen werden nur zur Reparatur eines erkannten Rasterfehlers aufgenommen.
            // Eine unauffaellige MP4 ergibt keinen neuen Job (die Quelle bleibt unangetastet).
            bool istMp4 = string.Equals(Path.GetExtension(f), ".mp4", StringComparison.OrdinalIgnoreCase);
            // Nur eine nachweislich geprüfte, unauffaellige MP4 ergibt keinen Job. Eine ungeprüfte
            // oder Analysefehler-MP4 wird sichtbar aufgenommen (gekennzeichnet bzw. Fehler-Job),
            // damit sie weder still verschwindet noch faelschlich als fehlerfrei gilt.
            if (istMp4 && !ohneTonspur && spuren != null && befund != null && befund.Geprueft && !befund.Betroffen)
            {
                mp4NachweislichUnauffaellig = true;
                return null;
            }

            Job j = new Job();
            j.Quelle = f;
            j.Name = Path.GetFileName(f);
            j.Ziel = ZielPfad(f);
            j.ZielName = Path.GetFileName(j.Ziel);
            j.Groesse = groesse;
            j.QuelleMtimeUtc = mtime;
            j.Dauer = containerDauer;
            j.Befund = befund;

            if (spuren == null)
            {
                // Ein Analysefehler hat Vorrang vor einem bereits vorhandenen Ziel: die Datei
                // bleibt als Fehler mit Grund sichtbar und wird nie zur Konvertierung freigegeben.
                j.Status = JobStatus.Fehler;
                j.Fehler = string.IsNullOrEmpty(analyseFehler) ? Texte.ProbeFehlt : analyseFehler;
                j.Hinweis = j.Fehler;
            }
            else
            {
                j.Spuren = spuren;
                j.Kapitel = kapitel;
                // Bildbasierte Untertitel kann MP4 nicht aufnehmen. Erkannt wird das Track-Flag
                // (forced), ein Verdacht aus dem Spurtitel und - konservativ - der nicht
                // abschliessend pruefbare Fall ohne Flag (einzelne Forced-Einblendungen).
                j.ForcedBild = false;
                j.ForcedDetails = null;
                j.ForcedAuswahlVerlust = null;
                StringBuilder forcedDetails = new StringBuilder();
                foreach (Spur s in spuren)
                {
                    if (s.Typ != "subtitle") continue;
                    // Jede inkompatible Spur mit nachgewiesener/vermuteter Forced-Kennzeichnung
                    // braucht eine ausdrueckliche Entscheidung; bildbasierte Spuren ohne Flag
                    // bleiben konservativ "nicht abschliessend pruefbar".
                    if (!s.Kompatibel && (s.Forced || s.ForcedVerdacht || IstBildUntertitel(s.Codec)))
                    {
                        j.ForcedBild = true;
                        string art;
                        if (s.Forced) art = Texte.W("erzwungen (Track-Flag)", "forced (track flag)");
                        else if (s.ForcedVerdacht) art = Texte.W("Verdacht laut Spurtitel", "suspected from track title");
                        else art = Texte.W("Forced-Status nicht abschliessend pruefbar", "forced status not fully verifiable");
                        forcedDetails.Append("  - " + s.Bezeichnung + " (" + s.Codec + "): " + art + "\n");
                    }
                }
                if (forcedDetails.Length > 0) j.ForcedDetails = forcedDetails.ToString().TrimEnd();
                bool alleKompatibel = true;
                StringBuilder nichtKonvertierbar = new StringBuilder();
                foreach (Spur s in spuren)
                {
                    if (!s.Kompatibel && !s.Ignorierbar)
                    {
                        alleKompatibel = false;
                        if (nichtKonvertierbar.Length > 0) nichtKonvertierbar.Append("; ");
                        nichtKonvertierbar.Append(s.Bezeichnung).Append(" (").Append(s.Codec).Append("): ")
                            .Append(s.Grund ?? Texte.InkompatibelText(""));
                    }
                    if (s.Typ == "subtitle") j.Untertitel++;
                    if (s.Typ == "video" && s.TypNr > 0) j.WeitereVideo++;
                }
                bool mp4ReparaturBestaetigt = !istMp4 || (befund != null && befund.Betroffen);
                j.OhneTonspur = ohneTonspur;
                j.AuswahlBestaetigt = alleKompatibel && mp4ReparaturBestaetigt && !ohneTonspur;
                if (nichtKonvertierbar.Length > 0)
                    j.Hinweis = Texte.W("Nicht MP4-kompatibel - Konvertierung gesperrt: ",
                        "Not MP4-compatible - conversion blocked: ") + nichtKonvertierbar.ToString();
                // Fehlende Tonspur ist ein harter Fehler und hat Vorrang vor Vorhanden/Auswahl.
                // Vorhandene Zieldateien und MP4-Rasterbefunde unterdruecken ihn nicht.
                if (ohneTonspur)
                {
                    j.Status = JobStatus.Fehler;
                    j.Fehler = Texte.OhneTonspurGrund;
                    j.Hinweis = Texte.OhneTonspurHinweis;
                }
                // Vorhanden hat nur fuer tatsaechlich konvertierbare Dateien Vorrang. Nicht
                // konvertierbare (z. B. inkompatibler Hauptvideocodec) bleiben als Auswahl
                // sichtbar und gelangen nie in eine Ueberschreibabfrage oder Konvertierung.
                else if (!j.AuswahlBestaetigt || !HatKonvertierbareHauptspur(j))
                    j.Status = JobStatus.Auswahl;
                else if (File.Exists(j.Ziel)) { j.Status = JobStatus.Vorhanden; j.Prozent = 0; }
            }
            if (befund != null && befund.Betroffen && !j.OhneTonspur)
            {
                string bug = Texte.BugHinweis(befund.P, befund.Q, befund.RasterFps);
                j.Hinweis = string.IsNullOrEmpty(j.Hinweis) ? bug : j.Hinweis + "\n" + bug;
            }
            else if (befund != null && !befund.Geprueft && !j.OhneTonspur)
            {
                j.Hinweis = string.IsNullOrEmpty(j.Hinweis)
                    ? Texte.ZeitNichtPruefbar : j.Hinweis + "\n" + Texte.ZeitNichtPruefbar;
                if (istMp4)
                    j.Hinweis += "\n" + Texte.Mp4NichtBestaetigt;
            }
            return j;
        }

        // Ergaenzt die Liste um ausgewaehlte Dateien und/oder Ordner (keine Duplikate, bestehende
        // bleiben). Klassifikation, rekursive Ordnersuche und Analyse (ffprobe) laufen vollstaendig
        // im Hintergrund; waehrend eines Laufs wandern neue Dateien in die Schlange.
        private void DateienHinzufuegen(string[] pfade, bool ausDrop = false, bool startNachImport = false)
        {
            if (_schliessenBegonnen) return;
            if (pfade == null || pfade.Length == 0) return;

            // Quelle anzeigen: Ordner der ersten hinzugefuegten Datei, solange das Feld leer ist
            // (bei Drag & Drop wird die Anzeige nach der Hintergrund-Klassifikation gesetzt).
            if (!ausDrop && string.IsNullOrEmpty(_txtQuelle.Text.Trim()))
            {
                string quellOrdner = Path.GetDirectoryName(pfade[0]);
                if (!string.IsNullOrEmpty(quellOrdner)) _txtQuelle.Text = quellOrdner;
            }

            int id = _einleseId;
            CancellationToken token = _scanCts.Token;
            // Laufzugehoerigkeit bereits beim Ausloesen festhalten (UI-Thread): Nur eine manuelle
            // Zugabe, die waehrend genau dieses laufenden Auftrags ausgeloest wurde, darf spaeter
            // in dessen Warteschlange wandern. Vor dem Autostart ausgeloeste Zugaben haben 0.
            int ausloeseLaufId = (!startNachImport && _laeuft) ? _laufId : 0;
            DndDiagnose.Schreibe("DateienHinzufuegen: " + pfade.Length + " Pfad(e), id=" + id
                + ", LaufId=" + ausloeseLaufId + ", Startimport=" + startNachImport
                + ", TokenAbgebrochen=" + token.IsCancellationRequested);
            Task.Run(new Action(delegate { DateienHinzufuegenArbeit(pfade, ausDrop, id, token, startNachImport, ausloeseLaufId); }));
        }

        // Ergebnis einer Uebernahme in die sichtbare Liste (UI-Thread).
        private sealed class UebernahmeErgebnis
        {
            public readonly List<Job> Hinzu = new List<Job>();
            public int Neu;
            public int Aktualisiert;
            public int Unveraendert;
        }

        // Hintergrundarbeit fuer DateienHinzufuegen: klassifiziert Pfade, durchsucht Ordner mit
        // Abbruchpruefung, analysiert ausschliesslich exakte .mkv/.mp4-Dateien und uebernimmt nur im
        // noch gueltigen Einlesevorgang (gleiche ID, nicht abgebrochen, nicht geschlossen).
        // Jede Datei wird einzeln analysisert, einzeln sofort in die Liste uebernommen und ein
        // Fehler einer Datei verwirft die uebrigen gueltigen Dateien nicht.
        private void DateienHinzufuegenArbeit(string[] pfade, bool ausDrop, int id, CancellationToken token,
            bool startNachImport = false, int ausloeseLaufId = 0)
        {
            try
            {
                DndDiagnose.Schreibe("Arbeit Start: " + pfade.Length + " Pfad(e), id=" + id + ", Drop=" + ausDrop);
                token.ThrowIfCancellationRequested();
                if (id != _einleseId) { DndDiagnose.Schreibe("Arbeit verworfen: id " + id + " != " + _einleseId); return; }

                List<string> dateien = new List<string>();
                List<string> ordner = new List<string>();
                List<string> abgewiesen = new List<string>();
                foreach (string p in pfade)
                {
                    if (token.IsCancellationRequested || id != _einleseId) return;
                    if (string.IsNullOrEmpty(p)) { abgewiesen.Add("(leerer Pfad)"); continue; }
                    bool istOrdner = false, istDatei = false;
                    try { istOrdner = Directory.Exists(p); } catch { }
                    if (istOrdner) { ordner.Add(p); DndDiagnose.Schreibe("  Ordner: " + p); continue; }
                    try { istDatei = File.Exists(p); } catch { }
                    if (istDatei) { dateien.Add(p); DndDiagnose.Schreibe("  Datei: " + p); continue; }
                    abgewiesen.Add(p + " (nicht gefunden oder nicht erreichbar)");
                    DndDiagnose.Schreibe("  Abgewiesen (nicht erreichbar): " + p);
                }

                List<string> gefunden = new List<string>();
                HashSet<string> gesehen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string f in dateien)
                {
                    if (!IstQuelldatei(f))
                    {
                        abgewiesen.Add(f + " (nicht unterstuetzt: " + (Path.GetExtension(f) ?? "") + ")");
                        DndDiagnose.Schreibe("  Abgewiesen (Endung): " + f);
                        continue;
                    }
                    string key = Helfer.PfadSchluessel(f);
                    if (gesehen.Add(key)) gefunden.Add(f);
                }
                foreach (string o in ordner)
                {
                    token.ThrowIfCancellationRequested();
                    if (id != _einleseId) return;
                    List<string> hindernisse;
                    int verknuepfungen;
                    try
                    {
                        List<string> ordnerDateien = SucheQuellen(o, token, out hindernisse, out verknuepfungen);
                        ProtokollSuche(o, hindernisse, verknuepfungen);
                        foreach (string f in ordnerDateien)
                        {
                            if (!IstQuelldatei(f)) continue;
                            string key = Helfer.PfadSchluessel(f);
                            if (gesehen.Add(key)) gefunden.Add(f);
                        }
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        abgewiesen.Add(o + " (Ordner nicht lesbar: " + ex.Message + ")");
                        Protokoll.Schreibe(ProtokollStufe.Warnung, "Ordner nicht lesbar: " + o + ": " + ex.Message);
                    }
                }

                string quelleAnzeige = null;
                if (ausDrop)
                {
                    if (ordner.Count > 0) quelleAnzeige = ordner[0];
                    else if (dateien.Count > 0)
                    {
                        try { quelleAnzeige = Path.GetDirectoryName(dateien[0]); } catch { }
                    }
                }
                if (!string.IsNullOrEmpty(quelleAnzeige))
                {
                    AufUi(delegate
                    {
                        if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                        _txtQuelle.Text = quelleAnzeige;
                    });
                }
                if (dateien.Count == 0 && ordner.Count == 0)
                {
                    // Nichts verwertbar: Grund sichtbar machen statt still zu verwerfen.
                    if (abgewiesen.Count > 0)
                    {
                        AufUi(delegate
                        {
                            if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                            ImportAbschluss(new UebernahmeErgebnis(), abgewiesen, ausDrop, pfade.Length);
                        });
                    }
                    return;
                }

                UebernahmeErgebnis gesamt = new UebernahmeErgebnis();
                int veraltetEntfernt = 0;
                foreach (string f in gefunden)
                {
                    token.ThrowIfCancellationRequested();
                    if (id != _einleseId) { DndDiagnose.Schreibe("Arbeit verworfen vor " + f); return; }
                    Job j = null;
                    bool mp4NachweislichUnauffaellig = false;
                    try { j = ErzeugeJob(f, out mp4NachweislichUnauffaellig); }
                    catch (Exception ex)
                    {
                        // Eine fehlerhafte Datei darf die uebrigen Dateien des Drops nicht verwerfen.
                        abgewiesen.Add(f + " (" + ex.Message + ")");
                        DndDiagnose.Schreibe("  Analyse-Ausnahme: " + f + ": " + ex.Message);
                        continue;
                    }
                    if (j == null)
                    {
                        string grund;
                        if (!IstQuelldatei(f)) grund = "nicht unterstuetzt";
                        else if (string.Equals(Path.GetExtension(f), ".mp4", StringComparison.OrdinalIgnoreCase)
                            && mp4NachweislichUnauffaellig)
                        {
                            grund = "MP4 ohne 23,9-Hz-Rasterfehler - kein Reparaturbedarf";
                            // Nur nach positivem Nachweis einer abgeschlossenen, unauffaelligen
                            // Analyse den veralteten Listeneintrag bereinigen (nie die Datei).
                            bool entfernt = false;
                            AufUi(delegate
                            {
                                if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                                entfernt = VeraltetenEintragEntfernen(f, id);
                            });
                            if (token.IsCancellationRequested || id != _einleseId) return;
                            if (entfernt)
                            {
                                veraltetEntfernt++;
                                DndDiagnose.Schreibe("  Veralteter MP4-Eintrag entfernt (jetzt geprueft unauffaellig): " + f);
                                continue;
                            }
                        }
                        else if (string.Equals(Path.GetExtension(f), ".mp4", StringComparison.OrdinalIgnoreCase))
                            grund = "MP4 nicht lesbar oder Analyse nicht abgeschlossen - kein Nachweis unauffaellig";
                        else grund = "nicht lesbar oder nicht erreichbar";
                        abgewiesen.Add(f + " (" + grund + ")");
                        DndDiagnose.Schreibe("  Abgewiesen (" + grund + "): " + f);
                        continue;
                    }
                    if (token.IsCancellationRequested || id != _einleseId) return;
                    if (startNachImport) j.StartimportZugehoerig = true;
                    else j.AusloeseLaufId = ausloeseLaufId;

                    // Sofort nach der Analyse genau diese Datei in die Liste uebernehmen, damit
                    // bei langsamen Netzwerkzugriffen nicht alle Dateien bis zum Batch-Ende warten.
                    UebernahmeErgebnis einzeln = null;
                    List<Job> eine = new List<Job>();
                    eine.Add(j);
                    AufUi(delegate
                    {
                        if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                        einzeln = HinzugefuegtUebernehmen(eine, id, false, false);
                    });
                    if (token.IsCancellationRequested || id != _einleseId) return;
                    if (einzeln != null)
                    {
                        gesamt.Hinzu.AddRange(einzeln.Hinzu);
                        gesamt.Neu += einzeln.Neu;
                        gesamt.Aktualisiert += einzeln.Aktualisiert;
                        gesamt.Unveraendert += einzeln.Unveraendert;
                        DndDiagnose.Schreibe("  Uebernommen: " + f + " (neu=" + einzeln.Neu
                            + ", aktualisiert=" + einzeln.Aktualisiert + ", unveraendert=" + einzeln.Unveraendert + ")");
                    }
                }
                if (token.IsCancellationRequested || id != _einleseId) return;

                AufUi(delegate
                {
                    if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                    ImportAbschluss(gesamt, abgewiesen, ausDrop, pfade.Length, veraltetEntfernt);
                    // Die Autostart-Freigabe ist ausschliesslich an genau diesen Startimport
                    // gebunden (lokales Flag). Manuelle parallele Zugaben oder spaetere Importe
                    // koennen sie weder erhalten noch ausloesen; bei Abbruch/Fehler verfaellt sie.
                    if (startNachImport && !_laeuft)
                    {
                        bool hatStart = false;
                        foreach (Job sj in _jobs)
                            if (sj != null && sj.StartimportZugehoerig) { hatStart = true; break; }
                        if (hatStart) Starten(true);
                    }
                });
            }
            catch (OperationCanceledException)
            {
                DndDiagnose.Schreibe("Arbeit abgebrochen (id=" + id + ")");
            }
            catch (Exception ex)
            {
                DndDiagnose.Schreibe("Arbeit Fehler (id=" + id + "): " + ex);
                if (token.IsCancellationRequested || id != _einleseId) return;
                AufUi(delegate
                {
                    if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                    SetzeStatus(Texte.EinleseFehler(ex.Message), Helfer.Rot);
                    Protokoll.Schreibe(ProtokollStufe.Fehler, "Hinzufuegen fehlgeschlagen: " + ex.Message);
                });
            }
        }

        // Schliesst einen Drop bzw. eine Zugabe ab: eine Statuszeile fuer den gesamten Vorgang,
        // Protokoll der abgewiesenen Pfade und einmalig der Hinweis-Dialog fuer den 23,9-Hz-Bug.
        private void ImportAbschluss(UebernahmeErgebnis ges, List<string> abgewiesen, bool ausDrop, int abgelegt,
            int veraltetEntfernt = 0)
        {
            int abw = abgewiesen != null ? abgewiesen.Count : 0;
            string statusText;
            if (ges.Neu > 0) statusText = Texte.Hinzugefuegt(ges.Neu);
            else if (ges.Aktualisiert > 0) statusText = Texte.W("Datei geändert und neu analysiert.", "File changed and re-analyzed.");
            else if (ges.Unveraendert > 0)
                statusText = Texte.W(ges.Unveraendert + " Datei(en) bereits in der Liste.",
                    ges.Unveraendert + " file(s) already in the list.");
            else statusText = Texte.NichtsHinzugefuegt;
            if (ges.Neu > 0 && ges.Unveraendert > 0)
                statusText += Texte.W(" " + ges.Unveraendert + " bereits vorhanden.",
                    " " + ges.Unveraendert + " already present.");
            if (ges.Neu > 0 && ges.Aktualisiert > 0)
                statusText += Texte.W(" " + ges.Aktualisiert + " aktualisiert.",
                    " " + ges.Aktualisiert + " updated.");
            if (veraltetEntfernt > 0)
                statusText += Texte.W(" " + veraltetEntfernt + " veralteten Listeneintrag entfernt (MP4 jetzt geprüft unauffällig).",
                    " " + veraltetEntfernt + " stale list entry removed (MP4 now verified unaffected).");
            if (abw > 0)
            {
                statusText += Texte.W(" " + abw + " Datei(en) abgewiesen: ", " " + abw + " file(s) rejected: ")
                    + abgewiesen[0];
            }
            Job fehlerJob = null;
            foreach (Job fj in ges.Hinzu)
                if (fj != null && fj.Status == JobStatus.Fehler && !string.IsNullOrEmpty(fj.Fehler)) { fehlerJob = fj; break; }
            if (fehlerJob != null)
                statusText += Texte.W(" Fehler: ", " Error: ") + fehlerJob.Name + ": " + fehlerJob.Fehler;
            statusText += BugStatusText(ges.Hinzu);
            Brush farbe = (fehlerJob != null || (abw > 0 && ges.Neu == 0 && ges.Aktualisiert == 0))
                ? Helfer.Rot : ((ges.Neu > 0 || veraltetEntfernt > 0) ? Helfer.TextGrau : Helfer.Grau);
            SetzeStatus(statusText, farbe);

            if (abgewiesen != null)
            {
                foreach (string a in abgewiesen)
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Abgewiesen: " + a);
            }
            string summe = "Import " + (ausDrop ? "per Drag & Drop" : "per Zugabe") + ": " + abgelegt
                + " abgelegt, " + ges.Neu + " neu, " + ges.Aktualisiert + " aktualisiert, "
                + ges.Unveraendert + " bereits vorhanden, " + abw + " abgewiesen"
                + (veraltetEntfernt > 0 ? ", " + veraltetEntfernt + " veraltete Listeneintraege entfernt" : "");
            if (veraltetEntfernt > 0)
                Protokoll.Schreibe(ProtokollStufe.Info, veraltetEntfernt
                    + " veraltete Listeneintraege entfernt: MP4 jetzt nachweislich unauffaellig, kein Reparaturbedarf");
            Protokoll.Schreibe(abw > 0 && ges.Neu == 0 && ges.Aktualisiert == 0 ? ProtokollStufe.Warnung : ProtokollStufe.Info, summe);
            DndDiagnose.Schreibe(summe);
            BugHinweisDialog(ges.Hinzu);
        }

        // Fuehrt eine UI-Aktion aus der Hintergrundarbeit aus. Nur ein abgebrochener/shutdown-bedingter
        // Dispatcher-Aufruf wird still uebergangen; echte Fehler der Aktion werden weitergegeben
        // und damit im aufrufenden Hintergrund-Catch sichtbar gemeldet.
        private void AufUi(Action aktion)
        {
            try
            {
                if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                Dispatcher.Invoke(aktion);
            }
            catch (TaskCanceledException) { }
            catch (InvalidOperationException)
            {
                if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                throw;
            }
        }

        // Entfernt einen veralteten, nicht laufenden Listeneintrag derselben Datei (nur UI-Liste,
        // niemals die Quelldatei). Verwendet, wenn eine zuvor ungepruefte MP4 beim erneuten Import
        // nachweislich unauffaellig ist und daher kein Job mehr entsteht.
        private bool VeraltetenEintragEntfernen(string quelle, int id)
        {
            if (_schliessenBegonnen || id != _einleseId) return false;
            string key = Helfer.PfadSchluessel(quelle);
            Job alt = null;
            foreach (Job a in _alleJobs)
                if (a != null && !string.IsNullOrEmpty(a.Quelle)
                    && string.Equals(Helfer.PfadSchluessel(a.Quelle), key, StringComparison.OrdinalIgnoreCase))
                { alt = a; break; }
            if (alt == null) return false;
            if (alt.Status == JobStatus.Aktiv || alt.Status == JobStatus.Pruefung) return false;
            WarteschlangeEntfernen(alt);
            _jobs.Remove(alt);
            _alleJobs.Remove(alt);
            _zusatzJobs.Remove(key);
            _bytesGesamt = Math.Max(0, _bytesGesamt - alt.Groesse);
            if (alt.Status == JobStatus.Fertig) _anzahlFertig = Math.Max(0, _anzahlFertig - 1);
            _anzahlGesamt = _alleJobs.Count;
            _lblMkvKopf.Text = Texte.MitAnzahl(Texte.MkvKopf, _anzahlGesamt);
            StatistikAktualisieren();
            Protokoll.Schreibe(ProtokollStufe.Info, "Veralteter Listeneintrag entfernt (MP4 jetzt geprueft unauffaellig, kein Reparaturbedarf): " + alt.Name);
            return true;
        }

        // Bewahrt bestaetigte Spurauswahl und manuelle Spur-Einstellungen (Sprache, Titel,
        // Standard, Extraktion, Versatz) sowie hinzugefuegte externe Tonspuren bei einer
        // Wiederanalyse derselben unveraenderten Datei.
        private static void UebernehmeBestaetigteEinstellungen(Job alt, Job neu)
        {
            if (alt == null || neu == null || alt.Spuren == null || neu.Spuren == null) return;
            foreach (Spur n in neu.Spuren)
            {
                if (n.Extern) continue;
                Spur o = null;
                foreach (Spur a in alt.Spuren)
                {
                    if (a == null || a.Extern) continue;
                    if (a.DateiIndex == n.DateiIndex && a.Typ == n.Typ
                        && string.Equals(a.Codec, n.Codec, StringComparison.OrdinalIgnoreCase))
                    { o = a; break; }
                }
                if (o == null) continue;
                n.Ausgewaehlt = o.Ausgewaehlt;
                n.Extrahieren = o.Extrahieren;
                n.SpracheCode = o.SpracheCode;
                n.Titel = o.Titel;
                n.Standard = o.Standard;
                n.VersatzMs = o.VersatzMs;
                n.VersatzText = o.VersatzMs != 0 ? o.VersatzMs.ToString(CultureInfo.InvariantCulture) : "";
            }
            // Vom Benutzer hinzugefuegte externe Tonspuren existieren in der frischen Analyse nicht.
            foreach (Spur a in alt.Spuren)
                if (a != null && a.Extern) neu.Spuren.Add(a.Kopie());
            neu.AuswahlBestaetigt = true;
        }

        // Uebernimmt die im Hintergrund analysierten Dateien in die Liste (UI-Thread).
        // dialogAnzeigen/statusAnzeigen sind fuer die Einzeluebernahme waehrend eines Drops
        // abgeschaltet; dort erfolgen Status und Dialog einmal im ImportAbschluss.
        private UebernahmeErgebnis HinzugefuegtUebernehmen(List<Job> erzeugt, int id,
            bool dialogAnzeigen = true, bool statusAnzeigen = true)
        {
            if (_schliessenBegonnen) return null;
            if (id != _einleseId) return null;
            UebernahmeErgebnis ergebnis = new UebernahmeErgebnis();
            int neu = 0;
            int aktualisiert = 0;
            List<Job> hinzu = ergebnis.Hinzu;
            foreach (Job j in erzeugt)
            {
                if (j == null || string.IsNullOrEmpty(j.Quelle)) continue;
                if (!IstQuelldatei(j.Quelle)) continue;
                string key = Helfer.PfadSchluessel(j.Quelle);
                Job alt = null;
                foreach (Job a in _alleJobs)
                    if (a != null && !string.IsNullOrEmpty(a.Quelle)
                        && string.Equals(Helfer.PfadSchluessel(a.Quelle), key, StringComparison.OrdinalIgnoreCase))
                    {
                        alt = a;
                        break;
                    }
                bool ersetzt = false;
                if (alt != null && _jobs.Contains(alt))
                {
                    // Bereits sichtbar: Bei unveraenderter Datei kein doppelter Job (die Analyse
                    // kam aus dem Cache). Wurde die Datei geaendert, wird der sichtbare Eintrag
                    // durch das frische Analyseergebnis ersetzt, damit keine veralteten Spuren
                    // stehen bleiben; laufende/gepruefte Auftraege bleiben unberuehrt.
                    // Fehlerhafte Jobs (z.B. nach einem fehlgeschlagenen Analyseversuch) gelten
                    // nicht als gueltiger Bestand: ein erneuter Versuch aktualisiert sie, auch
                    // wenn Groesse und Aenderungszeit der Datei unveraendert sind.
                    bool altFehler = alt.Status == JobStatus.Fehler || alt.Spuren == null;
                    // Ungepruefte Analysen sind kein gueltiger Cache-Ersatz: ein erneuter Import
                    // derselben unveraenderten Datei darf sie durch ein geprueftes Ergebnis ersetzen.
                    bool altUngeprueft = alt.Befund == null || !alt.Befund.Geprueft;
                    bool dateiUnveraendert = alt.Groesse == j.Groesse && alt.QuelleMtimeUtc == j.QuelleMtimeUtc;
                    bool geaendert = altFehler || altUngeprueft || !dateiUnveraendert;
                    bool altAktiv = alt.Status == JobStatus.Aktiv || alt.Status == JobStatus.Pruefung;
                    if (!geaendert || altAktiv)
                    {
                        if (_einleseLaeuft) _zusatzJobs[key] = j;
                        ergebnis.Unveraendert++;
                        DndDiagnose.Schreibe("  Bereits vorhanden: " + j.Quelle);
                        continue;
                    }
                    // Unveraenderte Datei, aber neue Analyse (z. B. zuvor ungeprueft): bestaetigte
                    // Spurauswahl und manuelle Einstellungen des vorhandenen Jobs erhalten.
                    if (dateiUnveraendert && alt.AuswahlBestaetigt && alt.Spuren != null && j.Spuren != null)
                        UebernehmeBestaetigteEinstellungen(alt, j);
                    WarteschlangeEntfernen(alt);
                    int jidx = _jobs.IndexOf(alt);
                    if (jidx >= 0) _jobs[jidx] = j; else _jobs.Add(j);
                    int aidx = _alleJobs.IndexOf(alt);
                    if (aidx >= 0) _alleJobs[aidx] = j; else _alleJobs.Add(j);
                    _bytesGesamt -= alt.Groesse;
                    if (_einleseLaeuft) _zusatzJobs[key] = j;
                    ersetzt = true;
                }
                else if (alt != null)
                {
                    // Historischer, fertiger/ausgeblendeter Eintrag (nur noch in _alleJobs):
                    // ausdrueckliche erneute Zugabe macht ihn wieder sichtbar. Der alte Eintrag
                    // wird durch die frische Analyse ersetzt, damit keine Duplikate entstehen und
                    // zwischenzeitliche Aenderungen beruecksichtigt sind.
                    int idx = _alleJobs.IndexOf(alt);
                    if (idx >= 0)
                    {
                        _alleJobs[idx] = j;
                        _bytesGesamt -= alt.Groesse;
                    }
                    else _alleJobs.Add(j);
                    if (_einleseLaeuft) _zusatzJobs[key] = j;
                    _jobs.Add(j);
                    ersetzt = true;
                }
                else
                {
                    if (_einleseLaeuft) _zusatzJobs[key] = j;
                    _jobs.Add(j);
                    _alleJobs.Add(j);
                }
                // Neue Quellen sofort in den Schutz des laufenden Auftrags aufnehmen.
                QuellkonfliktSetzen(j, false);
                hinzu.Add(j);
                _bytesGesamt += j.Groesse;
                ProtokollDatei(j);
                if (ersetzt) aktualisiert++;
                else neu++;

                if (j.Status == JobStatus.Vorhanden)
                {
                    // vorhandene MP4: keine Konvertierung, aber Konflikt bleibt sichtbar
                }
                else if (!string.IsNullOrEmpty(j.Sperre))
                {
                    // gesperrt: nicht in die Warteschlange
                }
                else if (j.Status == JobStatus.Fehler || j.Spuren == null)
                {
                    // Analysefehler bleiben Fehler: niemals auf Wartet zuruecksetzen, niemals
                    // einreihen, Fehlermeldung und Hinweis unangetastet lassen.
                }
                else if (!j.AuswahlBestaetigt || !HatKonvertierbareHauptspur(j))
                {
                    // Lesbar, aber (noch) nicht konvertierbar: sichtbar als Auswahl stehen lassen,
                    // nicht in die Warteschlange aufnehmen.
                    j.Status = JobStatus.Auswahl;
                }
                else if (_laeuft)
                {
                    // Nur eine manuelle Zugabe, die bewusst waehrend genau dieses laufenden
                    // Auftrags ausgeloest wurde, wird in dessen Warteschlange ergaenzt. Vor dem
                    // Autostart ausgeloeste Zugaben (AusloeseLaufId 0) und fremde Lauf-IDs bleiben
                    // unangetastet als Wartet in der Liste - unabhaengig vom Analyseabschlusszeitpunkt.
                    bool gehoertZuDiesemLauf = !j.StartimportZugehoerig
                        && j.AusloeseLaufId != 0 && j.AusloeseLaufId == _laufId;
                    if (gehoertZuDiesemLauf)
                    {
                        j.Prozent = 0;
                        if (Einreihen(j)) j.Status = JobStatus.Wartet;
                        else j.Status = JobStatus.Auswahl;
                    }
                }
            }
            // Kumulativ: die Gesamtzahl ist die Zahl aller Dateien des Laufs (auch der bereits
            // fertigen, aus der Liste entfernten) - genau der Nenner des Gesamtfortschritts.
            _anzahlGesamt = _alleJobs.Count;
            _lblMkvKopf.Text = Texte.MitAnzahl(Texte.MkvKopf, _anzahlGesamt);
            StatistikAktualisieren();
            ergebnis.Neu = neu;
            ergebnis.Aktualisiert = aktualisiert;
            if (statusAnzeigen)
            {
                string statusText = neu > 0 ? Texte.Hinzugefuegt(neu)
                    : aktualisiert > 0 ? Texte.W("Datei geändert und neu analysiert.", "File changed and re-analyzed.")
                    : ergebnis.Unveraendert > 0
                        ? Texte.W(ergebnis.Unveraendert + " Datei(en) bereits in der Liste.", ergebnis.Unveraendert + " file(s) already in the list.")
                        : Texte.NichtsHinzugefuegt;
                statusText += BugStatusText(hinzu);
                SetzeStatus(statusText, neu > 0 ? Helfer.TextGrau : Helfer.Grau);
            }
            if (neu > 0)
                Protokoll.Schreibe(ProtokollStufe.Info, neu + " Datei(en) hinzugefuegt (" + _anzahlGesamt + " im Lauf)");
            if (aktualisiert > 0)
                Protokoll.Schreibe(ProtokollStufe.Warnung, aktualisiert + " geänderte Datei(en) neu analysiert und ersetzt");
            if (dialogAnzeigen) BugHinweisDialog(hinzu);
            if (_laeuft && !_pausiert) StarteNaechsten();
            _pruefungStopp = false;
            AudioPruefungEinreihen(hinzu);
            return ergebnis;
        }

        // Entf in der fokussierten Dateiliste: markierte, nicht laufende Dateien aus der Liste
        // nehmen. Es werden ausschliesslich Listeneintraege entfernt - MKV, MP4 und Untertitel
        // auf der Platte bleiben unberuehrt. Laufende bzw. in Pruefung befindliche Dateien sind
        // geschuetzt. Ohne Markierung passiert nichts.
        private void ListeEntfernen(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Delete) return;
            List<Job> weg = new List<Job>();
            foreach (object o in _liste.SelectedItems)
            {
                Job j = o as Job;
                if (j != null && !weg.Contains(j)) weg.Add(j);
            }
            if (weg.Count == 0) return;
            e.Handled = true;

            int entfernt = 0, geschuetzt = 0;
            List<Job> wartend = new List<Job>();
            foreach (Job j in weg)
            {
                if (j.Status == JobStatus.Aktiv || j.Status == JobStatus.Pruefung) { geschuetzt++; continue; }
                if (j.Status == JobStatus.Wartet || j.Status == JobStatus.Bereit) wartend.Add(j);
                _jobs.Remove(j);
                _alleJobs.Remove(j);
                _bytesGesamt -= j.Groesse;
                if (j.Status == JobStatus.Fertig)
                    _anzahlFertig = Math.Max(0, _anzahlFertig - 1);
                entfernt++;
            }
            if (_bytesGesamt < 0) _bytesGesamt = 0;

            // Warteschlange ohne die entfernten Auftraege neu aufbauen.
            if (wartend.Count > 0 && _warteschlange.Count > 0)
            {
                List<Job> rest = new List<Job>();
                while (_warteschlange.Count > 0)
                {
                    Job q = _warteschlange.Dequeue();
                    if (!wartend.Contains(q)) rest.Add(q);
                }
                foreach (Job q in rest) _warteschlange.Enqueue(q);
            }

            _anzahlGesamt = _alleJobs.Count;
            _lblMkvKopf.Text = Texte.MitAnzahl(Texte.MkvKopf, _anzahlGesamt);
            StatistikAktualisieren();
            string text = entfernt > 0 ? Texte.Entfernt(entfernt) : "";
            if (geschuetzt > 0)
                text = (text.Length > 0 ? text + " " : "") + Texte.EntferntGeschuetzt(geschuetzt);
            if (text.Length > 0) SetzeStatus(text, Helfer.TextGrau);
            Protokoll.Schreibe(ProtokollStufe.Info, "Aus der Liste entfernt: " + entfernt
                + (geschuetzt > 0 ? ", geschuetzt (laufend): " + geschuetzt : ""));

            // Laufender Lauf: entfernte Wartende koennen einen freien Platz nachruecken lassen;
            // ist nichts mehr offen, wird der Lauf regulaer abgeschlossen.
            if (_laeuft)
            {
                if (AktiveAnzahl() == 0 && _warteschlange.Count == 0) Abschluss();
                else if (!_pausiert) StarteNaechsten();
            }
        }

        // Windows-Dateiauswahl (Explorer-Stil, Mehrfachauswahl, MKV-Filter).
        private void DateienWaehlen()
        {
            if (_schliessenBegonnen) return;
            // Waehrend eines Laufs werden neue Dateien nur ergaenzt, nicht neu eingelesen.
            Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog();
            d.Title = Texte.DateienWaehlen;
            d.Filter = Texte.MkvFilter;
            d.Multiselect = true;
            d.CheckFileExists = true;

            string letzter = Helfer.LetzterOrdner();
            if (!string.IsNullOrEmpty(letzter) && Directory.Exists(letzter)) d.InitialDirectory = letzter;
            else
            {
                string q = _txtQuelle.Text.Trim();
                if (q.Length > 0 && Directory.Exists(q)) d.InitialDirectory = q;
            }

            if (d.ShowDialog() != true) return;   // Abbruch: nichts aendern

            string ordner = Path.GetDirectoryName(d.FileNames[0]);
            if (!string.IsNullOrEmpty(ordner))
            {
                Helfer.LetzterOrdnerMerken(ordner);
                if (string.IsNullOrEmpty(_txtQuelle.Text.Trim()) || !Directory.Exists(_txtQuelle.Text.Trim()))
                    _txtQuelle.Text = ordner;
            }
            DateienHinzufuegen(d.FileNames);
        }

        // ------------------------------------------------------------ Einlesen

        private int _einleseId;
        // Einlese-ID, fuer die nach erfolgreichem Einlesen automatisch gestartet werden darf (0 = keine).
        private int _autostartEinleseId;
        private bool _einleseLaeuft;
        // Gemeinsamer Abbruch-/Gueltigkeitsrahmen fuer den aktuellen Einlesevorgang (Vollscan und
        // gleichzeitige Zugaben). Ein neues Einlesen, Abbruch oder Schliessen entwertet ihn.
        private CancellationTokenSource _scanCts = new CancellationTokenSource();
        // Waehrend eines laufenden Vollscans ausdruecklich hinzugefuegte Jobs (Schluessel -> Job);
        // sie bleiben beim Ersetzen der Liste durch das Scanergebnis erhalten, auch wenn der
        // historische Eintrag nur noch in _alleJobs stand und nicht mehr in _jobs sichtbar war.
        private readonly Dictionary<string, Job> _zusatzJobs = new Dictionary<string, Job>(StringComparer.OrdinalIgnoreCase);

        private CancellationToken NeuenScanStarten()
        {
            try { _scanCts.Cancel(); } catch { }
            _scanCts = new CancellationTokenSource();
            return _scanCts.Token;
        }

        private void ScanAbbrechen()
        {
            try { _scanCts.Cancel(); } catch { }
        }

        // Startet das Einlesen im Hintergrund: Suche und ffprobe-Analyse laufen ausserhalb des
        // UI-Threads, die Oberflaeche bleibt bedienbar. Ein neues Einlesen entwertet das alte.
        // startNachEinlesen gilt nur fuer genau diesen Aufruf und nur bei gueltiger Quelle.
        private void Einlesen(bool mitMeldung, bool startNachEinlesen = false)
        {
            // Jede neue Einlese-Anforderung verwirft eine fruehere Autostart-Freigabe.
            _autostartEinleseId = 0;
            if (_schliessenBegonnen) return;
            if (_laeuft) return;

            string quelle = _txtQuelle.Text.Trim();
            if (quelle.Length == 0)
            {
                SetzeStatus(Texte.QuellordnerFehlt, Helfer.Rot);
                return;
            }

            int id = ++_einleseId;
            if (startNachEinlesen) _autostartEinleseId = id;
            _einleseLaeuft = true;
            _zusatzJobs.Clear();
            CancellationToken token = NeuenScanStarten();
            AudioPruefungBeenden();
            _pruefungStopp = false;
            SetzeStatus(Texte.EinlesenLaeuft, Helfer.TextGrau);
            Protokoll.Schreibe(ProtokollStufe.Info, "Einlesen gestartet: " + quelle + " (rekursiv, MP4 neben der Quelle)");
            Task.Run(new Action(delegate { EinleseArbeit(quelle, id, mitMeldung, token); }));
        }

        private void EinleseArbeit(string quelle, int id, bool mitMeldung, CancellationToken token)
        {
            try
            {
                token.ThrowIfCancellationRequested();
                if (id != _einleseId) return;
                if (!Directory.Exists(quelle))
                {
                    AufUi(delegate
                    {
                        if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                        _einleseLaeuft = false;
                        if (_autostartEinleseId == id) _autostartEinleseId = 0;
                        _zusatzJobs.Clear();
                        SetzeStatus(Texte.QuellordnerFehlt, Helfer.Rot);
                    });
                    return;
                }

                List<string> hindernisse;
                int verknuepfungen;
                List<string> dateien = SucheQuellen(quelle, token, out hindernisse, out verknuepfungen);
                if (token.IsCancellationRequested || id != _einleseId) return;
                ProtokollSuche(quelle, hindernisse, verknuepfungen);

                List<Job> jobs = new List<Job>();
                foreach (string f in dateien)
                {
                    if (token.IsCancellationRequested || id != _einleseId) return;
                    if (!IstQuelldatei(f)) continue;
                    bool ignoriertUnauffaellig;
                    Job j = ErzeugeJob(f, out ignoriertUnauffaellig);
                    if (j == null) continue;
                    jobs.Add(j);
                    ProtokollDatei(j);
                }
                if (token.IsCancellationRequested || id != _einleseId) return;

                int uebersprungen = hindernisse.Count;
                AufUi(delegate
                {
                    if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                    EinlesenUebernehmen(jobs, uebersprungen, mitMeldung, id);
                });
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested || id != _einleseId) return;
                AufUi(delegate
                {
                    if (_schliessenBegonnen || token.IsCancellationRequested || id != _einleseId) return;
                    _einleseLaeuft = false;
                    if (_autostartEinleseId == id) _autostartEinleseId = 0;
                    _zusatzJobs.Clear();
                    SetzeStatus(Texte.EinleseFehler(ex.Message), Helfer.Rot);
                    Protokoll.Schreibe(ProtokollStufe.Fehler, "Einlesen fehlgeschlagen (" + quelle + "): " + ex.Message);
                });
            }
        }

        // Uebernimmt die im Hintergrund erzeugten Jobs in die sichtbare Liste (UI-Thread).
        private void EinlesenUebernehmen(List<Job> jobs, int uebersprungen, bool mitMeldung, int id)
        {
            if (id != _einleseId) return;
            // Autostart-Freigabe einmalig verbrauchen; nur der urspruenglich vorgesehene Scan
            // (gleiche Einlese-ID) darf starten, keine spaetere oder ersetzte Anforderung.
            bool startNachEinlesen = _autostartEinleseId == id;
            _autostartEinleseId = 0;
            _einleseLaeuft = false;

            // Waehrend dieses Scans hinzugefuegte Eintraege (gleiche Generation) sichern, bevor
            // die bisherige Liste durch das Scanergebnis ersetzt wird. Auch historische, bereits
            // ausgeblendete Eintraege aus _alleJobs sind ueber _zusatzJobs erfasst.
            List<Job> zusatz = new List<Job>();
            if (_zusatzJobs.Count > 0)
            {
                HashSet<string> gemerkt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (Job alt in _jobs)
                {
                    if (alt == null || string.IsNullOrEmpty(alt.Quelle)) continue;
                    string key = Helfer.PfadSchluessel(alt.Quelle);
                    Job job;
                    if (_zusatzJobs.TryGetValue(key, out job) && gemerkt.Add(key)) zusatz.Add(job);
                }
                foreach (KeyValuePair<string, Job> kv in _zusatzJobs)
                    if (gemerkt.Add(kv.Key)) zusatz.Add(kv.Value);
            }
            _zusatzJobs.Clear();

            _jobs.Clear();
            _alleJobs.Clear();
            _anzahlGesamt = 0;
            _anzahlFertig = 0;
            _anzahlOhneUt = 0;
            _anzahlMitUt = 0;
            _anzahlUtExport = 0;
            _anzahlMitAudioVerworfen = 0;
            _anzahlMitVideo = 0;
            _anzahlMitWarnung = 0;
            _bytesGesamt = 0;
            _barGesamt.Value = 0;
            _lblProzent.Text = Texte.ProzentNull;
            _lblFehler.Visibility = Visibility.Collapsed;

            HashSet<string> gesehen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Job j in jobs)
            {
                if (j == null || string.IsNullOrEmpty(j.Quelle) || !IstQuelldatei(j.Quelle)) continue;
                string key = Helfer.PfadSchluessel(j.Quelle);
                if (!gesehen.Add(key)) continue;
                if (startNachEinlesen) j.StartimportZugehoerig = true;
                _jobs.Add(j);
                _alleJobs.Add(j);
                _bytesGesamt += j.Groesse;
            }
            foreach (Job j in zusatz)
            {
                string key = Helfer.PfadSchluessel(j.Quelle);
                if (!gesehen.Add(key)) continue;
                _jobs.Add(j);
                _alleJobs.Add(j);
                _bytesGesamt += j.Groesse;
            }
            _anzahlGesamt = _alleJobs.Count;

            _lblMkvKopf.Text = Texte.MitAnzahl(Texte.MkvKopf, _anzahlGesamt);
            StatistikAktualisieren();
            AudioPruefungEinreihen(_jobs);
            string status = _anzahlGesamt == 0 ? Texte.KeineMkv : Texte.Eingelesen(_anzahlGesamt);
            if (uebersprungen > 0) status += Texte.OrdnerUebersprungen(uebersprungen);
            status += BugStatusText(_jobs);
            SetzeStatus(status, _anzahlGesamt == 0 ? Helfer.Grau : Helfer.TextGrau);
            Protokoll.Schreibe(_anzahlGesamt == 0 ? ProtokollStufe.Warnung : ProtokollStufe.Info,
                "Eingelesen: " + _anzahlGesamt + " Datei(en)"
                + (uebersprungen > 0 ? ", " + uebersprungen + " Ordner ohne Zugriff" : ""));
            if (mitMeldung) StatusPruefen();
            // Vor jeder weiteren Handlung: Hinweis, welche Dateien den 23,9-Hz-Bug haben.
            BugHinweisDialog(_jobs);
            if (startNachEinlesen)
            {
                bool hatStart = false;
                foreach (Job sj in _jobs)
                    if (sj != null && sj.StartimportZugehoerig) { hatStart = true; break; }
                if (hatStart) Starten(true);
            }
        }

        // Eine eingelesene Datei mit Ziel und Spuren protokollieren.
        // Nennt die Dateien mit erkanntem 23,9-Hz-Bug in der Statuszeile (hoechstens drei Namen,
        // der Rest als Anzahl); ohne betroffene Dateien leer.
        private static string BugStatusText(IEnumerable<Job> jobs)
        {
            List<string> namen = new List<string>();
            int anzahl = 0;
            foreach (Job j in jobs)
            {
                if (j == null || j.Befund == null || !j.Befund.Betroffen) continue;
                anzahl++;
                if (namen.Count < 3) namen.Add(j.Name);
            }
            if (anzahl == 0) return "";
            string liste = string.Join(", ", namen.ToArray());
            if (anzahl > namen.Count)
                liste += Texte.W(" (+" + (anzahl - namen.Count) + " weitere)", " (+" + (anzahl - namen.Count) + " more)");
            return Texte.BugHinweisNachEinlesen(anzahl, liste);
        }

        // Zeigt nach dem Einlesen einen modalen Hinweis (OK), welche Dateien den 23,9-Hz-Bug haben
        // und korrigiert werden und wie viele in Ordnung sind - vor jeder weiteren Handlung.
        private void BugHinweisDialog(IEnumerable<Job> jobs)
        {
            if (_schliessenBegonnen || jobs == null) return;
            List<string> namen = new List<string>();
            int betroffen = 0, inOrdnung = 0;
            foreach (Job j in jobs)
            {
                if (j == null || string.IsNullOrEmpty(j.Quelle)) continue;
                if (j.Befund != null && j.Befund.Betroffen)
                {
                    betroffen++;
                    if (namen.Count < 15) namen.Add(j.Name);
                }
                else if (j.Spuren != null && j.Befund != null && j.Befund.Geprueft) inOrdnung++;
                // Nicht abschliessend geprueft zaehlt nicht als "in Ordnung".
            }
            if (betroffen == 0) return;
            if (betroffen > namen.Count)
                namen.Add(Texte.W("\u2026 und " + (betroffen - namen.Count) + " weitere", "\u2026 and " + (betroffen - namen.Count) + " more"));
            MeldungDialog hinweis = new MeldungDialog(Texte.BugDialogTitel, Texte.BugDialogText(namen, inOrdnung), 2);
            hinweis.Owner = this;
            hinweis.ShowDialog();
            Protokoll.Schreibe(ProtokollStufe.Info, "Hinweis angezeigt: " + betroffen + " Datei(en) mit 23,9-Hz-Bug"
                + (inOrdnung > 0 ? ", " + inOrdnung + " in Ordnung" : ""));
        }

        private static void ProtokollDatei(Job j)
        {
            Protokoll.Schreibe(ProtokollStufe.Info, "Datei: " + j.Name + " (" + Helfer.Groesse(j.Groesse) + ")"
                + "  Quelle: " + j.Quelle + "  Ziel: " + j.Ziel);
            if (j.Befund != null && j.Befund.Betroffen)
                Protokoll.Schreibe(ProtokollStufe.Warnung, Texte.BugProtokoll(j.Name, j.Befund.P, j.Befund.Q, j.Befund.AvgFps, j.Befund.RasterFps));
            else if (j.Befund != null && !j.Befund.Geprueft)
                Protokoll.Schreibe(ProtokollStufe.Warnung, "23,9-Hz-Prüfung ungeprüft: " + j.Name
                    + " (Code " + (j.Befund.PruefCode ?? "unbekannt") + ")");
            if (j.Spuren == null || j.Spuren.Count == 0)
            {
                Protokoll.Schreibe(ProtokollStufe.Fehler, "Analyse fehlgeschlagen: " + j.Name + ": " + (j.Fehler ?? "-"));
                return;
            }

            StringBuilder s = new StringBuilder();
            int wirklichInkompatibel = 0, abgewaehlt = 0;
            List<string> datenspuren = new List<string>();
            foreach (Spur sp in j.Spuren)
            {
                if (s.Length > 0) s.Append("; ");
                s.Append(sp.Bezeichnung).Append(' ').Append(sp.Codec);
                if (sp.Sprache != "-") s.Append('/').Append(sp.Sprache);
                // Datenspuren (timed_id3, bin_data, SCTE-35 ...) tragen keinen Wiedergabeinhalt:
                // das ist ein Hinweis, keine Warnung.
                if (!sp.Kompatibel && sp.Ignorierbar) { s.Append(" [Datenspur]"); datenspuren.Add(sp.Codec); }
                else if (!sp.Kompatibel) { s.Append(" [inkompatibel]"); wirklichInkompatibel++; }
                else if (!sp.Ausgewaehlt) { s.Append(" [abgewaehlt]"); abgewaehlt++; }
            }
            Protokoll.Schreibe(ProtokollStufe.Info, "Spuren: " + j.Name + ": " + s);
            if (datenspuren.Count > 0)
                Protokoll.Schreibe(ProtokollStufe.Info, "Hinweis: " + j.Name + ": " + datenspuren.Count
                    + " Datenspur(en) (" + string.Join(", ", datenspuren.ToArray())
                    + ") entfallen - ohne Wiedergabeinhalt, Bild und Ton bleiben unveraendert.");
            if (wirklichInkompatibel > 0 || abgewaehlt > 0)
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Spurauswahl: " + j.Name + ": "
                    + (wirklichInkompatibel > 0 ? wirklichInkompatibel + " Spur(en) nicht MP4-faehig" : "")
                    + (wirklichInkompatibel > 0 && abgewaehlt > 0 ? ", " : "")
                    + (abgewaehlt > 0 ? abgewaehlt + " abgewaehlt" : "")
                    + " - bitte Spurauswahl pruefen.");
        }

        // Durchsucht den Ordnerbaum vollstaendig (keine Tiefenbegrenzung). Verknuepfungen
        // (Junction/Symlink) werden nicht verfolgt, damit keine Endlosschleife entsteht.
        // Nur exakte .mkv- und .mp4-Dateien (Gross/Klein egal); bricht bei entwertetem Vorgang ab.
        private static List<string> SucheQuellen(string ordner, CancellationToken token, out List<string> hindernisse, out int verknuepfungen)
        {
            List<string> dateien = new List<string>();
            hindernisse = new List<string>();
            verknuepfungen = 0;
            HashSet<string> besucht = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Queue<string> offen = new Queue<string>();
            besucht.Add(Kanonisch(ordner));
            offen.Enqueue(ordner);
            while (offen.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                string aktuell = offen.Dequeue();
                bool istWurzel = string.Equals(Kanonisch(aktuell), Kanonisch(ordner), StringComparison.OrdinalIgnoreCase);
                try
                {
                    foreach (string datei in Directory.GetFiles(aktuell, "*", SearchOption.TopDirectoryOnly))
                    {
                        token.ThrowIfCancellationRequested();
                        if (IstQuelldatei(datei)) dateien.Add(datei);
                    }
                    foreach (string unter in Directory.GetDirectories(aktuell))
                    {
                        token.ThrowIfCancellationRequested();
                        if (!besucht.Add(Kanonisch(unter))) continue;      // schon besucht (Zyklus)
                        FileAttributes attr;
                        try { attr = File.GetAttributes(unter); }
                        catch (Exception ex)
                        {
                            hindernisse.Add(unter + " (" + ex.Message + ")");
                            continue;
                        }
                        if ((attr & FileAttributes.ReparsePoint) != 0)
                        {
                            verknuepfungen++;                              // nicht verfolgen
                            continue;
                        }
                        offen.Enqueue(unter);
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    // Wurzelordner: Fehler weiterreichen; Unterordner: notieren und weiter.
                    if (istWurzel) throw;
                    hindernisse.Add(aktuell + " (" + ex.Message + ")");
                }
            }
            dateien.Sort(StringComparer.OrdinalIgnoreCase);
            return dateien;
        }

        // Pfadnormalisierung fuer den Zyklenschutz (Gross/Klein und Trenner vereinheitlichen).
        private static string Kanonisch(string pfad)
        {
            try { return Path.GetFullPath(pfad).TrimEnd('\\').ToLowerInvariant(); }
            catch { return (pfad ?? "").TrimEnd('\\').ToLowerInvariant(); }
        }

        // Nicht lesbare Unterordner und nicht verfolgte Verknuepfungen ins Protokoll schreiben.
        private static void ProtokollSuche(string wurzel, List<string> hindernisse, int verknuepfungen)
        {
            if (verknuepfungen > 0)
                Protokoll.Schreibe(ProtokollStufe.Info, verknuepfungen
                    + " Verknuepfung(en) nicht verfolgt (Zyklusschutz) in " + wurzel);
            int gezeigt = 0;
            foreach (string h in hindernisse)
            {
                if (gezeigt >= 10)
                {
                    Protokoll.Schreibe(ProtokollStufe.Warnung, (hindernisse.Count - gezeigt)
                        + " weitere Ordner nicht lesbar in " + wurzel);
                    break;
                }
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Ordner nicht lesbar: " + h);
                gezeigt++;
            }
        }

        // Einmalige Auswertung aller Jobs; Statistik und Abschluss nutzen dieselbe Zaehlung.
        private sealed class Zaehlung
        {
            public int Fertig, Aktiv, Wartend, Fehler, Vorhanden;
            public long Bytes;
            public int ProzentSumme;
            public string ErsterFehlerName, ErsterFehlerGrund;
        }

        private Zaehlung Zaehlen(HashSet<Job> nurTeilnehmer = null)
        {
            Zaehlung z = new Zaehlung();
            foreach (Job j in _jobs)
            {
                if (nurTeilnehmer != null && !nurTeilnehmer.Contains(j)) continue;
                z.Bytes += j.Groesse;
                z.ProzentSumme += j.Prozent;
                switch (j.Status)
                {
                    case JobStatus.Fertig:
                        z.Fertig++;
                        z.Vorhanden++;
                        break;
                    case JobStatus.Aktiv: z.Aktiv++; break;
                    case JobStatus.Pruefung: z.Aktiv++; break;
                    case JobStatus.Wartet: z.Wartend++; break;
                    case JobStatus.Fehler:
                        z.Fehler++;
                        if (z.ErsterFehlerName == null)
                        {
                            z.ErsterFehlerName = j.Name;
                            z.ErsterFehlerGrund = j.Hinweis ?? j.Fehler;
                        }
                        break;
                    case JobStatus.Vorhanden: z.Vorhanden++; break;
                }
            }
            return z;
        }

        // Protokollfenster: eine Instanz, erneuter Klick holt es nach vorn.
        private void ProtokollOeffnen()
        {
            Protokoll.Schreibe(ProtokollStufe.Info, "Protokollfenster geoeffnet.");
            if (_protokollFenster == null)
            {
                try
                {
                    ProtokollFenster f = new ProtokollFenster();
                    f.Owner = this;
                    f.Closed += delegate { _protokollFenster = null; };
                    _protokollFenster = f;   // das Fenster laedt den Puffer selbst
                    f.Show();
                }
                catch (Exception ex)
                {
                    Protokoll.Schreibe(ProtokollStufe.Fehler, "Protokollfenster konnte nicht geoeffnet werden: " + ex);
                    SetzeStatus("Protokollfenster: " + ex.Message, Helfer.Rot);
                }
            }
            else
            {
                if (_protokollFenster.WindowState == WindowState.Minimized)
                    _protokollFenster.WindowState = WindowState.Normal;
                _protokollFenster.Activate();
            }
        }

        // Neue Eintraege aus allen Threads an Laufschrift und Protokollfenster geben.
        private void ProtokollVerbinden()
        {
            Protokoll.NeueZeile += delegate(ProtokollZeile z)
            {
                // Dieselbe Quelle wie das Protokollfenster: eine Protokollierung, zwei Anzeigen.
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    TickerAnhaengen(z.Text, new SolidColorBrush(z.Farbe()));
                }), System.Windows.Threading.DispatcherPriority.Background);

                ProtokollFenster f = _protokollFenster;
                if (f == null) return;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_protokollFenster == f) f.Anhaengen(z);
                }), System.Windows.Threading.DispatcherPriority.Background);
            };
        }

        // Overlay fuer den Hinweis am Spuren-Button.
        private static Popup NeuesOverlay(out TextBlock text)
        {
            text = new TextBlock();
            text.FontSize = 12;
            text.Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37));

            Border rahmen = new Border();
            rahmen.CornerRadius = new CornerRadius(4);
            rahmen.BorderThickness = new Thickness(1);
            rahmen.BorderBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0xD0, 0xD9));
            rahmen.Background = new LinearGradientBrush(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xE6, 0xEB, 0xF1), 90);
            rahmen.Padding = new Thickness(10, 5, 10, 5);
            DropShadowEffect schatten = new DropShadowEffect();
            schatten.Color = Colors.Black;
            schatten.Opacity = 0.12;
            schatten.BlurRadius = 3;
            schatten.ShadowDepth = 1;
            schatten.Direction = 270;
            rahmen.Effect = schatten;
            rahmen.Child = text;

            Popup p = new Popup();
            p.Child = rahmen;
            p.Placement = PlacementMode.Bottom;
            p.VerticalOffset = 4;
            p.StaysOpen = true;
            p.AllowsTransparency = true;
            p.PopupAnimation = PopupAnimation.Fade;
            p.IsHitTestVisible = false;
            return p;
        }

        private static void ZeigeOverlay(Popup p, TextBlock text, UIElement ziel, string inhalt)
        {
            if (p == null || text == null || ziel == null) return;
            text.Text = inhalt;
            p.PlacementTarget = ziel;
            p.Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double versatz = (ziel.RenderSize.Width - p.Child.DesiredSize.Width) / 2.0;
            p.HorizontalOffset = versatz;
            if (p.IsOpen) p.IsOpen = false;
            p.IsOpen = true;
        }

        // Nicht modaler Hinweis direkt am ausloesenden Element; verschwindet bei Mausbewegung.
        private void ZeigeHinweis(UIElement ziel, string inhalt)
        {
            if (ziel == null) return;
            if (_hinweis == null)
            {
                TextBlock text;
                _hinweis = NeuesOverlay(out text);
                _hinweisText = text;
            }
            ZeigeOverlay(_hinweis, _hinweisText, ziel, inhalt);
            _hinweisZeit = DateTime.UtcNow;
        }
        private void StatistikAktualisieren()
        {
            Zaehlung z = Zaehlen();

            _lblMp4Kopf.Text = Texte.MitAnzahl(Texte.Mp4Kopf, z.Vorhanden);
            int bugs = 0;
            foreach (Job bj in _jobs)
                if (bj.Befund != null && bj.Befund.Betroffen) bugs++;
            string zaehler = Texte.Zaehler(_anzahlGesamt, _anzahlFertig, bugs);
            _lblZaehler.Text = zaehler;
            Title = Texte.FensterTitel() + " — " + zaehler;
            _lblGesamt.Text = Texte.StatistikGesamt(_anzahlGesamt, Helfer.Groesse(_bytesGesamt));
            _lblFertig.Text = Texte.Statistik(0, _anzahlFertig, 0);
            _lblAktiv.Text = Texte.Statistik(1, z.Aktiv, ParallelAnzahl());
            _lblWartend.Text = Texte.Statistik(2, z.Wartend, 0);
            _lblFehler.Text = Texte.Statistik(3, z.Fehler, 0);
            _lblFehler.Visibility = z.Fehler > 0 ? Visibility.Visible : Visibility.Collapsed;

            // Gesamtfortschritt = arithmetisches Mittel aller Dateifortschritte; Balken und
            // Prozentanzeige nutzen genau diesen Wert.
            int p = GesamtProzent();
            // Kein laufender oder wartender Auftrag: Der Balken zeigt keinen Fortschritt mehr
            // (z. B. nach dem Abschluss eines Laufs) und wird zurueckgesetzt.
            if (!_laeuft && z.Aktiv == 0 && z.Wartend == 0) p = 0;
            _barGesamt.Value = p;
            _lblProzent.Text = Helfer.Prozent(p);
            RestzeitAktualisieren(p);
            // Leere Liste: Start ist sinnlos und wird ausgegraut (nur ausserhalb eines Laufs).
            if (!_laeuft) _btnStart.IsEnabled = _jobs.Count > 0;
        }

        // Gesamtfortschritt = Summe der individuellen Dateifortschritte / Anzahl aller Dateien
        // des Laufs. Fertige (auch aus der Liste entfernte) zaehlen 100, wartende 0, aktive und
        // in Pruefung befindliche ihren tatsaechlichen Wert. Fehlerhafte und uebersprungene
        // Dateien werden nicht als erfolgreich abgeschlossen gewertet.
        private int GesamtProzent()
        {
            int anzahl = _alleJobs.Count;
            if (anzahl == 0) return 0;
            double summe = 0;
            foreach (Job j in _alleJobs)
                summe += j.Status == JobStatus.Fertig ? 100.0 : j.Prozent;
            // Abrunden: durch Rundung darf nie vorzeitig 100 erscheinen.
            return Helfer.Klemme((int)Math.Floor(summe / anzahl), 100);
        }



        // Restzeit und Verarbeitungsgeschwindigkeit aus den tatsaechlich bearbeiteten
        // Restzeit und Geschwindigkeit aus den tatsaechlich von ffmpeg/ffprobe geschriebenen und
        // gelesenen Bytes (nicht aus Fortschrittsschaetzungen). Geglaettet, keine Scheingenauigkeit.
        private void RestzeitAktualisieren(int prozent)
        {
            if (_lblRest == null) return;
            if (!_laeuft)
            {
                _lblRest.Text = "";
                _lblTempo.Text = "";
                _rateBytesProSek = 0;
                _letzteMessung = DateTime.MinValue;
                Interlocked.Exchange(ref _messBytes, 0);
                return;
            }

            DateTime jetzt = DateTime.UtcNow;
            if (_letzteMessung == DateTime.MinValue) _letzteMessung = jetzt;
            double dt = (jetzt - _letzteMessung).TotalSeconds;
            if (dt >= 0.5)
            {
                long gemessen = Interlocked.Exchange(ref _messBytes, 0);
                double momentan = gemessen / dt;
                _rateBytesProSek = _rateBytesProSek <= 0 ? momentan : 0.85 * _rateBytesProSek + 0.15 * momentan;
                _letzteMessung = jetzt;
            }

            if (_pausiert)
            {
                _lblRest.Text = Texte.RestzeitPausiert;
                _lblTempo.Text = "";
                return;
            }
            if (_rateBytesProSek < 1 || prozent < 3)
            {
                _lblRest.Text = Texte.RestzeitErmitteln;
                _lblTempo.Text = Texte.TempoErmitteln;
                return;
            }

            // Arbeitsumfang je Datei: Remux (lesen + schreiben) + Quellpruefung + Zielpruefung
            // = viermal die Dateigroesse; der Fortschritt bildet diese Phasen bereits ab.
            double offen = 0;
            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Vorhanden) continue;
                offen += j.Groesse * 4.0 * (1.0 - j.Prozent / 100.0);
            }
            double rest = offen / _rateBytesProSek;
            _restSek = _restSek <= 0 ? rest : 0.7 * _restSek + 0.3 * rest;
            int sekunden = (int)Math.Round(_restSek);
            _lblRest.Text = Texte.Restzeit(sekunden);
            _lblTempo.Text = Texte.Tempo(_rateBytesProSek);
        }

        private int ParallelAnzahl()
        {
            int n = _cmbParallel.SelectedIndex + 1;
            if (n < 1) n = 1;
            if (n > MaxSlots) n = MaxSlots;
            return n;
        }

        // ------------------------------------------------------------ Lauf

        private enum LaufZustand { Bereit, Laeuft, Pausiert }

        // Knopfzustand der Steuerleiste an genau einer Stelle setzen.
        private void Knoepfe(LaufZustand zustand)
        {
            _btnStart.IsEnabled = zustand == LaufZustand.Bereit;
            _btnPause.IsEnabled = zustand != LaufZustand.Bereit;
            _btnAbbruch.IsEnabled = zustand != LaufZustand.Bereit;
            _btnPause.Content = zustand == LaufZustand.Pausiert ? Texte.Fortsetzen : Texte.Pause;
            // Paralleleinstellung waehrend eines laufenden oder pausierten Laufs sperren; nach
            // Abschluss oder Abbruch wieder freigeben (Anzeige und Scheduler bleiben konsistent).
            if (_cmbParallel != null) _cmbParallel.IsEnabled = zustand == LaufZustand.Bereit;
        }

        // Alle Quelldateien eines Jobs: Videodatei und alle hinzugefuegten Audiodateien.
        private static List<string> JobQuellen(Job j)
        {
            List<string> q = new List<string>();
            if (j == null) return q;
            if (!string.IsNullOrEmpty(j.Quelle)) q.Add(j.Quelle);
            if (j.Spuren != null)
                foreach (Spur s in j.Spuren)
                    if (s.Extern && !string.IsNullOrEmpty(s.Datei) && !EnthaeltPfad(q, s.Datei))
                        q.Add(s.Datei);
            return q;
        }

        // Zieldatei gegen alle Quellen aller Jobs pruefen. Die Dateiidentitaet erkennt auch
        // andere Schreibweisen, Gross-/Kleinschreibung, Hardlinks und Symlinks.
        private string ZielKonflikt(Job j)
        {
            if (j == null || string.IsNullOrEmpty(j.Ziel)) return null;
            string zielId = Helfer.DateiIdentitaet(j.Ziel);
            if (zielId.Length == 0) return null;
            foreach (Job q in _alleJobs)
            {
                foreach (string p in JobQuellen(q))
                {
                    if (string.Equals(Helfer.DateiIdentitaet(p), zielId, StringComparison.OrdinalIgnoreCase))
                        return Texte.ZielIstQuelle(Path.GetFileName(j.Ziel),
                            q.Name + " (" + Path.GetFileName(p) + ")");
                }
            }
            return null;
        }

        // Quellen des Jobs in den laufenden Schutz aufnehmen und einen Quellkonflikt am Job
        // vermerken. melden=true zeigt den Grund zusaetzlich in der Statuszeile.
        private bool QuellkonfliktSetzen(Job j, bool melden)
        {
            if (_laufKontext != null)
                foreach (string p in JobQuellen(j))
                    _laufKontext.Schuetze(p);
            j.Sperre = ZielKonflikt(j);
            if (string.IsNullOrEmpty(j.Sperre))
            {
                if ((_laufKontext != null && _laufKontext.IstReserviert(j.Ziel))
                    || _dialogQuellen.IstReserviert(j.Ziel))
                    j.Sperre = Texte.ZielIstReservierteQuelle(j.Ziel);
                else if (_laufKontext != null && _laufKontext.IstAktivesZiel(j.Ziel))
                    j.Sperre = Texte.ZielWirdBereitsErzeugt(j.Ziel);
            }
            if (string.IsNullOrEmpty(j.Sperre)) return false;
            j.Status = JobStatus.Fehler;
            j.Fehler = j.Sperre;
            j.Hinweis = j.Sperre;
            Protokoll.Schreibe(ProtokollStufe.Warnung, "Quellenschutz: " + j.Name + ": " + j.Sperre);
            if (melden)
            {
                SetzeStatus(j.Sperre, Helfer.Rot);
                StatistikAktualisieren();
            }
            return true;
        }

        // Vor jedem Start: Quellenschutz fuer alle Jobs neu ermitteln. Ein Job, dessen Zieldatei
        // gleichzeitig eine Quelle ist, wird nicht gestartet - unabhaengig von einer
        // Ueberschreibfreigabe.
        private int QuellkonfliktePruefen()
        {
            Dictionary<string, string> geschuetzt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Job q in _alleJobs)
            {
                foreach (string p in JobQuellen(q))
                {
                    string id = Helfer.DateiIdentitaet(p);
                    if (id.Length == 0 || geschuetzt.ContainsKey(id)) continue;
                    geschuetzt[id] = q.Name + " (" + Path.GetFileName(p) + ")";
                }
            }

            foreach (Job j in _jobs) j.Sperre = null;
            int anzahl = 0;
            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Fertig || j.Spuren == null) continue;
                string id = Helfer.DateiIdentitaet(j.Ziel);
                string quelle;
                if (id.Length == 0 || !geschuetzt.TryGetValue(id, out quelle)) continue;
                j.Sperre = Texte.ZielIstQuelle(Path.GetFileName(j.Ziel), quelle);
                j.Status = JobStatus.Fehler;
                j.Fehler = j.Sperre;
                j.Hinweis = j.Sperre;
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Quellenschutz: " + j.Name + ": " + j.Sperre);
                anzahl++;
            }
            if (anzahl > 0) SetzeStatus(Texte.QuellkonfliktKurz(anzahl), Helfer.Rot);
            return anzahl;
        }

        private void Starten(bool nurStartimport = false)
        {
            if (_schliessenBegonnen) return;
            if (_laeuft || _jobs.Count == 0) return;
            if (_spurenBearbeitet != null) return;   // offener Spurdialog: kein Laufstart
            if (_einleseLaeuft)
            {
                // Noch kein Start, solange das Einlesen laeuft (sonst unvollstaendige Liste).
                SetzeStatus(Texte.EinlesenLaeuft, Helfer.TextGrau);
                return;
            }
            if (_ffmpeg == null || _ffprobe == null)
            {
                string fehlt = _ffmpeg == null && _ffprobe == null ? "ffmpeg und ffprobe"
                    : (_ffmpeg == null ? "ffmpeg" : "ffprobe");
                Protokoll.Schreibe(ProtokollStufe.Fehler, "Fehlende Programme: " + fehlt
                    + " nicht gefunden (PATH und Programmordner geprueft).");
                SetzeStatus(Texte.FehlendeProgramme, Helfer.Rot);
                return;
            }

            // Quellenschutz: Zieldateien, die gleichzeitig Quellen sind, werden gesperrt.
            int konflikte = QuellkonfliktePruefen();

            // -alle VOR der Ermittlung der tatsaechlich konvertierbaren Dateien mit vorhandenen
            // Zielen anwenden: bestaetigt die Spurauswahl, umgeht aber nie Hauptspur-, MP4- oder
            // Quellschutzsperren (diese werden in den folgenden Pruefungen weiter angewandt).
            if (_alleSpuren) foreach (Job j in _jobs)
                if (!nurStartimport || j.StartimportZugehoerig) j.AuswahlBestaetigt = true;

            // Vorhandene MP4: fragen, ob ueberschrieben werden soll (CLI kann vorab entscheiden).
            // Der Status kann veraltet sein (MP4 zwischen Einlesen und Start entfernt) - dann
            // wird die Datei wieder als Bereit gefuehrt und neu erzeugt.
            List<Job> vorhanden = new List<Job>();
            foreach (Job j in _jobs)
            {
                if (nurStartimport && !j.StartimportZugehoerig) continue;
                if (j.Status == JobStatus.Fertig) continue;
                if (!string.IsNullOrEmpty(j.Sperre)) continue;
                // Analysefehler (Spuren==null) und nicht konvertierbare Jobs nie in die
                // Ueberschreibabfrage aufnehmen. Laufzeit-Konvertierungsfehler mit vollstaendigen
                // Spuren sind dagegen wiederholbar und werden bei vorhandenem Ziel korrekt gefragt.
                if (j.Spuren == null || !j.AuswahlBestaetigt
                    || !HatKonvertierbareHauptspur(j)) continue;
                j.ZielAltGroesse = 0;
                j.ZielAltMtime = DateTime.MinValue;
                if (File.Exists(j.Ziel))
                {
                    vorhanden.Add(j);
                    // Dateimerkmale VOR der Benutzerabfrage festhalten; nur diese konkrete
                    // Datei darf spaeter mit dieser Freigabe ersetzt werden.
                    try
                    {
                        FileInfo fi = new FileInfo(j.Ziel);
                        j.ZielAltGroesse = fi.Length;
                        j.ZielAltMtime = fi.LastWriteTimeUtc;
                    }
                    catch
                    {
                        j.ZielAltGroesse = -1;
                        j.ZielAltMtime = DateTime.MinValue;
                    }
                    continue;
                }
                if (j.Status == JobStatus.Vorhanden)
                {
                    j.Status = JobStatus.Bereit;
                    j.Prozent = 0;
                    Protokoll.Schreibe(ProtokollStufe.Info,
                        "Vorhandene MP4 nicht mehr da - wird erneut erzeugt: " + j.Name);
                }
            }

            bool ueberschreiben = false;
            if (vorhanden.Count > 0)
            {
                bool? entscheidung = _ueberschreiben;
                if (entscheidung == null)
                {
                    MeldungDialog frage = new MeldungDialog(Texte.Titel,
                        Texte.UeberschreibenFrage(vorhanden.Count), 1);
                    frage.Owner = this;
                    frage.ShowDialog();
                    if (frage.Abgebrochen)
                    {
                        Protokoll.Schreibe(ProtokollStufe.Info, "Ueberschreibfrage abgebrochen ("
                            + vorhanden.Count + " vorhandene MP4), kein Lauf gestartet.");
                        return;
                    }
                    entscheidung = frage.Bestaetigt;
                }
                ueberschreiben = entscheidung.Value;
                Protokoll.Schreibe(ueberschreiben ? ProtokollStufe.Warnung : ProtokollStufe.Info,
                    "Ueberschreiben: " + vorhanden.Count + " vorhandene MP4 - "
                    + (ueberschreiben ? "ueberschreiben bestaetigt" : "behalten"));
                // Behalten: Diese Eintraege sind abgearbeitet und verlassen sofort die Liste;
                // sie werden nicht weiter angezeigt oder bearbeitet.
                if (!ueberschreiben)
                {
                    foreach (Job j in vorhanden) _jobs.Remove(j);
                    Protokoll.Schreibe(ProtokollStufe.Info, vorhanden.Count
                        + " vorhandene MP4 aus der Liste entfernt (nicht umgewandelt).");
                    StatistikAktualisieren();
                    if (_jobs.Count == 0)
                    {
                        // Alles war bereits vorhanden: kein Lauf, klare Meldung.
                        SetzeStatus(Texte.NichtsZuTun, Helfer.TextGrau);
                        _stRechts.Text = Texte.NichtsZuTun;
                        _stRechts.Foreground = Helfer.TextGrau;
                        return;
                    }
                }
            }

            _warteschlange.Clear();
            _forcedFreigabe = null;   // pro Lauf neu entscheiden (zentral in ForcedPruefen)
            HashSet<Job> abgefragt = new HashSet<Job>(vorhanden);
            // Dateien ohne Entscheidung nur als "Auswahl" markieren; kompatible laufen unabhaengig weiter.
            int offen = 0;
            foreach (Job j in _jobs)
            {
                if (nurStartimport && !j.StartimportZugehoerig) continue;
                if (j.Spuren == null || j.AuswahlBestaetigt) continue;
                if (j.Status == JobStatus.Fertig || j.Status == JobStatus.Fehler) continue;
                j.Status = JobStatus.Auswahl;
                offen++;
            }

            foreach (Job j in _jobs)
            {
                // Autostart des Startimports darf ausschliesslich dessen eigene Jobs starten;
                // gleichzeitig manuell hinzugefuegte Dateien bleiben unangetastet in der Liste.
                if (nurStartimport && !j.StartimportZugehoerig) continue;
                if (j.Status == JobStatus.Fertig) continue;
                if (j.Spuren == null) continue;
                // Noch wirksame Quellenreservierung aus einem Spurdialog (z.B. waehrend einer
                // laufenden Audioanalyse): Ziel darf nicht vorzeitig freigegeben werden. Die
                // Sperre wird nicht am Job gespeichert, damit ein spaeterer Start nach der
                // Freigabe ohne erneutes Oeffnen des Spurdialogs moeglich ist.
                if (string.IsNullOrEmpty(j.Sperre) && _dialogQuellen.IstReserviert(j.Ziel))
                {
                    string reserviertGrund = Texte.ZielIstReservierteQuelle(j.Ziel);
                    j.ReserviertBlockiert = true;
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Quellenschutz: " + j.Name + ": " + reserviertGrund);
                    SetzeStatus(reserviertGrund, Helfer.Rot);
                    continue;
                }
                if (!string.IsNullOrEmpty(j.Sperre)) continue;
                j.ReserviertBlockiert = false;
                // Freigabe gilt nur fuer die konkrete Zieldatei aus der Abfrage.
                j.Ueberschreiben = false;
                j.UeberschreibLauf = 0;
                if (j.Status == JobStatus.Auswahl && !j.AuswahlBestaetigt) continue;
                if (File.Exists(j.Ziel))
                {
                    // Nicht Gegenstand der Abfrage (z. B. waehrend der Abfrage entstanden):
                    // niemals ohne erneute Freigabe ersetzen.
                    if (!abgefragt.Contains(j))
                    {
                        Protokoll.Schreibe(ProtokollStufe.Warnung,
                            "Zieldatei zwischenzeitlich entstanden - nicht ueberschrieben: " + j.Name);
                        continue;
                    }
                    if (!ueberschreiben) continue;
                    bool unveraendert;
                    try
                    {
                        FileInfo jetzt = new FileInfo(j.Ziel);
                        unveraendert = jetzt.Length == j.ZielAltGroesse
                            && jetzt.LastWriteTimeUtc == j.ZielAltMtime;
                    }
                    catch { unveraendert = false; }
                    if (!unveraendert)
                    {
                        Protokoll.Schreibe(ProtokollStufe.Warnung,
                            "Zieldatei seit der Abfrage geaendert - nicht ueberschrieben: " + j.Name);
                        continue;
                    }
                    j.Ueberschreiben = true;
                    j.UeberschreibLauf = _laufId + 1;   // der Lauf, der jetzt beginnt
                }
                // Konvertierbarkeit VOR jeder Status-/Fehler-/Warteschlangenaenderung pruefen.
                // Laufzeit-Fehler mit vollstaendigen Spuren bleiben beim Start wiederholbar;
                // Analysefehler (Spuren==null) wurden oben bereits uebersprungen.
                if (!IstInhaltlichKonvertierbar(j))
                {
                    if (j.Status != JobStatus.Fehler) j.Status = JobStatus.Auswahl;
                    continue;
                }
                // Bildbasierte Forced-Untertitel werden zentral in ForcedPruefen behandelt.
                j.Status = JobStatus.Wartet;
                j.Prozent = 0;
                j.Fehler = null;
                j.Hinweis = j.Befund != null && j.Befund.Betroffen
                    ? Texte.BugHinweis(j.Befund.P, j.Befund.Q, j.Befund.RasterFps)
                    : (j.Befund != null && !j.Befund.Geprueft ? Texte.ZeitNichtPruefbar : null);
                // Forced-Hinweise gelten fuer den kommenden Lauf und werden dort neu gesetzt.
                j.ForcedWarnung = null;
                j.ForcedAusgelassen = null;
                j.ForcedAuswahlVerlust = null;
                j.PruefWarnung = null;
                j.Untertitel = 0;
                j.WeitereVideo = 0;
                j.UtExportOk = 0;
                j.UtExportFehler = 0;
                j.UtHinweis = null;
                foreach (Spur s in j.Spuren)
                {
                    if (s.Typ == "subtitle") j.Untertitel++;
                    if (s.Typ == "video" && s.TypNr > 0) j.WeitereVideo++;
                }
                if (Einreihen(j)) j.Status = JobStatus.Wartet;
                else j.Status = JobStatus.Auswahl;
            }
            if (_warteschlange.Count == 0)
            {
                if (nurStartimport)
                {
                    // Kein startbarer Job aus dem Startimport: manuelle Dateien nicht anfassen,
                    // keine Erfolgsmeldung setzen, keine Freigabe uebrig lassen.
                    StatistikAktualisieren();
                    return;
                }
                if (konflikte > 0)
                {
                    _stRechts.Text = Texte.QuellkonfliktKurz(konflikte);
                    _stRechts.Foreground = Helfer.Rot;
                    StatistikAktualisieren();
                    return;
                }
                SetzeStatus(vorhanden.Count > 0 ? Texte.NichtsZuTunVorhanden(vorhanden.Count) : Texte.NichtsZuTun,
                    Helfer.Grau);
                _stRechts.Text = Texte.Bereit;
                _stRechts.Foreground = Helfer.TextGrau;
                return;
            }

            _laufJobs.Clear();
            foreach (Job laufJob in _warteschlange) _laufJobs.Add(laufJob);
            _laeuft = true;
            lock (_laufLock)
            {
                _laufId++;
                _abbrechen = false;
                _pausiert = false;
                _laufKontext = new LaufKontext(_laufId);
            }
            // Alle Quellen dieses Laufs gegen versehentliches Ueberschreiben schuetzen.
            foreach (Job q in _alleJobs)
                foreach (string p in JobQuellen(q))
                    _laufKontext.Schuetze(p);
            _laufStart = DateTime.Now;
            TickerLeeren();   // keine Meldungen des vorherigen Laufs weiterlaufen lassen
            _anzahlFertig = 0;
            _anzahlOhneUt = 0;
            _anzahlMitUt = 0;
            _anzahlUtExport = 0;
            _anzahlMitAudioVerworfen = 0;
            _anzahlMitVideo = 0;
            _anzahlMitWarnung = 0;
            _rateBytesProSek = 0;
            _restSek = 0;
            _letzteMessung = DateTime.MinValue;
            Protokoll.Schreibe(ProtokollStufe.Info, "Lauf gestartet: " + _warteschlange.Count
                + " Datei(en), " + ParallelAnzahl() + " parallel"
                + (offen > 0 ? ", " + offen + " warten auf Spurauswahl" : ""));
            Knoepfe(LaufZustand.Laeuft);
            _stRechts.Text = Texte.Laeuft;
            _stRechts.Foreground = Helfer.TextGrau;
            if (offen > 0) SetzeStatus(Texte.WartenAufAuswahl(offen), Helfer.TextGrau);

            for (int s = 0; s < MaxSlots; s++) _slots[s] = false;
            for (int k = 0; k < ParallelAnzahl(); k++) StarteNaechsten();
            StatistikAktualisieren();
        }

        // Eine Hauptvideospur muss vorhanden, kompatibel und ausgewaehlt sein. Fehlt sie, darf der
        // Job weder eingereiht noch gestartet werden (wirksame Konvertierungssperre).
        private static bool HatKonvertierbareHauptspur(Job j)
        {
            if (j == null || j.Spuren == null) return false;
            // Dateien ohne eigene Tonspur sind als fehlerhaft markiert und nie konvertierbar.
            if (j.OhneTonspur) return false;
            // MP4-Quellen werden ausschliesslich zur Reparatur eines nachgewiesenen
            // 23,9-Hz-Rasterfehlers konvertiert. Ungepruefte MP4 ist nie freigegeben.
            bool istMp4 = string.Equals(Path.GetExtension(j.Quelle ?? ""), ".mp4", StringComparison.OrdinalIgnoreCase);
            if (istMp4 && (j.Befund == null || !j.Befund.Betroffen)) return false;
            foreach (Spur s in j.Spuren)
                if (s.Typ == "video" && !s.Angehaengt && s.Kompatibel && s.Ausgewaehlt) return true;
            return false;
        }

        // Inhaltliche Konvertierbarkeit ohne Statuspruefung: Spuren vorhanden, Auswahl bestaetigt,
        // konvertierbare Hauptvideospur (bzw. bestaetigter MP4-Reparaturbedarf).
        private static bool IstInhaltlichKonvertierbar(Job j)
        {
            return j != null && j.Spuren != null && j.AuswahlBestaetigt && HatKonvertierbareHauptspur(j);
        }

        // Zusaetzliche Sicherung fuer Einreihen und Scheduler: Analysefehler, nicht bestaetigte
        // Auswahlen und Dateien ohne konvertierbare Hauptvideospur sind nie startbar.
        private static bool KannGestartetWerden(Job j)
        {
            if (!IstInhaltlichKonvertierbar(j)) return false;
            if (j.Status == JobStatus.Fehler || j.Status == JobStatus.Fertig
                || j.Status == JobStatus.Vorhanden || j.Status == JobStatus.Abgebrochen
                || j.Status == JobStatus.Aktiv || j.Status == JobStatus.Pruefung) return false;
            return true;
        }

        // Einreihen mit Duplikatschutz: jeder Job ist hoechstens einmal in der Warteschlange
        // und nie gleichzeitig aktiv. Rueckgabe true, wenn tatsaechlich eingereiht wurde.
        private bool Einreihen(Job j)
        {
            if (j == null) return false;
            if (_warteschlange.Contains(j)) return false;
            if (!KannGestartetWerden(j)) return false;
            _warteschlange.Enqueue(j);
            return true;
        }

        // Nimmt genau diesen Job aus der Warteschlange (Reihenfolge der uebrigen bleibt erhalten).
        // Waehrend der Spurbearbeitung darf der Job nicht vom Scheduler gestartet werden.
        private bool WarteschlangeEntfernen(Job j)
        {
            if (j == null || _warteschlange.Count == 0) return false;
            bool gefunden = false;
            int anzahl = _warteschlange.Count;
            for (int i = 0; i < anzahl; i++)
            {
                Job x = _warteschlange.Dequeue();
                if (object.ReferenceEquals(x, j)) gefunden = true;
                else _warteschlange.Enqueue(x);
            }
            return gefunden;
        }

        private void StarteNaechsten()
        {
            if (_abbrechen || _pausiert) return;
            LaufKontext kontext = _laufKontext;
            if (kontext == null || !kontext.IstAktiv) return;
            // Waehrend einer offenen Forced-Abfrage keine zweite modale Abfrage oeffnen.
            if (_forcedFrageOffen) return;
            // Gewaehlte Parallelitaet strikt einhalten (auch wenn das Feld anderweitig
            // geaendert wuerde): nie mehr aktive Konvertierungen als eingestellt.
            if (AktiveAnzahl() >= ParallelAnzahl()) return;

            Job job = null;
            Zielregistrierung zielReg = null;
            while (_warteschlange.Count > 0)
            {
                job = _warteschlange.Dequeue();
                // Bereits laufende oder abgeschlossene Jobs nie ein zweites Mal starten.
                if (job.Status == JobStatus.Aktiv || job.Status == JobStatus.Pruefung
                    || job.Status == JobStatus.Fertig)
                {
                    job = null;
                    continue;
                }
                // Quellenschutz: ein gesperrter Job wird nie gestartet und bleibt nicht als
                // "Wartet" stehen; vorhandener Fehlergrund bleibt unangetastet.
                if (!string.IsNullOrEmpty(job.Sperre))
                {
                    if (job.Status == JobStatus.Wartet || job.Status == JobStatus.Bereit
                        || job.Status == JobStatus.Auswahl)
                    {
                        job.Status = JobStatus.Fehler;
                        job.Fehler = job.Sperre;
                        job.Hinweis = job.Sperre;
                    }
                    job = null;
                    continue;
                }
                // Defensiv: Analysefehler, unbestaetigte Auswahl oder fehlende kompatible
                // Hauptvideospur werden nie gestartet, auch wenn sie aus altem Zustand in der
                // Warteschlange stehen sollten.
                if (!KannGestartetWerden(job))
                {
                    if (job.Status == JobStatus.Wartet || job.Status == JobStatus.Bereit)
                        job.Status = JobStatus.Auswahl;
                    job = null;
                    continue;
                }
                // Defensiv: der gerade bearbeitete Job bleibt liegen, bis der Dialog schliesst.
                if (object.ReferenceEquals(job, _spurenBearbeitet))
                {
                    _warteschlange.Enqueue(job);
                    return;
                }
                if (!ForcedPruefen(job))
                {
                    job = null;
                    if (_abbrechen) return;
                    continue;
                }
                if (_abbrechen) return;
                // Atomar unter SchutzLock: Pruefung gegen Reservierungen (laufender und
                // Dialog-Kontext) bzw. aktive Ziele und Zielregistrierung. Eine parallele
                // Reservierung kann sich nicht mehr dazwischenschieben.
                string zielGrund = null;
                lock (LaufKontext.SchutzLock)
                {
                    if (kontext.IstReserviert(job.Ziel) || _dialogQuellen.IstReserviert(job.Ziel))
                        zielGrund = Texte.ZielIstReservierteQuelle(job.Ziel);
                    else if (kontext.IstAktivesZiel(job.Ziel))
                        zielGrund = Texte.ZielWirdBereitsErzeugt(job.Ziel);
                    else
                        zielReg = kontext.ZielAnmelden(job.Ziel);
                }
                if (zielGrund != null)
                {
                    job.Sperre = zielGrund;
                    job.Status = JobStatus.Fehler;
                    job.Fehler = zielGrund;
                    job.Hinweis = zielGrund;
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Quellenschutz: " + job.Name + ": " + zielGrund);
                    job = null;
                    continue;
                }
                break;
            }
            if (job == null)
            {
                // Verzoegert abschliessen: gleichzeitig endende Jobs sollen erst ihre Zaehlung
                // abschliessen, sonst meldet die Zusammenfassung zu wenige Dateien. Auch ein
                // bereits auf Fertig gesetzter Job gilt erst nach seiner UI-Finalisierung als beendet.
                if (AktiveAnzahl() == 0 && kontext.IstAllesFinalisiert)
                    Dispatcher.BeginInvoke(new Action(Abschluss), System.Windows.Threading.DispatcherPriority.Background);
                return;
            }

            int slot = -1;
            for (int s = 0; s < MaxSlots; s++) if (!_slots[s]) { slot = s; break; }
            if (slot < 0)
            {
                kontext.ZielAbmelden(zielReg);
                _warteschlange.Enqueue(job);   // bereits aus der Queue entfernt
                return;
            }

            _slots[slot] = true;
            job.Slot = slot + 1;
            job.Status = JobStatus.Aktiv;
            job.Prozent = 0;
            job.StatusAuffrischen();
            StatistikAktualisieren();

            Job aktuell = job;
            // Die Zielregistrierung ist oben bereits atomar mit der Reservierungspruefung erfolgt.
            // Vor Task.Run registrieren: auch ein noch nicht gestarteter Task wird beim Abbruch
            // abgewartet. Bei einem Fehler der Uebergabe wird sofort wieder abgemeldet.
            kontext.TaskAnmelden();
            kontext.FinalisierungAnmelden();
            try
            {
                Task.Run(delegate { Arbeite(aktuell, kontext, zielReg); });
            }
            catch
            {
                kontext.ZielAbmelden(zielReg);
                kontext.FinalisierungAbmelden();
                kontext.TaskAbmelden();
                throw;
            }
        }

        // Gilt der Task noch zum aktuellen Lauf? Pruefung und Umschaltung sind ueber
        // _laufLock serialisiert.
        private bool LaufAktuell(LaufKontext kontext)
        {
            lock (_laufLock)
            {
                return kontext != null && kontext == _laufKontext && !kontext.IstAbgebrochen;
            }
        }

        // Ueberschreibfreigabe gilt nur fuer den Lauf, in dem sie erteilt wurde.
        private static bool HatFreigabe(Job j, int lauf)
        {
            return j != null && j.Ueberschreiben && j.UeberschreibLauf == lauf;
        }

        private void Arbeite(Job j, LaufKontext kontext, Zielregistrierung zielReg)
        {
            int lauf = kontext.Id;
            Stopwatch uhr = Stopwatch.StartNew();
            long remuxMs = 0, pruefMs = 0;
            string temp = null;
            string tempRoh = null;
            try
            {
                // Veralteter Task: keine Analyse, keine Aenderung gemeinsamer Job-Daten,
                // kein Prozessstart. Die Pruefung steht vor der ersten Analyse.
                if (!LaufAktuell(kontext)) return;
#if AUDIT_DELAY_PRE
                // Nur Testbuild: Fenster unmittelbar vor dem ersten ffprobe-Start. Der Prozessstart
                // selbst muss den Abbruch abfangen (kein erneuter Lauf-Check hier).
                System.Threading.Thread.Sleep(3000);
#endif
                // Hauptquelle vor jeder Verarbeitung mit dem Zustand der Analyse abgleichen:
                // geaenderte oder nicht erreichbare Quellen duerfen nie mit veralteten Spurdaten
                // oder Zeitstempelbefunden konvertiert werden. Kein Prozessstart vor dieser Pruefung.
                long aktGroesse; DateTime aktMtime;
                if (!Helfer.DateiZustand(j.Quelle, out aktGroesse, out aktMtime))
                    throw new InvalidOperationException(Texte.QuelleVorVerarbeitungNichtErreichbar(j.Name));
                if (aktGroesse != j.Groesse || aktMtime != j.QuelleMtimeUtc)
                    throw new InvalidOperationException(Texte.QuelleSeitAnalyseGeaendert(j.Name));
                // Zusaetzliche Audiodateien vor der Verarbeitung pruefen: entfernte oder seit der
                // Auswahl geaenderte Dateien werden mit Grund gemeldet, nie stillschweigend ersetzt.
                string externFehler = ExternePruefen(j);
                if (externFehler != null) throw new InvalidOperationException(externFehler);
                double dauer;
                if (!SpurDauer(j.Quelle, "video", 0, kontext, out dauer) && !DauerErmitteln(j.Quelle, kontext, out dauer)) dauer = 0;
                // Externe Tonspuren koennen laenger sein als das Bild; der Fortschritt richtet
                // sich nach dem tatsaechlich laengsten Strom (inkl. Zeitversatz).
                foreach (Spur s in j.Spuren)
                {
                    if (!s.Ausgewaehlt || !s.Extern) continue;
                    double d = s.Dauer + s.VersatzMs / 1000.0;
                    if (d > dauer) dauer = d;
                }
#if AUDIT_DELAY
                // Nur Testbuild: Fenster nach der Dauerermittlung, vor der Uebernahme der
                // Ergebnisse, um Abbruch/Neustart gezielt zu provozieren.
                System.Threading.Thread.Sleep(3000);
#endif
                // Ergebnis der Analyse nur im noch gueltigen Lauf in die Job-Daten uebernehmen.
                lock (_laufLock)
                {
                    if (!LaufAktuell(kontext)) return;
                    j.Dauer = dauer;
                }

                string ordner = Path.GetDirectoryName(j.Ziel);
                if (!string.IsNullOrEmpty(ordner) && !Directory.Exists(ordner)) Directory.CreateDirectory(ordner);

                // Ausgabe zunaechst in eine eigene temporaere Datei im Zielordner - die vorhandene
                // MP4 wird erst nach erfolgreichem Remux und bestandener Pruefung ersetzt. Der
                // Pfad bleibt als lokale Variable an diesen Task gebunden; ein spaeterer Lauf
                // kann damit nie die Datei eines alten Tasks loeschen oder ueberschreiben.
                temp = j.Ziel + "." + Process.GetCurrentProcess().Id + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mkv2mp4-part";
                lock (_laufLock)
                {
                    if (!LaufAktuell(kontext)) { TempLoeschen(temp); return; }
                    // Warnungen gelten nur fuer den aktuellen Vorgang.
                    j.PruefWarnung = null;
                }
#if AUDIT_DELAY
                // Nur Testbuild: Temp-Datei anlegen (ffmpeg startet hier noch nicht) und ein
                // Fenster fuer den Abbruchtest oeffnen.
                try { File.WriteAllText(temp, "test"); } catch { }
                System.Threading.Thread.Sleep(3000);
#endif

                Protokoll.Schreibe(ProtokollStufe.Info, "Konvertierung gestartet: " + j.Name
                    + (j.Status == JobStatus.Vorhanden ? " (vorhandene MP4 wird ersetzt)" : ""));

                string stderr;
                bool korrigieren = j.Befund != null && j.Befund.Betroffen;
                bool quelleMp4 = string.Equals(Path.GetExtension(j.Quelle), ".mp4", StringComparison.OrdinalIgnoreCase);
                int code;
                if (korrigieren && quelleMp4)
                {
                    // MP4-Quelle mit Rasterfehler: nur die Zeitstempel neu schreiben (mp4fpsmod,
                    // Stream Copy, Quelle unangetastet); kein ffmpeg-Zwischenschritt noetig.
                    Protokoll.Schreibe(ProtokollStufe.Info, Texte.ZeitstempelKorrigiert(j.Name, Path.GetFileName(j.Ziel), j.Befund.P, j.Befund.Q));
                    code = LaufeMp4FpsMod(j, j.Quelle, temp, kontext, out stderr, 0, 50);
                    if (code != 0 || !File.Exists(temp))
                        throw new InvalidOperationException(string.IsNullOrEmpty(stderr)
                            ? Texte.Mp4FpsModFehler("Exitcode " + code) : Texte.Mp4FpsModFehler(ErsteZeile(stderr)));
                }
                else
                {
                    if (korrigieren) tempRoh = temp + ".roh.mp4";
                    // Ohne Korrektur laeuft ffmpeg bis 50 %; mit Korrektur 0-25 % ffmpeg und
                    // 25-50 % mp4fpsmod, danach die Pruefung 50-100 %.
                    code = StarteFfmpeg(j, korrigieren ? tempRoh : temp, kontext, out stderr, korrigieren, korrigieren ? 25 : 50);
                    if (code != 0 || !File.Exists(korrigieren ? tempRoh : temp))
                        throw new FfmpegAbbruch(FfmpegAuswerten(stderr, code, j.Spuren), code);
                    if (korrigieren)
                    {
                        // MKV-Quelle mit Rasterfehler: erst ffmpeg-Remux (Stream Copy), dann
                        // Zeitstempel der MP4 per mp4fpsmod auf das exakte Raster schreiben.
                        Protokoll.Schreibe(ProtokollStufe.Info, Texte.ZeitstempelKorrigiert(j.Name, Path.GetFileName(j.Ziel), j.Befund.P, j.Befund.Q));
                        code = LaufeMp4FpsMod(j, tempRoh, temp, kontext, out stderr, 25, 50);
                        TempLoeschen(tempRoh);
                        tempRoh = null;
                        if (code != 0 || !File.Exists(temp))
                            throw new InvalidOperationException(string.IsNullOrEmpty(stderr)
                                ? Texte.Mp4FpsModFehler("Exitcode " + code) : Texte.Mp4FpsModFehler(ErsteZeile(stderr)));
                    }
                }
                remuxMs = uhr.ElapsedMilliseconds;
                lock (_laufLock)
                {
                    if (!LaufAktuell(kontext))
                    {
                        TempLoeschen(temp);
                        if (_abbrechen)
                            Protokoll.Schreibe(ProtokollStufe.Warnung, "Abgebrochen: " + j.Name
                                + " nach " + Sekunden(remuxMs) + " - unvollstaendige Ausgabe entfernt.");
                        return;
                    }
                }

                // Remux fertig (50 %); bis der Paketfortschritt greift, zeigt der Balken Aktivitaet.
                lock (_laufLock)
                {
                    if (!LaufAktuell(kontext)) return;
                    j.Prozent = Math.Max(j.Prozent, 50);
                    j.Unbestimmt = true;
                    j.Status = JobStatus.Pruefung;
                }
                Dispatcher.Invoke(new Action(delegate { SetzeStatus(Texte.Pruefung(j.Name), Helfer.TextGrau); }));
#if AUDIT_DELAY
                // Nur Testbuild: sichtbares Fenster in der Paketpruefung fuer den Abbruchtest.
                System.Threading.Thread.Sleep(3000);
#endif
                Protokoll.Schreibe(ProtokollStufe.Info, "Umwandlung fertig: " + j.Name + " (" + Sekunden(remuxMs) + ")");

                long pruefStart = uhr.ElapsedMilliseconds;
                string pruefHinweis;
                string pruef = PruefePakete(j, kontext, temp, out pruefHinweis);
                pruefMs = uhr.ElapsedMilliseconds - pruefStart;
                // Abweichungen (Verlust/Spur) sichern eine vorhandene MP4; eine unvollstaendige
                // Pruefung wird als Hinweis gefuehrt und stellt die MP4 bereit.
                if (pruef != null)
                {
                    lock (_laufLock)
                    {
                        if (!LaufAktuell(kontext)) return;
                        j.PruefWarnung = pruef;
                    }
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Pruefung: " + j.Name + ": " + pruef
                        + " - MP4 bleibt erhalten (Remux war erfolgreich).");
                    // Eine bereits vorhandene MP4 wird bei nachgewiesener Abweichung nicht
                    // stillschweigend durch die mangelhafte Ausgabe ersetzt.
                    if (HatFreigabe(j, lauf))
                    {
                        TempLoeschen(temp);
                        throw new InvalidOperationException("Pruefung: " + pruef
                            + " - vorhandene MP4 bleibt erhalten.");
                    }
                }
                else if (pruefHinweis != null)
                {
                    lock (_laufLock)
                    {
                        if (!LaufAktuell(kontext)) return;
                        j.PruefWarnung = pruefHinweis;
                    }
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Pruefung: " + j.Name + ": " + pruefHinweis
                        + " - MP4 wird bereitgestellt.");
                }

                // Erst jetzt bereitstellen: atomarer Ersatz, vorhandene MP4 bleibt bei Fehler erhalten.
                string ersatzFehler;
                lock (_laufLock)
                {
                    if (!LaufAktuell(kontext))
                    {
                        TempLoeschen(temp);
                        return;
                    }
                    ersatzFehler = Bereitstellen(j, temp, lauf, kontext, _dialogQuellen);
                }
                if (ersatzFehler != null)
                    throw new InvalidOperationException(ersatzFehler);

                // 100 % und Fertig im selben Schritt: keine Wartezeit dazwischen.
                lock (_laufLock)
                {
                    if (!LaufAktuell(kontext)) return;
                    j.Unbestimmt = false;
                    j.Prozent = 100;
                    j.Status = JobStatus.Fertig;
                }
                UebernehmeZeitstempel(j);
                UntertitelExtrahieren(j, kontext);
                lock (_laufLock)
                {
                    if (!LaufAktuell(kontext)) return;
                    j.Hinweis = HinweisAuswahl(j);
                }
                Protokoll.Schreibe(ProtokollStufe.Erfolg, "Fertig: " + j.Name
                    + " (Umwandlung " + Sekunden(remuxMs) + ", Pruefung " + Sekunden(pruefMs) + ")"
                    + (string.IsNullOrEmpty(j.Hinweis) ? "" : " - " + j.Hinweis));
                // Bewusst bzw. nach Freigabe weggelassene Forced-Untertitel bleiben im
                // abschliessenden Protokoll eindeutig nachvollziehbar.
                if (!string.IsNullOrEmpty(j.ForcedAusgelassen))
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Forced-Untertitel nicht uebernommen: "
                        + j.Name + ": " + j.ForcedAusgelassen);
            }
            catch (Exception ex)
            {
                FfmpegAbbruch fa = ex as FfmpegAbbruch;
                string grund = fa != null ? fa.Diagnose.Grund : ex.Message;
                bool aktuell;
                lock (_laufLock)
                {
                    aktuell = LaufAktuell(kontext);
                    if (aktuell)
                    {
                        j.Status = JobStatus.Fehler;
                        j.Fehler = grund;
                        j.Hinweis = grund;
                    }
                }
                if (aktuell)
                {
                    if (fa != null)
                        {
                            ProtokolliereFfmpegFehler(j, fa.Diagnose, fa.Code);
                            string ausgabe = Protokoll.SpeichereFfmpegAusgabe(j.Name, fa.Diagnose.Roh);
                            if (ausgabe != null)
                                Protokoll.Schreibe(ProtokollStufe.Fehler, "  Vollstaendige ffmpeg-Ausgabe: " + ausgabe);
                            Protokoll.Schreibe(ProtokollStufe.Fehler, "  Umwandlung " + Sekunden(remuxMs)
                                + (pruefMs > 0 ? ", Pruefung " + Sekunden(pruefMs) : ""));
                        }
                        else
                        {
                            Protokoll.Schreibe(ProtokollStufe.Fehler, "Fehler bei '" + j.Name + "': " + ex.Message
                                + " (Umwandlung " + Sekunden(remuxMs)
                                + (pruefMs > 0 ? ", Pruefung " + Sekunden(pruefMs) : "") + ")");
                        }
                        // Grund sofort in der unteren Laufschrift zeigen (Datei + Ursache).
                        string meldung = Texte.FehlerZeile(j.Name, grund);
                        Dispatcher.BeginInvoke(new Action(delegate { SetzeStatus(meldung, Helfer.Rot); }));
                }
            }
            finally
            {
                // Reihenfolge: erst Temp/Prozesse bereinigen, dann die UI-Arbeit anstossen,
                // zuletzt den Task abmelden (signalisiert die vollstaendige Bereinigung).
                TempLoeschen(temp);
                TempLoeschen(tempRoh);
                kontext.ZielAbmelden(zielReg);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    // Erst Zaehlung, Entfernen und Statistik abschliessen, dann den Job als
                    // finalisiert abmelden; erst danach darf der Lauf beendet werden.
                    try
                    {
                        if (!LaufAktuell(kontext)) return;
                        if (j.Slot >= 1 && j.Slot <= MaxSlots) _slots[j.Slot - 1] = false;
                        j.Slot = 0;
                        j.StatusAuffrischen();
                        if (j.Status == JobStatus.Fertig)
                        {
                            if (j.Hinweis != null && j.Hinweis.Length > 0)
                                SetzeStatus(j.Name + ": " + j.Hinweis, Helfer.TextGrau);
                            _anzahlFertig++;
                            if (j.HatUtSpuren && j.UtUebernommen == 0 && j.UtExportOk == 0) _anzahlOhneUt++;
                            if (j.UtUebernommen > 0) _anzahlMitUt++;
                            if (j.UtExportOk > 0) _anzahlUtExport++;
                            if (j.HatVerworfeneTonspuren) _anzahlMitAudioVerworfen++;
                            bool videoVerworfen = false;
                            if (j.Spuren != null)
                                foreach (Spur s in j.Spuren)
                                    if (s.Typ == "video" && !s.Ausgewaehlt) videoVerworfen = true;
                            if (videoVerworfen) _anzahlMitVideo++;
                            if (!string.IsNullOrEmpty(j.PruefWarnung)) _anzahlMitWarnung++;
                            _jobs.Remove(j);
                        }
                        StatistikAktualisieren();
                    }
                    finally
                    {
                        kontext.FinalisierungAbmelden();
                    }
                    if (!_abbrechen && !_pausiert) StarteNaechsten();
                }), System.Windows.Threading.DispatcherPriority.Background);
                kontext.TaskAbmelden();
            }
        }

        // ------------------------------------------------------------ Untertitel separat

        // Ausgabeformat je Codec (nur verlustfreie Stream Copy).
        private static string UntertitelFormat(string codec)
        {
            switch ((codec ?? "").ToLowerInvariant())
            {
                case "subrip": return "srt";
                case "ass": case "ssa": return "ass";
                case "hdmv_pgs_subtitle": return "sup";
                case "webvtt": return "vtt";
                case "mov_text": return "srt";
                default: return null;   // z. B. dvd_subtitle: nicht als Einzeldatei verlustfrei
            }
        }

        // Eindeutiger Name neben der MKV: <Basis>.<sprache>.<ext>, bei Kollision .2.
        private static string UntertitelZiel(string basis, string sprache, string format, HashSet<string> belegt)
        {
            string kandidat = basis + "." + sprache + "." + format;
            int n = 2;
            while (belegt.Contains(kandidat) || File.Exists(kandidat))
            {
                kandidat = basis + "." + sprache + "." + n + "." + format;
                n++;
            }
            belegt.Add(kandidat);
            return kandidat;
        }

        // Markierte Untertitelspuren verlustfrei neben die MKV schreiben; bestehende Dateien
        // werden nie ueberschrieben (nur fortlaufend nummeriert).
        private void UntertitelExtrahieren(Job j, LaufKontext kontext)
        {
            if (j.Spuren == null) return;
            HashSet<string> belegt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int ok = 0, fehler = 0;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Extrahieren) continue;
                if (!LaufAktuell(kontext)) return;
                string format = UntertitelFormat(s.Codec);
                if (format == null)
                {
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Untertitel nicht extractbar: " + j.Name + " "
                        + s.Bezeichnung + " (" + s.Codec + ") - nicht verlustfrei als Einzeldatei");
                    fehler++;
                    continue;
                }
                string ordner = Path.GetDirectoryName(j.Ziel);
                string basis = Path.Combine(ordner, Path.GetFileNameWithoutExtension(j.Quelle));
                string sprache = string.IsNullOrEmpty(s.SpracheCode) || s.SpracheCode == "und"
                    ? "und" : s.SpracheCode.ToLowerInvariant();
                string ziel = UntertitelZiel(basis, sprache, format, belegt);
                string gespeichert;
                string utGrund;
                if (ExtrahiereUntertitel(j, s, format, basis, sprache, kontext, out gespeichert, out utGrund))
                {
                    ok++;
                    Protokoll.Schreibe(ProtokollStufe.Erfolg, "Untertitel gespeichert: " + Path.GetFileName(gespeichert)
                        + " (" + s.Codec + ")");
                }
                else if (LaufAktuell(kontext))
                {
                    fehler++;
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Untertitel fehlgeschlagen: " + j.Name + " "
                        + s.Bezeichnung + " (" + s.Codec + ")"
                        + (string.IsNullOrEmpty(utGrund) ? "" : ": " + utGrund));
                }
            }
            j.UtExportOk = ok;
            j.UtExportFehler = fehler;
            if (ok > 0 || fehler > 0) j.UtHinweis = Texte.UtErgebnis(ok, fehler);
            j.StatusAuffrischen();
        }

        private bool ExtrahiereUntertitel(Job j, Spur s, string format, string basis, string sprache,
            LaufKontext kontext, out string gespeichert, out string grund)
        {
            gespeichert = null;
            grund = null;
            // Eigene temporaere Datei: eine zwischenzeitlich entstandene Zieldatei wird nie
            // ueberschrieben; bereitgestellt wird erst nach erfolgreichem Schreiben.
            string temp = basis + "." + Process.GetCurrentProcess().Id + "."
                + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mkv2mp4-part";
            ProcessStartInfo psi = new ProcessStartInfo(_ffmpeg,
                "-nostdin -hide_banner -loglevel error -stats_period 0.5 -progress pipe:1 -nostats"
                + " -i " + Helfer.Q(j.Quelle)
                + " -map 0:s:" + s.TypNr + " -c copy -f " + format + " -y " + Helfer.Q(temp));
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p = null;
            System.Threading.Timer waechter = null;
            try
            {
                p = kontext.Starten(psi);
                if (p == null) return false;
                Task<string> errTask = p.StandardError.ReadToEndAsync();
                long letzteAktivitaet = DateTime.UtcNow.Ticks;
                int haengt = 0;
                waechter = new System.Threading.Timer(delegate
                {
                    try
                    {
                        long ms = (DateTime.UtcNow.Ticks - Interlocked.Read(ref letzteAktivitaet)) / TimeSpan.TicksPerMillisecond;
                        if (!p.HasExited && ms > UntertitelInaktivitaetMs)
                        {
                            Interlocked.Exchange(ref haengt, 1);
                            ProzessBaumBeenden(p);
                        }
                    }
                    catch { }
                }, null, 5000, 5000);
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    Interlocked.Exchange(ref letzteAktivitaet, DateTime.UtcNow.Ticks);
                    if (kontext.IstAbgebrochen) { ProzessBaumBeenden(p); break; }
                }
                if (!p.WaitForExit(5000))
                {
                    ProzessBaumBeenden(p);
                    Interlocked.Exchange(ref haengt, 1);
                }
                string err;
                try
                {
                    if (!errTask.Wait(2000))
                    {
                        ProzessBaumBeenden(p);
                        Interlocked.Exchange(ref haengt, 1);
                        err = "";
                    }
                    else err = errTask.Result;
                }
                catch { err = ""; }
                if (haengt != 0)
                {
                    grund = Texte.UtKeineFortschrittsmeldung(UntertitelInaktivitaetMs / 1000);
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "  ffmpeg Untertitel: " + grund);
                    return false;
                }
                if (kontext.IstAbgebrochen) return false;
                if (p.ExitCode != 0 || !File.Exists(temp) || new FileInfo(temp).Length == 0)
                {
                    string erste = ErsteZeile(err);
                    grund = p.ExitCode != 0
                        ? (string.IsNullOrEmpty(erste) ? Texte.FehlerOhneMeldung : erste) + " (Exitcode " + CodeText(p.ExitCode) + ")"
                        : Texte.FehlerMp4Fehlt;
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "  ffmpeg Untertitel: " + grund);
                    return false;
                }
                string fehler;
                gespeichert = UntertitelBereitstellen(temp, basis, sprache, format, out fehler);
                if (gespeichert == null)
                {
                    grund = fehler;
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "  Untertitel nicht bereitstellbar: " + fehler);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                grund = ex.Message;
                Protokoll.Schreibe(ProtokollStufe.Warnung, "  ffmpeg Untertitel: " + ex.Message);
                return false;
            }
            finally
            {
                try { if (waechter != null) waechter.Dispose(); } catch { }
                // Nur die eigene temporaere Ausgabe entfernen (nach erfolgreichem Move ein No-op).
                TempLoeschen(temp);
                if (p != null)
                {
                    kontext.ProzessEntfernen(p);
                    p.Dispose();
                }
            }
        }

        // Stellt die fertige Untertiteldatei ohne Ueberschreiben bereit; ein zwischenzeitlich
        // belegter Name wird fortlaufend nummeriert (File.Move ueberschreibt nie).
        private static string UntertitelBereitstellen(string temp, string basis, string sprache,
            string format, out string fehler)
        {
            fehler = null;
            for (int n = 1; n < 1000; n++)
            {
                string kandidat = n == 1
                    ? basis + "." + sprache + "." + format
                    : basis + "." + sprache + "." + n + "." + format;
                try
                {
                    File.Move(temp, kandidat);
                    return kandidat;
                }
                catch (IOException)
                {
                    if (File.Exists(kandidat)) continue;   // belegt: naechster Name
                    fehler = Texte.UtZielNichtAnlegbar(kandidat);
                    return null;
                }
                catch (Exception ex)
                {
                    fehler = ex.Message;
                    return null;
                }
            }
            fehler = Texte.UtKeinFreierName;
            return null;
        }

        // Millisekunden als Sekundenangabe fuer das Protokoll.
        private static string Sekunden(long ms)
        {
            return (ms / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s";
        }

        // Erstellungs- und Aenderungsdatum der MKV auf die fertige MP4 uebernehmen.
        private static void UebernehmeZeitstempel(Job j)
        {
            try
            {
                DateTime erstellt = File.GetCreationTime(j.Quelle);
                DateTime geaendert = File.GetLastWriteTime(j.Quelle);
                File.SetCreationTime(j.Ziel, erstellt);
                File.SetLastWriteTime(j.Ziel, geaendert);
                Protokoll.Schreibe(ProtokollStufe.Info, "Zeitstempel uebernommen: " + j.Name
                    + " (" + geaendert.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + ")");
            }
            catch (Exception ex)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Zeitstempel nicht uebernommen: " + j.Name + ": " + ex.Message);
            }
        }

        // Entfernt genau den uebergebenen temporaeren Pfad (an den Task gebunden).
        // Windows gibt die Handles beendeter Prozesse kurz verzoegert frei (Virenscanner/Indexer
        // aehnlich): bis zu 5 Versuche mit wachsendem Abstand (100+200+300+400 ms = 1 s).
        private const int TempLoeschVersuche = 5;
        private const int TempLoeschPauseMs = 100;
        private static void TempLoeschen(string pfad)
        {
            if (string.IsNullOrEmpty(pfad)) return;
#if AUDIT_DELAY
            // Nur Testbuild: kontrolliert verzoegerte Temp-Bereinigung fuer den Abbruchtest.
            if (File.Exists(pfad)) System.Threading.Thread.Sleep(20000);
#endif
            Exception letzter = null;
            for (int versuch = 1; versuch <= TempLoeschVersuche; versuch++)
            {
                try
                {
                    if (!File.Exists(pfad)) return;
                    File.Delete(pfad);
                    return;
                }
                catch (Exception ex)
                {
                    letzter = ex;
                    if (versuch < TempLoeschVersuche)
                        System.Threading.Thread.Sleep(TempLoeschPauseMs * versuch);
                }
            }
            Protokoll.Schreibe(ProtokollStufe.Warnung, "Temporaere Ausgabe nicht entfernt ("
                + pfad + "): " + letzter.Message);
        }

        // Stellt die gepruefte temporaere Ausgabe am endgueltigen Ziel bereit. Eine vorhandene MP4
        // wird nur mit Freigabe fuer genau diese Datei und nur ersetzt, wenn sie sich seit dem
        // Start nicht geaendert hat. Bei jedem Fehler bleibt sie erhalten (Sicherung + Meldung).
        // Quellen dieses Laufs werden nie ersetzt - unabhaengig von einer Ueberschreibfreigabe.
        private static string Bereitstellen(Job j, string temp, int lauf, LaufKontext kontext, LaufKontext dialogQuellen)
        {
            if (kontext == null) return BereitstellenKern(j, temp, lauf);
            return kontext.BereitstellenGeschuetzt(j.Ziel,
                delegate { return BereitstellenKern(j, temp, lauf); }, dialogQuellen);
        }

        private static string BereitstellenKern(Job j, string temp, int lauf)
        {
            string ziel = j.Ziel;
            if (!File.Exists(ziel))
            {
                try { File.Move(temp, ziel); return null; }
                catch (Exception ex)
                {
                    return Texte.ZielNichtErstellbar(ziel, ex.Message);
                }
            }

            // Zwischenzeitlich entstandene oder ausgetauschte Zieldatei: ohne Freigabe nicht ersetzen.
            // Die Freigabe gilt nur fuer den Lauf, in dem sie erteilt wurde.
            bool freigabe = false;
            try
            {
                FileInfo jetzt = new FileInfo(ziel);
                freigabe = j.Ueberschreiben
                    && j.UeberschreibLauf == lauf
                    && j.ZielAltGroesse == jetzt.Length
                    && j.ZielAltMtime == jetzt.LastWriteTimeUtc;
            }
            catch { freigabe = false; }
            if (!freigabe)
                return Texte.ZielZwischenzeitlichGeaendert(ziel);

            string sicherung = ziel + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mkv2mp4-alt";
            try
            {
                File.Replace(temp, ziel, sicherung, true);
                try { File.Delete(sicherung); } catch { }
                return null;
            }
            catch (Exception ersatzFehler)
            {
                // Fallback fuer Netzlaufwerke ohne Replace-Unterstuetzung.
                try
                {
                    File.Move(ziel, sicherung);
                    try
                    {
                        File.Move(temp, ziel);
                    }
                    catch
                    {
                        try { File.Move(sicherung, ziel); } catch { }
                        throw;
                    }
                    try { File.Delete(sicherung); } catch { }
                    return null;
                }
                catch (Exception fallbackFehler)
                {
                    bool wiederhergestellt = !File.Exists(ziel) && File.Exists(sicherung);
                    if (wiederhergestellt)
                    {
                        try { File.Move(sicherung, ziel); wiederhergestellt = File.Exists(ziel); } catch { }
                    }
                    string ort = Texte.SicherungOrt(sicherung, File.Exists(sicherung));
                    return Texte.ErsetzenFehlgeschlagen(ersatzFehler.Message, fallbackFehler.Message, ort);
                }
            }
        }

        // Meldet einen Dateifortschritt monoton (nie rueckwaerts) an die Oberflaeche.
        private void MeldeFortschritt(Job j, LaufKontext kontext, int prozent)
        {
            if (prozent <= j.Prozent) return;
            Dispatcher.Invoke(new Action(delegate
            {
                if (kontext != _laufKontext || !kontext.IstAktiv || prozent <= j.Prozent) return;
                j.Unbestimmt = false;
                j.Prozent = prozent;
                StatistikAktualisieren();
            }));
        }

        // Netzlaufwerk/UNC: dort kostet +faststart einen zweiten Schreibdurchlauf
        // (Datei wird komplett umgeschrieben) und laesst den Fortschritt bei 99 % stehen.
        private static bool IstNetzwerkpfad(string pfad)
        {
            if (pfad.StartsWith("\\\\")) return true;
            try
            {
                string wurzel = Path.GetPathRoot(pfad);
                if (string.IsNullOrEmpty(wurzel)) return false;
                return new DriveInfo(wurzel).DriveType == DriveType.Network;
            }
            catch { return false; }
        }

        // ------------------------------------------------------------ Audio-Schnellpruefung
        // Prueft alle Tonspuren lokal gespeicherter Dateien mit kurzen Dekodier-Stichproben
        // (Anfang, Mitte, Ende; je 2 s). Keine Pruefdateien, keine vollstaendige Dekodierung,
        // keine Auswirkung auf den Konvertierungsfortschritt.
        private readonly Queue<Job> _pruefWarteschlange = new Queue<Job>();
        private readonly object _pruefLock = new object();
        private readonly List<Process> _pruefProzesse = new List<Process>();
        private int _pruefAktiv;                         // laufende Arbeiter (nicht Dateien)
        private volatile bool _pruefungStopp;
        private const int PruefParallel = 2;
        private const int PruefLimitMs = 5000;
        private const double PruefStichprobeSek = 2.0;
#if AUDIT_FAST
        // Nur Testbuild (csc /define:AUDIT_FAST): kurze Limits fuer den Haenger-Test.
        private const int RemuxInaktivitaetMs = 5000;
        private const int UntertitelInaktivitaetMs = 5000;
#else
        // Kein Fortschritt (bei -progress alle 0,5 s) seit 10 Minuten: Prozess gilt als haengend.
        private const int RemuxInaktivitaetMs = 10 * 60 * 1000;
        // Auch die Untertitel-Extraktion meldet Fortschritt; 10 min ohne Meldung = haengend.
        private const int UntertitelInaktivitaetMs = 10 * 60 * 1000;
#endif

        // Nur interne/externe lokale Datentraeger. UNC, Netzlaufwerke und Verknuepfungen
        // (deren Ziel ein Netzwerk sein kann) werden uebersprungen.
        private static bool IstLokaleDatei(string pfad)
        {
            try
            {
                if (string.IsNullOrEmpty(pfad) || pfad.StartsWith(@"\\")) return false;
                string wurzel = Path.GetPathRoot(pfad);
                if (string.IsNullOrEmpty(wurzel) || wurzel.Length < 2) return false;
                DriveInfo d = new DriveInfo(wurzel);
                if (d.DriveType != DriveType.Fixed && d.DriveType != DriveType.Removable) return false;
                FileAttributes a = File.GetAttributes(pfad);
                if ((a & FileAttributes.ReparsePoint) != 0) return false;
                return true;
            }
            catch { return false; }
        }

        private void AudioPruefungEinreihen(IEnumerable<Job> jobs)
        {
            if (_schliessenBegonnen || _pruefungStopp) return;
            if (jobs == null) return;
            List<Job> liste = new List<Job>();
            foreach (Job j in jobs)
                if (j != null && j.Status != JobStatus.Fertig && j.Status != JobStatus.Fehler && j.Spuren != null)
                    liste.Add(j);
            if (liste.Count == 0) return;
            lock (_pruefLock) { foreach (Job j in liste) _pruefWarteschlange.Enqueue(j); }
            PruefArbeiterStarten();
        }

        private void PruefArbeiterStarten()
        {
            if (_schliessenBegonnen || _pruefungStopp) return;
            lock (_pruefLock)
            {
                while (_pruefAktiv < PruefParallel && _pruefWarteschlange.Count > 0)
                {
                    _pruefAktiv++;
                    Task.Run(new Action(PruefArbeiter));
                }
            }
        }

        private void PruefArbeiter()
        {
            while (true)
            {
                Job j;
                lock (_pruefLock)
                {
                    if (_pruefungStopp || _pruefWarteschlange.Count == 0) { _pruefAktiv--; return; }
                    j = _pruefWarteschlange.Dequeue();
                }
                try { PruefeAudio(j); }
                catch (Exception ex)
                {
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Audio-Pruefung nicht moeglich (" + j.Name + "): " + ex.Message);
                }
            }
        }

        // Eine Stichprobe. mux=true prueft den echten MP4-Muxpfad (Stream Copy mit ADTS-Filter,
        // fragmentiertes MP4 in die Pipe, keine Datei); mux=false dekodiert die Audiodaten.
        // Rueckgabe -999 = Zeitlimit, sonst ffmpeg-Exitcode.
        private int AudioStichprobe(string datei, double position, int timeoutMs, out string fehler)
        {
            fehler = null;
            string args = "-nostdin -hide_banner -v error -ss "
                + position.ToString("0.###", CultureInfo.InvariantCulture)
                + " -t " + PruefStichprobeSek.ToString("0.0", CultureInfo.InvariantCulture)
                + " -i " + Helfer.Q(datei)
                + " -map 0:a -vn -sn -dn -c:a pcm_s16le -f null -";
            ProcessStartInfo psi = new ProcessStartInfo(_ffmpeg, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p;
            // Start und Registrierung atomar gegenueber AudioPruefungBeenden/Programmende.
            lock (_pruefProzesse)
            {
                if (_pruefungStopp)
                {
                    fehler = Texte.PruefungAbgebrochen;
                    return -1;
                }
                p = Process.Start(psi);
                _pruefProzesse.Add(p);
            }
            try
            {
                Task<string> err = p.StandardError.ReadToEndAsync();
                // Ausgabe verwerfen (bei mux schreibt ffmpeg das MP4 nach stdout).
                Task aus = Task.Run(new Action(delegate
                {
                    try { p.StandardOutput.BaseStream.CopyTo(Stream.Null); } catch { }
                }));
                if (!p.WaitForExit(timeoutMs))
                {
                    // Vollstaendigen Baum beenden, damit auch hier kein Kind des Pruefprozesses
                    // zurueckbleibt (kein reines p.Kill() des Elternprozesses).
                    try { ProzessBaumBeenden(p); } catch { }
                    fehler = Texte.PruefungZeit;
                    return -999;
                }
                try { aus.Wait(1000); } catch { }
                fehler = err.Result;
                return p.ExitCode;
            }
            finally
            {
                lock (_pruefProzesse) { _pruefProzesse.Remove(p); }
                try { p.Dispose(); } catch { }
            }
        }

        // Eindeutige Audio-/Datenfehler in der ffmpeg-Ausgabe. ffmpeg liefert bei manchen
        // Schaeden Exitcode 0 und meldet den Fehler nur auf stderr - deshalb wird beides geprueft.
        private static bool AudioMeldungFehlerhaft(string stderr)
        {
            if (string.IsNullOrEmpty(stderr)) return false;
            string s = stderr.ToLowerInvariant();
            string[] muster = {
                "error parsing adts frame header",
                "invalid data found when processing input",
                "error while decoding",
                "decode_slice_header error",
                "frame crc mismatch",
                "corrupt input packet",
                "packet corrupt",
                "invalid audio frame",
                "invalid frame size",
                "could not find sync byte",
                "max resync size reached",
                "read_timestamp() failed",
                "channel element",
                "sample rate index",
                "header missing",
                "truncated"
            };
            foreach (string m in muster) if (s.Contains(m)) return true;
            return false;
        }

        private void PruefeAudio(Job j)
        {
            if (_pruefungStopp || j.Spuren == null) return;
            if (_ffmpeg == null) return;
            int tonspuren = 0;
            // Nur die Tonspuren der Videodatei selbst pruefen; zusaetzliche Audiodateien sind
            // eigene Quellen und werden bei der abschliessenden Paketpruefung geprueft.
            foreach (Spur s in j.Spuren) if (s.Typ == "audio" && !s.Extern) tonspuren++;
            if (tonspuren == 0)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Audio-Pruefung: " + j.Name
                    + " - keine eigene Tonspur (Fehlerhaft – ohne Tonspur), nicht konvertierbar.");
                return;
            }
            if (!IstLokaleDatei(j.Quelle))
            {
                Protokoll.Schreibe(ProtokollStufe.Info, "Audio-Pruefung uebersprungen (kein lokaler Datentraeger): " + j.Name);
                return;
            }

            long groesse = -1;
            DateTime mtime = DateTime.MinValue;
            try { FileInfo fi = new FileInfo(j.Quelle); groesse = fi.Length; mtime = fi.LastWriteTimeUtc; } catch { }

            double dauer = j.Dauer;
            if (dauer < 1.0) { try { if (!DauerErmitteln(j.Quelle, null, out dauer)) dauer = 0; } catch { dauer = 0; } }

            List<double> stellen = new List<double>();
            if (dauer >= 1.0)
            {
                stellen.Add(0);
                if (dauer > 4) stellen.Add(dauer / 2.0);
                if (dauer > 2) stellen.Add(Math.Max(0, dauer - PruefStichprobeSek));
            }
            if (stellen.Count == 0)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Audio-Pruefung nicht vollstaendig (" + j.Name
                    + "): Dauer unbekannt.");
                return;
            }

            Stopwatch uhr = Stopwatch.StartNew();
            string grund = null;
            bool dekodierHinweis = false;

            foreach (double pos in stellen)
            {
                if (_pruefungStopp) { grund = Texte.PruefungAbgebrochen; break; }
                long rest = PruefLimitMs - uhr.ElapsedMilliseconds;
                if (rest < 200) { grund = Texte.PruefungZeit; break; }
                string err;
                // Tatsaechliche Dekodierung aller Tonspuren; der Remux entscheidet ueber die
                // Umwandlung, Befunde bleiben Hinweise.
                int code = AudioStichprobe(j.Quelle, pos, (int)Math.Min(rest, 3000), out err);
                if (_pruefungStopp) { grund = Texte.PruefungAbgebrochen; break; }
                if (code == -999) { grund = Texte.PruefungZeit; break; }
                if (code != 0 || AudioMeldungFehlerhaft(err)) dekodierHinweis = true;
            }
            uhr.Stop();

            // Zwischenzeitlich veraenderte Quelle: Ergebnis nicht verwerten.
            try
            {
                FileInfo fi = new FileInfo(j.Quelle);
                if (groesse >= 0 && (fi.Length != groesse || fi.LastWriteTimeUtc != mtime)) grund = Texte.PruefungGeaendert;
            }
            catch { grund = Texte.PruefungGeaendert; }

            string name = j.Name;
            if (grund != null)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Audio-Pruefung nicht vollstaendig (" + name + "): " + grund
                    + " - Datei wird regulaer umgewandelt.");
            }
            else if (dekodierHinweis)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Audio-Pruefung: " + name
                    + ": einzelne Audiodekodierfehler erkannt - fuer Stream Copy unkritisch, Umwandlung bleibt moeglich ("
                    + uhr.ElapsedMilliseconds + " ms).");
            }
            else
            {
                Protokoll.Schreibe(ProtokollStufe.Info, "Audio-Pruefung ohne Auffaelligkeiten (" + name + ", "
                    + stellen.Count + " Stichprobe(n), " + uhr.ElapsedMilliseconds + " ms) - keine Garantie auf Fehlerfreiheit.");
            }
        }

        // Laufende Pruefungen stoppen, ohne Prozesse zu beenden (Programmende: Bereinigung
        // erfolgt im Hintergrund einschliesslich Kindprozessen).
        private void AudioPruefungStoppen()
        {
            _pruefungStopp = true;
            lock (_pruefLock) { _pruefWarteschlange.Clear(); }
        }

        // Laufende Pruefungen beenden (Abbruch, neues Einlesen; schnell und nicht blockierend).
        private void AudioPruefungBeenden()
        {
            AudioPruefungStoppen();
            // Waehrend des Schliessens beendet die Hintergrundbereinigung die vollstaendigen
            // Prozessbaeume. Ein vorschnelles p.Kill() des Elternprozesses wuerde deren
            // Kindprozesse der Baumbereinigung entziehen.
            if (_schliessenBegonnen) return;
            List<Process> prozesse;
            lock (_pruefProzesse) { prozesse = new List<Process>(_pruefProzesse); }
            foreach (Process p in prozesse) { try { p.Kill(); } catch { } }
        }

        private List<Process> AudioProzesseSnapshot()
        {
            lock (_pruefProzesse) { return new List<Process>(_pruefProzesse); }
        }

        // ------------------------------------------------------------ Fehlerdiagnose
        // Ergebnis einer ffmpeg-Auswertung: verstaendlicher Grund, betroffene Spur und die
        // Originalmeldungen (gekappt, damit Protokoll und Speicher begrenzt bleiben).
        private sealed class FfmpegDiagnose
        {
            public string Grund;
            public string Spur;
            public List<string> Zeilen = new List<string>();
            public string Roh;          // vollstaendige ffmpeg-Ausgabe fuer die Analysedatei
        }

        // Ausnahme mit vollstaendiger ffmpeg-Diagnose (Datei, Spur, Meldungen, Exitcode).
        private sealed class FfmpegAbbruch : Exception
        {
            public readonly FfmpegDiagnose Diagnose;
            public readonly int Code;
            public FfmpegAbbruch(FfmpegDiagnose d, int code) : base(d.Grund) { Diagnose = d; Code = code; }
        }

        private const int MaxFehlerzeilen = 5;
        private const int MaxZeilenLaenge = 300;

        // Bekannte AVERROR-Namen zu den Exitcodes von ffmpeg 6/7. Unbekannte Codes bleiben ohne
        // Namen (keine willkuerliche Zuordnung).
        private static string AVERRORName(int code)
        {
            switch (code)
            {
                case -2: return "AVERROR(ENOENT)";
                case -13: return "AVERROR(EACCES)";
                case -28: return "AVERROR(ENOSPC)";
                case -32: return "AVERROR(EPIPE)";
                case -1094995529: return "AVERROR_INVALIDDATA";
                case -541478725: return "AVERROR_EOF";
                case -1313558101: return "AVERROR_UNKNOWN";
                default: return null;
            }
        }

        // Exitcode dezimal, hexadezimal und - falls bekannt - mit AVERROR-Namen.
        private static string CodeText(int code)
        {
            string hex = "0x" + ((uint)code).ToString("X8", CultureInfo.InvariantCulture);
            string name = AVERRORName(code);
            return code + " (" + hex + (name == null ? "" : ", " + name) + ")";
        }

        // Erste aussagekraeftige Zeile einer Werkzeug-Ausgabe (gekuerzt).
        private static string ErsteZeile(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            foreach (string z in text.Split('\n'))
            {
                string s = z.Trim();
                if (s.Length == 0) continue;
                if (s.StartsWith("Last message repeated", StringComparison.OrdinalIgnoreCase)) continue;
                return s.Length > MaxZeilenLaenge ? s.Substring(0, MaxZeilenLaenge - 3) + "..." : s;
            }
            return null;
        }

        // Wertet die ffmpeg-Fehlerausgabe aus. Grundtexte werden nur aus tatsaechlichen
        // Meldungen abgeleitet; ohne bekannte Meldung wird die Originalzeile verwendet.
        private static FfmpegDiagnose FfmpegAuswerten(string stderr, int code, List<Spur> spuren)
        {
            FfmpegDiagnose d = new FfmpegDiagnose();
            List<string> roh = new List<string>();
            if (!string.IsNullOrEmpty(stderr))
            {
                foreach (string z in stderr.Split('\n'))
                {
                    string s = z.Trim();
                    if (s.Length == 0) continue;
                    if (s.StartsWith("Last message repeated", StringComparison.OrdinalIgnoreCase)) continue;
                    if (roh.Contains(s)) continue;
                    roh.Add(s.Length > MaxZeilenLaenge ? s.Substring(0, MaxZeilenLaenge - 3) + "..." : s);
                }
            }
            for (int i = 0; i < roh.Count && d.Zeilen.Count < MaxFehlerzeilen; i++) d.Zeilen.Add(roh[i]);
            d.Roh = stderr != null && stderr.Length > 262144 ? stderr.Substring(0, 262144) + "\n... (gekuerzt)" : stderr;
            string alle = string.Join("\n", roh).ToLowerInvariant();

            // Betroffene Spur aus "stream #N" ableiten (Index der Quelle).
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(alle, @"stream #(\d+)");
            if (m.Success && spuren != null)
            {
                int idx;
                if (int.TryParse(m.Groups[1].Value, out idx) && idx >= 0 && idx < spuren.Count)
                {
                    Spur s = spuren[idx];
                    d.Spur = s.Bezeichnung + " (" + s.Codec + ")";
                }
            }

            if (alle.Contains("error parsing adts frame header") || alle.Contains("aac_adtstoasc"))
                d.Grund = Texte.FehlerAac;
            else if (alle.Contains("sample rate not set"))
                d.Grund = Texte.FehlerAudioParameter;
            else if (alle.Contains("no space left on device"))
                d.Grund = Texte.FehlerKeinPlatz;
            else if (alle.Contains("permission denied") || alle.Contains("read-only file system"))
                d.Grund = Texte.FehlerRechte;
            else if (alle.Contains("could not find sync byte") || alle.Contains("max resync size"))
                d.Grund = Texte.FehlerTs;
            else if (alle.Contains("moov atom not found"))
                d.Grund = Texte.FehlerUnvollstaendig;
            else if (alle.Contains("no such file or directory"))
                d.Grund = Texte.FehlerQuelleFehlt;
            else if (alle.Contains("invalid data found when processing input"))
                d.Grund = Texte.FehlerUngueltigeDaten;

            if (d.Grund == null && d.Zeilen.Count > 0) d.Grund = d.Zeilen[d.Zeilen.Count - 1];
            if (d.Grund == null) d.Grund = code != 0 ? Texte.FehlerOhneMeldung : Texte.FehlerMp4Fehlt;
            return d;
        }

        // Fehlerdiagnose in das Protokoll (Fenster und Logdatei) schreiben.
        private static void ProtokolliereFfmpegFehler(Job j, FfmpegDiagnose d, int code)
        {
            Protokoll.Schreibe(ProtokollStufe.Fehler, "Fehler bei '" + j.Name + "': " + d.Grund);
            if (!string.IsNullOrEmpty(d.Spur)) Protokoll.Schreibe(ProtokollStufe.Fehler, "  Betroffene Spur: " + d.Spur);
            Protokoll.Schreibe(ProtokollStufe.Fehler, "  Exitcode: " + CodeText(code));
            foreach (string z in d.Zeilen) Protokoll.Schreibe(ProtokollStufe.Fehler, "  ffmpeg: " + z);
        }

        // Differenz Audio-Start minus Video-Start in Millisekunden (0, wenn unbekannt/gleich).
        // mp4fpsmod setzt das Video auf 0; der Versatz wird als Audio-Delay (-d) weitergegeben,
        // damit die urspruengliche A/V-Relation erhalten bleibt.
        private int AudioVersatzMs(string datei, LaufKontext kontext)
        {
            string aus;
            if (!Probe("-v error -show_entries stream=codec_type,start_time -of compact=p=0:nk=0 " + Helfer.Q(datei), kontext, out aus))
                return 0;
            double video = 0, audio = 0;
            bool hatVideo = false, hatAudio = false;
            foreach (string roh in aus.Split('\n'))
            {
                string z = roh.Trim();
                if (z.Length == 0) continue;
                Dictionary<string, string> f = Felder(z);
                string typ = Feld(f, "codec_type");
                double t;
                if (!double.TryParse(Feld(f, "start_time"), NumberStyles.Float, CultureInfo.InvariantCulture, out t)) continue;
                if (typ == "video" && !hatVideo) { video = t; hatVideo = true; }
                else if (typ == "audio" && !hatAudio) { audio = t; hatAudio = true; }
            }
            if (!hatVideo || !hatAudio) return 0;
            int ms = (int)Math.Round((audio - video) * 1000.0);
            return Math.Abs(ms) <= 1 ? 0 : ms;
        }

        // Schreibt die Zeitstempel der ersten Videospur per mp4fpsmod auf das exakte Raster p/q
        // neu (Stream Copy; Videodaten, Audio und weitere Spuren bleiben unveraendert).
        // Das Video startet danach bei 0; der urspruengliche A/V-Versatz wird ueber -d erhalten.
        // Kein -c: die DTS-Kompression verfaelscht avg_frame_rate (mit -d auch r_frame_rate).
        // Fortschritt: stdout "Writing chunk i/N" wird auf den Bereich von..bis Prozent der
        // Gesamtbearbeitung abgebildet und ueber MeldeFortschritt an die Oberflaeche gemeldet.
        private int LaufeMp4FpsMod(Job j, string eingabe, string ausgabe, LaufKontext kontext, out string stderr,
            double von = 0, double bis = 50)
        {
            stderr = "";
            if (_mp4fpsmod == null) { stderr = Texte.Mp4FpsModFehlt; return -3; }
            ZeitBefund b = j.Befund;
            string versatz = "";
            int delay = AudioVersatzMs(eingabe, kontext);
            if (delay != 0) versatz = " -d " + delay.ToString(CultureInfo.InvariantCulture);
            string args = "-r 0:" + b.P.ToString(CultureInfo.InvariantCulture) + "/" + b.Q.ToString(CultureInfo.InvariantCulture)
                + versatz + " -o " + Helfer.Q(ausgabe) + " " + Helfer.Q(eingabe);
            ProcessStartInfo psi = new ProcessStartInfo(_mp4fpsmod, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p = kontext.Starten(psi);
            if (p == null) { stderr = "Abgebrochen - kein Prozess gestartet."; return -2; }
            try
            {
                // mp4fpsmod schreibt den Fortschritt ("Writing chunk i/N") auf STDERR, nicht auf
                // STDOUT (gemessen: stdout leer, stderr 579 Zeilen bei 12-s-Datei). Daher stderr
                // synchron zeilenweise lesen; stdout nebenher abraeumen (Deadlock-Schutz).
                Task<string> ausgabeTask = p.StandardOutput.ReadToEndAsync();
                int bisInt = (int)Math.Round(bis);
                List<string> fehlerzeilen = new List<string>();
                string line;
                while ((line = p.StandardError.ReadLine()) != null)
                {
                    if (kontext.IstAbgebrochen) { ProzessBaumBeenden(p); break; }
                    string z = line.Trim();
                    if (z.Length == 0) continue;
                    // "Writing chunk 123/14545..." -> Anteil 123/14545 (Lesephase ist der kleine
                    // Vorlauf bis 2 % des Bereichs).
                    if (z.StartsWith("Writing chunk ", StringComparison.Ordinal))
                    {
                        string rest = z.Substring(14).Trim().TrimEnd('.').Trim();
                        int slash = rest.IndexOf('/');
                        int i, n;
                        if (slash > 0
                            && int.TryParse(rest.Substring(0, slash), NumberStyles.Integer, CultureInfo.InvariantCulture, out i)
                            && int.TryParse(rest.Substring(slash + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)
                            && n > 0)
                        {
                            double anteil = 0.02 + 0.98 * Math.Min(1.0, Math.Max(0.0, (double)i / n));
                            int pz = (int)Math.Round(von + anteil * (bis - von));
                            MeldeFortschritt(j, kontext, Helfer.Klemme(pz, bisInt));
                        }
                        continue;
                    }
                    // Bekannte Statuszeilen sind keine Fehler; alles andere bleibt als Diagnose.
                    if (z == "Reading MP4 stream..." || z == "Done reading" || z == "Saving MP4 stream..."
                        || z == "Operation completed with no problem") continue;
                    fehlerzeilen.Add(z);
                }
                if (!p.HasExited && !p.WaitForExit(5000))
                {
                    ProzessBaumBeenden(p);
                    p.WaitForExit(2000);
                }
                try { ausgabeTask.Wait(1000); } catch { }
                if (p.HasExited && p.ExitCode == 0)
                {
                    MeldeFortschritt(j, kontext, bisInt);
                    stderr = "";
                    return 0;
                }
                stderr = string.Join("\n", fehlerzeilen.ToArray());
                return p.HasExited ? p.ExitCode : -1;
            }
            finally
            {
                kontext.ProzessEntfernen(p);
                p.Dispose();
            }
        }

        private int StarteFfmpeg(Job j, string temp, LaufKontext kontext, out string stderr, bool zwischenDatei = false,
            int fortschrittMax = 50)
        {
            string movflags = (IstNetzwerkpfad(j.Ziel) || zwischenDatei) ? "" : " -movflags +faststart";
            // Laengere Analyse vor dem Demuxen: TS-Quellen mit .mkv-Endung liefern die
            // AAC-Parameter (Abtastrate/Kanaele) erst nach mehreren Sekunden; mit der
            // Voreinstellung (5 s) scheitert dann der MP4-Kopf mit "sample rate not set".
            // Beschaedigte TS-Pakete werden verworfen statt den Lauf abzubrechen; Player
            // ueberspringen solche Stellen ebenfalls.
            string args = "-nostdin -hide_banner -loglevel error -stats_period 0.5 -progress pipe:1 -nostats"
                + " -analyzeduration 30M -probesize 20M -fflags +discardcorrupt"
                + " -i " + Helfer.Q(j.Quelle)
                + ExterneEingaben(j)
                + Mapping(j)
                + Metadaten(j)
                + Dispositionen(j)
                + " -c copy -map_metadata 0 -map_chapters 0" + Konvertierungen(j) + movflags + " -f mp4 -y " + Helfer.Q(temp);

            ProcessStartInfo psi = new ProcessStartInfo(_ffmpeg, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            // Prozessstart und Registrierung im Kontext: entweder ist der Prozess registriert
            // und wird beim Abbruch beendet, oder er startet nach dem Abbruch gar nicht.
            Process p = kontext.Starten(psi);
            if (p == null)
            {
                stderr = "Abgebrochen - kein Prozess gestartet.";
                return -2;
            }

            // Groesse der Quelle als zweiter, unabhaengiger Fortschrittswert: am Ende des Remux
            // schreibt ffmpeg noch gepufferte Daten, waehrend out_time bereits am Ende steht.
            long quellGroesse = 0;
            try { quellGroesse = new FileInfo(j.Quelle).Length; } catch { }

            // Inaktivitaetswaechter: beendet nur den eigenen Prozess, wenn seit dem Limit keine
            // Fortschrittszeile mehr kam. Legitime lange Laeufe melden weiter Fortschritt.
            long letzteAktivitaet = DateTime.UtcNow.Ticks;
            int haengt = 0;
            System.Threading.Timer waechter = new System.Threading.Timer(delegate
            {
                try
                {
                    long ms = (DateTime.UtcNow.Ticks - Interlocked.Read(ref letzteAktivitaet)) / TimeSpan.TicksPerMillisecond;
                    if (!p.HasExited && ms > RemuxInaktivitaetMs)
                    {
                        Interlocked.Exchange(ref haengt, 1);
                        ProzessBaumBeenden(p);
                    }
                }
                catch { }
            }, null, 5000, 5000);

            try
            {
                Task<string> fehlerTask = p.StandardError.ReadToEndAsync();
                string line;
                double anteilZeit = 0, anteilGroesse = 0;
                long letzterTotalSize = 0;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    Interlocked.Exchange(ref letzteAktivitaet, DateTime.UtcNow.Ticks);
                    if (kontext.IstAbgebrochen) { ProzessBaumBeenden(p); break; }
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    double wert;
                    if (!double.TryParse(line.Substring(eq + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out wert)) continue;
                    if (line.StartsWith("out_time_"))
                    {
                        if (j.Dauer > 0.1) anteilZeit = wert / (j.Dauer * 1000000.0);
                    }
                    else if (line.StartsWith("total_size="))
                    {
                        // Tatsaechlich geschriebene Bytes (ffmpeg -progress) fuer die Durchsatzmessung.
                        long geschrieben = (long)wert;
                        if (geschrieben > letzterTotalSize)
                        {
                            Interlocked.Add(ref _messBytes, geschrieben - letzterTotalSize);
                            letzterTotalSize = geschrieben;
                        }
                        if (quellGroesse > 0) anteilGroesse = wert / quellGroesse;
                    }
                    else continue;

                    double anteil = Math.Min(1.0, Math.Max(anteilZeit, anteilGroesse));
                    MeldeFortschritt(j, kontext, Helfer.Klemme((int)Math.Round(anteil * fortschrittMax), fortschrittMax));
                }
                // Prozessende und stderr-Auswertung auch bei blockierten Kanaelen begrenzen.
                if (!p.WaitForExit(5000))
                {
                    ProzessBaumBeenden(p);
                    Interlocked.Exchange(ref haengt, 1);
                }
                string err;
                try
                {
                    if (!fehlerTask.Wait(2000))
                    {
                        ProzessBaumBeenden(p);
                        Interlocked.Exchange(ref haengt, 1);
                        err = "";
                    }
                    else err = fehlerTask.Result;
                }
                catch { err = ""; }
                if (haengt != 0)
                {
                    stderr = (err ?? "") + Environment.NewLine + "Keine Fortschrittsmeldung seit "
                        + (RemuxInaktivitaetMs / 1000) + " s - Prozess beendet.";
                    return -1;
                }
                stderr = err;
                return p.ExitCode;
            }
            finally
            {
                try { waechter.Dispose(); } catch { }
                kontext.ProzessEntfernen(p);
                p.Dispose();
            }
        }

        // Zentrale ffprobe-Abfrage: Exitcode und stdout; stderr nur fuer die Fehlerdiagnose.
        private bool Probe(string args, out string stdout)
        {
            string stderr;
            return Probe(args, null, out stdout, out stderr);
        }

        private bool Probe(string args, out string stdout, out string stderr)
        {
            return Probe(args, null, out stdout, out stderr);
        }

        // Mit Lauf-Kontext: Prozessstart nur im gueltigen Lauf.
        private bool Probe(string args, LaufKontext kontext, out string stdout)
        {
            string stderr;
            return Probe(args, kontext, out stdout, out stderr);
        }

        private bool Probe(string args, LaufKontext kontext, out string stdout, out string stderr)
        {
            return Helfer.Run(_ffprobe, "-v error " + args, out stdout, out stderr, kontext) == 0;
        }

        // ------------------------------------------------------------ Spuren

        // MP4-Kompatibilitaet einer Spur (nur Stream Copy, keine Neukodierung).
        // ignorierbar: technischer Zusatzstrom ohne Wiedergabeinhalt, blockiert die Konvertierung nicht.
        private static bool IstKompatibel(string typ, string codec, bool attachedPic, bool forced, out string grund, out bool ignorierbar)
        {
            grund = null;
            ignorierbar = false;
            if (typ == "video")
            {
                if (attachedPic)
                {
                    grund = Texte.GrundCover;
                    return false;
                }
                string[] ok = new string[] { "h264", "hevc", "mpeg4", "av1", "vp9" };
                if (Array.IndexOf(ok, codec) >= 0) return true;
                grund = Texte.VideoPasstNicht(codec);
                return false;
            }
            if (typ == "audio")
            {
                string[] ok = new string[] { "aac", "ac3", "eac3", "mp3", "alac", "opus", "flac", "dts" };
                if (Array.IndexOf(ok, codec) >= 0) return true;
                grund = Texte.GrundTonCodec(codec);
                return false;
            }
            if (typ == "subtitle")
            {
                string[] ok = new string[] { "mov_text", "tx3g" };
                if (Array.IndexOf(ok, codec) >= 0) return true;
                // Erzwungene Textuntertitel werden nach mov_text konvertiert (Inhalt und Zeiten
                // bleiben erhalten); alle anderen Untertitel bleiben ein Hinweis.
                string[] text = new string[] { "subrip", "srt", "ass", "ssa", "webvtt", "mov_text" };
                if (forced && Array.IndexOf(text, codec) >= 0)
                {
                    grund = Texte.GrundForcedKonvertiert(codec);
                    return true;
                }
                grund = Texte.GrundUtCodec(codec);
                return false;
            }
            if (typ == "attachment")
            {
                grund = Texte.GrundAnhang;
                return false;
            }
            // Datenstroeme (timed_id3, SCTE-35 ...) tragen keinen Wiedergabeinhalt und blockieren nicht.
            grund = Texte.GrundDatenstrom(codec);
            ignorierbar = true;
            return false;
        }

        // Zeitlimit der kombinierten Analyseabfrage (Netzwerk/Dateisystem). Messwert an der
        // konkreten NAS-Datei: 60,7 s fuer eine kombinierte Abfrage; 180 s = Sicherheitsreserve fuer
        // langsame Antworten. Nicht global fuer andere Tools/Aufrufe erhoeht.
        private static readonly int AnalyseZeitlimitMs = ErmittleAnalyseZeitlimit();
        private static int ErmittleAnalyseZeitlimit()
        {
            int ms;
            string test = Environment.GetEnvironmentVariable("MKV2MP4_ANALYSE_TIMEOUT_MS");
            if (!string.IsNullOrEmpty(test) && int.TryParse(test, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out ms) && ms >= 100) return ms;
            return 180000;
        }

        // Rohdaten einer ffprobe-Analyse (kombinierte Abfrage: Spuren, Format, Kapitel, PTS-Stichprobe).
        private sealed class AnalyseRoh
        {
            public List<Spur> Spuren;
            public int Kapitel;
            public double Dauer;
            public int GesamtPakete;
            public readonly Dictionary<int, List<long>> PaketPts = new Dictionary<int, List<long>>();
        }

        // Kombinierte Analyse in EINEM ffprobe-Prozess (spart bei langsamen Netzwerkfreigaben
        // mehrere Prozessstarts und wiederholtes Lesen des Dateianfangs).
        private AnalyseRoh AnalysiereVoll(string datei, out string fehler)
        {
            fehler = null;
            string stdout, stderr;
            string frage = "-show_entries stream=index,codec_type,codec_name,width,height,r_frame_rate,avg_frame_rate,time_base,"
                + "channels,channel_layout,bit_rate,duration"
                + ":stream_tags=language,title,handler_name"
                + ":stream_disposition=default,attached_pic,forced"
                + ":format=duration:chapter=id:packet=stream_index,pts"
                + " -read_intervals " + Helfer.Q("%+#600")
                + " -of compact=p=0:nk=0 " + Helfer.Q(datei);
            Stopwatch uhr = Stopwatch.StartNew();
            int code;
            try
            {
                code = Helfer.Run(_ffprobe, "-v error " + frage, AnalyseZeitlimitMs, out stdout, out stderr);
            }
            catch (Exception ex)
            {
                stdout = ""; stderr = ex.Message; code = -2;
            }
            uhr.Stop();
            DndDiagnose.Schreibe("ffprobe Analyse: " + datei + ": Exit=" + code + ", DauerMs=" + uhr.ElapsedMilliseconds
                + ", StdoutLen=" + (stdout ?? "").Length + ", Stderr=" + ErsteZeile(stderr));
            if (code != 0)
            {
                fehler = AnalysiereFehlertext(datei, code, stderr, AnalyseZeitlimitMs);
                Protokoll.Schreibe(ProtokollStufe.Fehler, fehler);
                return null;
            }

            AnalyseRoh roh = new AnalyseRoh();
            List<Spur> spuren = new List<Spur>();
            Dictionary<string, int> zaehler = new Dictionary<string, int>();
            Dictionary<int, List<long>> pakete = roh.PaketPts;
            foreach (string rohZeile in (stdout ?? "").Split('\n'))
            {
                string zeile = rohZeile.Trim();
                if (zeile.Length == 0) continue;

                // Paketzeilen der PTS-Stichprobe: stream_index=<n>|pts=<wert>
                if (zeile.StartsWith("stream_index=", StringComparison.Ordinal))
                {
                    // Jedes gelesene Paket zaehlt fuer das 600er-Limit, auch wenn sein PTS fehlt
                    // oder ungueltig ist (z. B. "pts=N/A"): sonst wirkt die Stichprobe groesser.
                    roh.GesamtPakete++;
                    Dictionary<string, string> pf = Felder(zeile);
                    int si; long pts;
                    if (int.TryParse(Feld(pf, "stream_index"), NumberStyles.Integer, CultureInfo.InvariantCulture, out si)
                        && long.TryParse(Feld(pf, "pts"), NumberStyles.Integer, CultureInfo.InvariantCulture, out pts))
                    {
                        List<long> liste;
                        if (!pakete.TryGetValue(si, out liste)) { liste = new List<long>(); pakete[si] = liste; }
                        liste.Add(pts);
                    }
                    continue;
                }
                // Kapitelzeilen: id=<n>
                if (zeile.StartsWith("id=", StringComparison.Ordinal)) { roh.Kapitel++; continue; }
                // Formatzeile: duration=<sekunden> (ohne Streamindex)
                if (zeile.StartsWith("duration=", StringComparison.Ordinal))
                {
                    double.TryParse(zeile.Substring("duration=".Length), NumberStyles.Float, CultureInfo.InvariantCulture, out roh.Dauer);
                    continue;
                }
                if (zeile.IndexOf("index=", StringComparison.Ordinal) < 0) continue;
                Dictionary<string, string> felder = Felder(zeile);

                string typ = Feld(felder, "codec_type") ?? "data";
                string codec = Feld(felder, "codec_name") ?? "-";
                int nr;
                zaehler.TryGetValue(typ, out nr);
                zaehler[typ] = nr + 1;

                bool attached = Feld(felder, "disposition:attached_pic") == "1";
                bool standard = Feld(felder, "disposition:default") == "1";
                bool forced = Feld(felder, "disposition:forced") == "1";
                int dateiIndex;
                int.TryParse(Feld(felder, "index"), out dateiIndex);
                string grund;
                Spur s = new Spur();
                s.Typ = typ;
                s.TypNr = nr;
                s.Codec = codec;
                s.DateiIndex = dateiIndex;
                s.Angehaengt = attached;
                s.RFrameRate = Feld(felder, "r_frame_rate");
                s.AvgFrameRate = Feld(felder, "avg_frame_rate");
                s.TimeBase = Feld(felder, "time_base");
                s.Dauer = Zahl(Feld(felder, "duration"));
                s.SpracheCode = Feld(felder, "tag:language");
                s.Titel = SpurTitel(felder);
                s.Standard = standard;
                s.Forced = forced;
                s.ForcedVerdacht = !forced && typ == "subtitle" && !string.IsNullOrEmpty(s.Titel)
                    && (s.Titel.IndexOf("forced", StringComparison.OrdinalIgnoreCase) >= 0
                        || s.Titel.IndexOf("erzwungen", StringComparison.OrdinalIgnoreCase) >= 0);
                bool ignorierbar;
                s.Kompatibel = IstKompatibel(typ, codec, attached, forced, out grund, out ignorierbar);
                s.Konvertieren = typ == "subtitle" && forced && s.Kompatibel
                    && !string.Equals(codec, "mov_text", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(codec, "tx3g", StringComparison.OrdinalIgnoreCase);
                s.Ignorierbar = ignorierbar;
                s.Grund = grund;
                s.Ausgewaehlt = s.Kompatibel;
                s.Bezeichnung = Bezeichnung(typ, nr, s.Titel);
                if (forced && typ == "subtitle") s.Bezeichnung += " (forced)";
                else if (s.ForcedVerdacht) s.Bezeichnung += " (forced?)";
                // Bildbasierte Untertitel: einzelne Forced-Einblendungen sind ohne Vollanalyse
                // nicht abschliessend pruefbar - ausdruecklich kennzeichnen.
                if (typ == "subtitle" && !s.Kompatibel && IstBildUntertitel(codec))
                    s.Grund = (s.Grund ?? "") + Texte.GrundBildForcedUnsicher;
                s.Details = Details(typ, felder);
                spuren.Add(s);
            }
            roh.Spuren = spuren;

            // Lesbar ist eine Datei mit mindestens einer Hauptvideospur - auch wenn deren Codec
            // nicht MP4-faehig ist; solche Dateien bleiben sichtbar und werden nicht konvertiert.
            bool hatVideo = false;
            foreach (Spur s in spuren) if (s.Typ == "video" && !s.Angehaengt) { hatVideo = true; break; }
            if (!hatVideo)
            {
                fehler = Texte.AnalyseKeinVideo(datei);
                Protokoll.Schreibe(ProtokollStufe.Fehler, fehler);
                return null;
            }
            return roh;
        }

        // Ordnet eine ffprobe-Fehlermeldung nachweisbar einer verstaendlichen Kategorie zu.
        // "Beschaedigt" nur bei eindeutigen Container-/Datenfehlern, nie bei unbekannten Fehlern.
        private static string AnalysiereFehlertext(string datei, int code, string stderr, int zeitlimitMs)
        {
            string grund = ErsteZeile(stderr);
            if (code == -1 && stderr != null && stderr.StartsWith("Zeitlimit", StringComparison.OrdinalIgnoreCase))
                return Texte.AnalyseZeitlimit(datei, zeitlimitMs);
            string text = (stderr ?? "").ToLowerInvariant();
            string[] nichtErreichbar = new string[] {
                "no such file or directory", "permission denied", "network is unreachable",
                "host is unreachable", "connection refused", "connection timed out",
                "input/output error", "too many levels of symbolic links", "bad file descriptor"
            };
            foreach (string m in nichtErreichbar)
                if (text.IndexOf(m, StringComparison.Ordinal) >= 0)
                    return Texte.AnalyseNichtErreichbar(datei, grund);
            string[] besch = new string[] {
                "invalid data found when processing input", "ebml header parsing failed",
                "invalid ebml", "moov atom not found", "truncating packet"
            };
            foreach (string m in besch)
                if (text.IndexOf(m, StringComparison.Ordinal) >= 0)
                    return Texte.AnalyseBeschaedigt(datei, grund);
            return Texte.AnalyseTechnischerFehler(datei, code, grund);
        }

        // Alte Signatur fuer Dateiinformationen: liefert nur die Spuren.
        private List<Spur> Analysiere(string datei, out string fehler, out int kapitel, out double containerDauer)
        {
            AnalyseRoh roh = AnalysiereVoll(datei, out fehler);
            if (roh == null) { kapitel = 0; containerDauer = 0; return null; }
            kapitel = roh.Kapitel;
            containerDauer = roh.Dauer;
            return roh.Spuren;
        }

        // Prueft, ob die Videospur den "23,9-Hz-Bug" hat: Inhalt mit einer Standardrate
        // (avg_frame_rate, z. B. 23,976 fps), aber Paket-Zeitstempel in einem groeberen Raster.
        // Nutzt die Rohdaten der kombinierten Analyse. Reicht die Video-Stichprobe nicht (weil die
        // 600 Pakete der kombinierten Abfrage ueber mehrere Spuren verteilt sind oder am Dateianfang
        // zu wenige Video-Pakete liegen), wird gezielt NUR die Videospur nachbefragt.
        // Rueckgabe: Geprueft=false bedeutet nicht abschliessend pruefbar (nie "OK").
        // PruefCode unterscheidet die technischen Gruende dafuer im Protokoll.
        private ZeitBefund ErmittleZeitBefund(string datei, List<Spur> spuren, AnalyseRoh roh)
        {
            ZeitBefund offen = new ZeitBefund();
            offen.Geprueft = false;
            offen.Betroffen = false;
            offen.PruefCode = "interner_fehler";
            if (spuren == null || roh == null) return offen;
            int anzahlVideo = 0;
            Spur video = null;
            foreach (Spur s in spuren)
            {
                if (s.Typ == "video" && s.Kompatibel && !s.Angehaengt)
                {
                    anzahlVideo++;
                    if (video == null) video = s;
                }
            }
            // Nur Dateien mit genau einer Hauptvideospur: Die Korrektur schreibt die Zeitstempel
            // dieser Spur neu; weitere Videospuren bleiben unangetastet.
            if (anzahlVideo != 1 || video == null)
            {
                offen.PruefCode = anzahlVideo == 0 ? "keine_kompatible_hauptvideospur" : "mehrere_hauptvideospuren";
                return offen;
            }

            double avg = BruchRate(video.AvgFrameRate);
            if (avg <= 0) avg = BruchRate(video.RFrameRate);
            if (avg <= 0) { offen.PruefCode = "metadaten_rundenrate_fehlt"; return offen; }

            long tbNum, tbDen;
            if (!Bruch(video.TimeBase, out tbNum, out tbDen) || tbNum <= 0 || tbDen <= 0)
            { offen.PruefCode = "metadaten_timebase_fehlt"; return offen; }

            List<long> pts;
            if (!roh.PaketPts.TryGetValue(video.DateiIndex, out pts) || pts == null) pts = new List<long>();
            else pts = new List<long>(pts);

            // Die kombinierte Abfrage las hoechstens 600 Pakete ueber ALLE Spuren (alle gelesenen
            // Pakete zaehlen, auch wenn einzelne kein gueltiges PTS haben). Wurde das Limit
            // erreicht und sind davon < 600 Video-Pakete enthalten, ist die Video-Stichprobe
            // unvollstaendig. Ebenso bei insgesamt < 24 Video-PTS.
            bool unvollstaendig = (roh.GesamtPakete >= 600 && pts.Count < 600) || pts.Count < 24;
            if (unvollstaendig)
            {
                string rohPts = "", rohErr = "";
                int exit = -2;
                Stopwatch uhr = Stopwatch.StartNew();
                try
                {
                    exit = Helfer.Run(_ffprobe, "-v error -select_streams " + video.DateiIndex
                        + " -read_intervals \"%+#600\" -show_entries packet=pts -of csv=p=0 "
                        + Helfer.Q(datei), AnalyseZeitlimitMs, out rohPts, out rohErr);
                }
                catch (Exception ex) { rohErr = ex.Message; exit = -2; }
                uhr.Stop();
                DndDiagnose.Schreibe("PTS-Nachanalyse Videospur " + video.DateiIndex + ": Exit=" + exit
                    + ", DauerMs=" + uhr.ElapsedMilliseconds + ", Stderr=" + ErsteZeile(rohErr));
                if (exit != 0)
                {
                    offen.PruefCode = (exit == -1 && (rohErr ?? "").StartsWith("Zeitlimit", StringComparison.OrdinalIgnoreCase))
                        ? "nachanalyse_zeitlimit" : "nachanalyse_fehler";
                    return offen;
                }
                List<long> gezielt = new List<long>();
                foreach (string rohZeile in (rohPts ?? "").Split('\n'))
                {
                    string w = rohZeile.Trim().TrimEnd(',').Trim();
                    long v;
                    if (w.Length > 0 && long.TryParse(w, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                        gezielt.Add(v);
                }
                pts = gezielt;
            }
            if (pts.Count < 24) { offen.PruefCode = "zu_wenige_video_pts"; return offen; }

            pts.Sort();
            List<long> abstaende = new List<long>();
            for (int i = 1; i < pts.Count; i++)
                if (pts[i] > pts[i - 1]) abstaende.Add(pts[i] - pts[i - 1]);
            if (abstaende.Count < 20) { offen.PruefCode = "zu_wenige_video_pts"; return offen; }

            // Feinraster: kleinster Abstand, der mindestens 10 % der Stichprobe ausmacht
            // (einzelne Ausreisser duerfen das Raster nicht bestimmen).
            Dictionary<long, int> haeufig = new Dictionary<long, int>();
            foreach (long d in abstaende)
            {
                int n;
                haeufig.TryGetValue(d, out n);
                haeufig[d] = n + 1;
            }
            List<long> werte = new List<long>(haeufig.Keys);
            werte.Sort();
            int mindest = Math.Max(2, abstaende.Count / 10);
            long raster = 0;
            foreach (long w in werte)
                if (haeufig[w] >= mindest) { raster = w; break; }
            if (raster <= 0)
            {
                offen.PruefCode = "kein_eindeutiges_raster"; offen.AvgFps = avg; return offen;
            }

            double rasterFps = (double)tbDen / ((double)raster * tbNum);
            if (rasterFps < avg * 1.05)
            {
                // Kein groeberes Raster als der Inhalt: ausreichend geprueft, kein Bug.
                ZeitBefund ohne = new ZeitBefund(); ohne.Geprueft = true; ohne.AvgFps = avg;
                ohne.PruefCode = "geprueft_ok"; return ohne;
            }
            int[] ziel = StandardRate(avg);
            if (ziel == null)
            {
                // Inhalt hat keine uebliche Bildrate (Regel nicht anwendbar), Stichprobe war komplett.
                ZeitBefund ohne = new ZeitBefund(); ohne.Geprueft = true; ohne.AvgFps = avg;
                ohne.PruefCode = "geprueft_ok"; return ohne;
            }

            // Alle Abstaende muessen (bis auf Rundung, z. B. Millisekunden bei MKV) ganzzahlige
            // Vielfache des Feinrasters sein.
            int passend = 0;
            foreach (long d in abstaende)
            {
                double k = (double)d / raster;
                if (Math.Abs(k - Math.Round(k)) <= 0.15) passend++;
            }
            if (passend < abstaende.Count * 0.98)
            {
                offen.PruefCode = "muster_nicht_eindeutig"; offen.AvgFps = avg; return offen;
            }

            ZeitBefund b = new ZeitBefund();
            b.Geprueft = true;
            b.Betroffen = true;
            b.PruefCode = "betroffen";
            b.P = ziel[0];
            b.Q = ziel[1];
            b.AvgFps = avg;
            b.RasterFps = rasterFps;
            return b;
        }

        // Liest einen Bruch "p/q" oder eine Dezimalzahl als Rate.
        private static double BruchRate(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int slash = text.IndexOf('/');
            if (slash > 0)
            {
                double z, n;
                if (double.TryParse(text.Substring(0, slash), NumberStyles.Float, CultureInfo.InvariantCulture, out z)
                    && double.TryParse(text.Substring(slash + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out n)
                    && n > 0) return z / n;
                return 0;
            }
            double d;
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
            return d;
        }

        private static bool Bruch(string text, out long num, out long den)
        {
            num = 0; den = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string[] teile = text.Split('/');
            if (teile.Length != 2) return false;
            return long.TryParse(teile[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out num)
                && long.TryParse(teile[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out den);
        }

        // Uebliche Bildraten (Zaehler/Nenner). Gewaehlt wird die naechstgelegene Rate innerhalb
        // 1 % (Messfehler durch Millisekunden-Rundung bei MKV); die Naehe trennt 23,976 von
        // 24,000 und 29,97 von 30,00 (Abstand jeweils 0,1 %), wenn die Datei lang genug ist.
        private static int[] StandardRate(double avg)
        {
            int[][] raten = new int[][]
            {
                new int[] { 24000, 1001 }, new int[] { 24, 1 }, new int[] { 25, 1 },
                new int[] { 30000, 1001 }, new int[] { 30, 1 }, new int[] { 50, 1 },
                new int[] { 60000, 1001 }, new int[] { 60, 1 }
            };
            int[] beste = null;
            double besteAbw = 0.01;
            foreach (int[] r in raten)
            {
                double soll = (double)r[0] / r[1];
                double abw = Math.Abs(avg - soll) / soll;
                if (abw <= besteAbw) { besteAbw = abw; beste = r; }
            }
            return beste;
        }

        private static string Feld(Dictionary<string, string> d, string name)
        {
            string v;
            return d.TryGetValue(name, out v) ? v : null;
        }

        private static double Zahl(string wert)
        {
            double d;
            if (string.IsNullOrEmpty(wert)) return 0;
            double.TryParse(wert, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
            return d;
        }

        // Benutzer-Spurbezeichnung: title, sonst eine nicht-generische MP4-handler_name.
        private static string HandlerName(Dictionary<string, string> f)
        {
            string h = Feld(f, "tag:handler_name");
            if (string.IsNullOrEmpty(h)) h = Feld(f, "tag:HANDLER_NAME");
            return h;
        }

        private static string SpurTitel(Dictionary<string, string> f)
        {
            string t = Feld(f, "tag:title");
            if (!string.IsNullOrEmpty(t)) return t;
            string h = HandlerName(f);
            if (!string.IsNullOrEmpty(h) && !Helfer.IstAllgemeineSpurbezeichnung(h)) return h;
            return null;
        }

        // Liest die Audiospuren einer zusaetzlichen Datei (jeder lesbare Container).
        // Das Format wird ueber ffprobe bestimmt, nicht ueber die Dateiendung.
        internal static List<Spur> AnalysiereAudioDatei(string ffprobe, string datei, out string fehler,
            CancellationToken token = default(CancellationToken))
        {
            fehler = null;
            string stdout, stderr;
            string args = "-v error -show_entries stream=index,codec_type,codec_name,channels,channel_layout,sample_rate,bit_rate,duration"
                + ":stream_tags=language,title,handler_name:stream_disposition=default,forced"
                + ":format=duration -of compact=p=0:nk=0 " + Helfer.Q(datei);
            if (Helfer.Run(ffprobe, args, 60000, out stdout, out stderr, null, token) != 0)
            {
                string grund = ErsteZeile(stderr);
                fehler = Texte.AudioAnalyseFehler(datei, grund);
                return null;
            }

            List<Dictionary<string, string>> zeilen = new List<Dictionary<string, string>>();
            double container = 0;
            foreach (string roh in stdout.Split('\n'))
            {
                string zeile = roh.Trim();
                if (zeile.Length == 0) continue;
                Dictionary<string, string> f = Felder(zeile);
                if (!f.ContainsKey("index"))
                {
                    string wert;
                    if (f.TryGetValue("duration", out wert)) container = Zahl(wert);
                    continue;
                }
                zeilen.Add(f);
            }

            List<Spur> spuren = new List<Spur>();
            int nr = 0;
            foreach (Dictionary<string, string> f in zeilen)
            {
                string typ;
                f.TryGetValue("codec_type", out typ);
                if (!string.Equals(typ, "audio", StringComparison.OrdinalIgnoreCase)) continue;

                int index;
                int.TryParse(Feld(f, "index"), out index);
                string codec = Feld(f, "codec_name") ?? "-";
                bool standard = Feld(f, "disposition:default") == "1";
                string grund;
                bool ignorierbar;
                Spur s = new Spur();
                s.Typ = "audio";
                s.TypNr = nr;
                s.Datei = datei;
                s.DateiIndex = index;
                s.Codec = codec;
                s.SpracheCode = Feld(f, "tag:language");
                s.Titel = SpurTitel(f);
                s.Standard = standard;
                s.Dauer = Zahl(Feld(f, "duration"));
                if (s.Dauer <= 0) s.Dauer = container;
                s.Kompatibel = IstKompatibel("audio", codec, false, false, out grund, out ignorierbar);
                s.Grund = grund;
                s.Ausgewaehlt = s.Kompatibel;
                s.Details = Details("audio", f);
                string bez = Texte.SpurName("audio", nr + 1);
                if (!string.IsNullOrEmpty(s.Titel)) bez += " (" + s.Titel + ")";
                s.Bezeichnung = bez + " [" + Texte.Extern + ": " + Path.GetFileName(datei) + "]";
                try
                {
                    FileInfo fi = new FileInfo(datei);
                    s.ExternGroesse = fi.Length;
                    s.ExternMtime = fi.LastWriteTimeUtc;
                }
                catch { }
                spuren.Add(s);
                nr++;
            }
            if (spuren.Count == 0)
            {
                fehler = Texte.AudioKeineSpur(datei);
                return null;
            }
            return spuren;
        }
        private static string Details(string typ, Dictionary<string, string> f)
        {
            if (typ == "video")
            {
                string w = Feld(f, "width"), h = Feld(f, "height"), r = Feld(f, "r_frame_rate");
                string s = "";
                if (!string.IsNullOrEmpty(w) && w != "0" && !string.IsNullOrEmpty(h) && h != "0")
                    s = w + "×" + h;
                double fps = 0;
                if (!string.IsNullOrEmpty(r))
                {
                    string[] t = r.Split('/');
                    double a, b;
                    if (t.Length == 2
                        && double.TryParse(t[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a)
                        && double.TryParse(t[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b)
                        && b > 0)
                        fps = a / b;
                }
                if (fps > 0) s += (s.Length > 0 ? ", " : "") + fps.ToString("0.##", CultureInfo.InvariantCulture) + " fps";
                long vbits;
                if (long.TryParse(Feld(f, "bit_rate"), out vbits) && vbits > 0)
                    s += (s.Length > 0 ? ", " : "") + (vbits / 1000) + " kbit/s";
                return s;
            }
            if (typ == "audio")
            {
                List<string> teile = new List<string>();
                string lay = Feld(f, "channel_layout"), ch = Feld(f, "channels"), br = Feld(f, "bit_rate");
                if (!string.IsNullOrEmpty(lay)) teile.Add(lay);
                else if (!string.IsNullOrEmpty(ch)) teile.Add(Texte.Kanaele(ch));
                long bits;
                if (!string.IsNullOrEmpty(br) && long.TryParse(br, out bits) && bits > 0)
                    teile.Add((bits / 1000) + " kbit/s");
                return string.Join(", ", teile.ToArray());
            }
            return "";
        }

        // Bildbasierte Untertitelformate (MP4 kann sie nicht aufnehmen).
        private static bool IstBildUntertitel(string codec)
        {
            if (string.IsNullOrEmpty(codec)) return false;
            string c = codec.ToLowerInvariant();
            return c == "pgs" || c == "hdmv_pgs_subtitle" || c == "dvd_subtitle" || c == "dvdsub"
                || c == "dvbsub" || c == "dvb_subtitle" || c == "xsub" || c == "dvb_teletext";
        }

        private static string Bezeichnung(string typ, int nr, string titel)
        {
            string s = Texte.SpurName(typ, nr + 1);
            if (!string.IsNullOrEmpty(titel)) s += " (" + titel + ")";
            return s;
        }

        // Mapping fuer ffmpeg: nur die ausgewaehlten Spuren. Spuren der Videodatei ueber
        // 0:<typ>:<nr>, Spuren zusaetzlicher Dateien ueber <eingabe>:<streamindex>.
        private static string Mapping(Job j)
        {
            StringBuilder b = new StringBuilder();
            int eingabe = 1;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                if (s.Extern)
                {
                    b.Append(" -map " + eingabe + ":" + s.DateiIndex);
                    eingabe++;
                }
                else b.Append(" -map 0:" + TypKurz(s.Typ) + ":" + s.TypNr);
            }
            return b.ToString();
        }

        // Zusaetzliche Eingabedateien: je ausgewaehlter externer Tonspur eine eigene Eingabe,
        // damit jeder Spur ihr eigener Zeitversatz (-itsoffset) zugeordnet bleibt.
        private static string ExterneEingaben(Job j)
        {
            StringBuilder b = new StringBuilder();
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt || !s.Extern) continue;
                if (s.VersatzMs != 0)
                    b.Append(" -itsoffset " + ((double)s.VersatzMs / 1000.0).ToString("0.###", CultureInfo.InvariantCulture));
                b.Append(" -analyzeduration 30M -probesize 20M -fflags +discardcorrupt -i " + Helfer.Q(s.Datei));
            }
            return b.ToString();
        }

        // Sprach-, Bezeichnungs- und Titelangaben der Ausgabespuren setzen. MP4 speichert
        // Spurbezeichnungen als handler_name (nicht als title).
        private static string Metadaten(Job j)
        {
            StringBuilder b = new StringBuilder();
            int index = 0;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                if (!string.IsNullOrEmpty(s.SpracheCode) && s.SpracheCode != "und")
                    b.Append(" -metadata:s:" + index + " " + Helfer.Q("language=" + s.SpracheCode));
                if (!string.IsNullOrEmpty(s.Titel))
                    b.Append(" -metadata:s:" + index + " " + Helfer.Q("handler_name=" + s.Titel));
                index++;
            }
            return b.ToString();
        }

        private static string TypKurz(string typ)
        {
            if (typ == "video") return "v";
            if (typ == "audio") return "a";
            if (typ == "subtitle") return "s";
            return typ;
        }

        // Erzwungene Textuntertitel: gezielte Konvertierung nach mov_text (nur die betroffenen
        // Ausgabespuren; Video und Ton bleiben unangetastet).
        private static string Konvertierungen(Job j)
        {
            StringBuilder b = new StringBuilder();
            int index = 0;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                if (s.Typ != "subtitle") continue;
                if (s.Konvertieren) b.Append(" -c:s:" + index + " mov_text");
                index++;
            }
            return b.ToString();
        }

        // Standardspur-Kennzeichnung der Quelle auf die Ausgabespuren uebertragen.
        private static string Dispositionen(Job j)
        {
            StringBuilder b = new StringBuilder();
            Dictionary<string, int> nr = new Dictionary<string, int>();
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                int i;
                nr.TryGetValue(s.Typ, out i);
                nr[s.Typ] = i + 1;
                // Hinweis AUD3-006: Der MOV/MP4-Muxer (FFmpeg 9.1) setzt die erste mov_text-Spur
                // zusaetzlich auf default=1 - unabhaengig von -disposition und -default_mode
                // (auch mit "0" / infer_no_subs praktisch belegt). Die Quellkennzeichnung wird
                // hier korrekt uebergeben; eine Aenderung waere Container-Manipulation.
                string disp;
                if (s.Standard && s.Forced) disp = "default+forced";
                else if (s.Forced) disp = "forced";
                else if (s.Standard) disp = "default";
                else disp = "0";
                b.Append(" -disposition:" + TypKurz(s.Typ) + ":" + i + " " + disp);
            }
            return b.ToString();
        }


        // Gemeinsame Dauer-Abfrage per ffprobe (Format- oder Spurdauer).
        private bool DauerPerProbe(string probeArgs, LaufKontext kontext, out double dauer)
        {
            dauer = 0;
            string stdout;
            if (!Probe(probeArgs, kontext, out stdout))
                return false;
            string wert;
            if (Helfer.Werte(stdout).TryGetValue("duration", out wert))
                double.TryParse(wert, NumberStyles.Float, CultureInfo.InvariantCulture, out dauer);
            return dauer > 0;
        }

        private bool DauerErmitteln(string datei, LaufKontext kontext, out double dauer)
        {
            return DauerPerProbe("-show_entries format=duration -of default=nw=1 " + Helfer.Q(datei),
                kontext, out dauer);
        }

        // Zerlegt eine compact-Zeile (p=0:nk=0) in ihre Schluessel/Werte.
        private static Dictionary<string, string> Felder(string zeile)
        {
            Dictionary<string, string> felder = new Dictionary<string, string>();
            foreach (string teil in zeile.Split('|'))
            {
                int gleich = teil.IndexOf('=');
                if (gleich <= 0) continue;
                felder[teil.Substring(0, gleich)] = teil.Substring(gleich + 1);
            }
            return felder;
        }
        // Eine Abfrage je Datei: Spuren (Index, Typ, Codec, Dauer) und Containerdauer.
        private sealed class SpurInfo
        {
            public int Index;
            public string Typ;
            public string Codec;
            public double Dauer;
        }

        private bool DateiInfo(string datei, LaufKontext kontext, out List<SpurInfo> spuren, out double dauer)
        {
            spuren = new List<SpurInfo>();
            dauer = 0;
            string stdout;
            if (!Probe("-show_entries stream=index,codec_type,codec_name,duration:format=duration -of compact=p=0:nk=0 " + Helfer.Q(datei), kontext, out stdout))
                return false;
            foreach (string roh in stdout.Split('\n'))
            {
                string zeile = roh.Trim();
                if (zeile.Length == 0) continue;
                Dictionary<string, string> felder = Felder(zeile);
                string wert;
                if (!felder.TryGetValue("index", out wert))
                {
                    if (felder.TryGetValue("duration", out wert))
                        double.TryParse(wert, NumberStyles.Float, CultureInfo.InvariantCulture, out dauer);
                    continue;
                }
                SpurInfo si = new SpurInfo();
                if (!int.TryParse(wert, out si.Index)) continue;
                felder.TryGetValue("codec_type", out si.Typ);
                felder.TryGetValue("codec_name", out si.Codec);
                if (felder.TryGetValue("duration", out wert))
                    double.TryParse(wert, NumberStyles.Float, CultureInfo.InvariantCulture, out si.Dauer);
                spuren.Add(si);
            }
            spuren.Sort(delegate (SpurInfo a, SpurInfo b) { return a.Index.CompareTo(b.Index); });
            return spuren.Count > 0;
        }

        // Streamindizes eines Typs in Dateireihenfolge; Position = TypNr.
        private static List<int> Indizes(List<SpurInfo> spuren, string typ)
        {
            List<int> liste = new List<int>();
            foreach (SpurInfo si in spuren)
                if (si.Typ == typ) liste.Add(si.Index);
            return liste;
        }

        // Prueft die ausgewaehlten zusaetzlichen Audiodateien unmittelbar vor der Verarbeitung.
        private static string ExternePruefen(Job j)
        {
            if (j == null || j.Spuren == null) return null;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt || !s.Extern) continue;
                if (!File.Exists(s.Datei)) return Texte.ExternFehlt(s.Datei);
                try
                {
                    FileInfo fi = new FileInfo(s.Datei);
                    if (s.ExternGroesse > 0
                        && (fi.Length != s.ExternGroesse || fi.LastWriteTimeUtc != s.ExternMtime))
                        return Texte.ExternGeaendert(s.Datei);
                }
                catch { return Texte.ExternFehlt(s.Datei); }
            }
            return null;
        }

        // Prueft Dauer, Spuranzahl/-codecs der Auswahl und Paketanzahl je ausgewaehlter Spur.
        // Rueckgabe != null: nachgewiesene Abweichung (blockiert das Ersetzen einer vorhandenen MP4).
        // unvollstaendig != null: Pruefung nicht abschliessbar (kein Verlustnachweis, MP4 bleibt nutzbar).
        private string PruefePakete(Job j, LaufKontext kontext, string ziel, out string unvollstaendig)
        {
            unvollstaendig = null;

            // Quellen: Videodatei und alle ausgewaehlten zusaetzlichen Audiodateien.
            List<string> quellen = new List<string>();
            quellen.Add(j.Quelle);
            foreach (Spur s in j.Spuren)
                if (s.Ausgewaehlt && s.Extern && !EnthaeltPfad(quellen, s.Datei)) quellen.Add(s.Datei);

            Dictionary<string, List<SpurInfo>> quellSpuren =
                new Dictionary<string, List<SpurInfo>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, double> quellContainer =
                new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (string q in quellen)
            {
                List<SpurInfo> sp;
                double d;
                if (!DateiInfo(q, kontext, out sp, out d))
                    return string.Equals(q, j.Quelle, StringComparison.OrdinalIgnoreCase)
                        ? Texte.QuellePruefung : Texte.QuelldateiPruefung(q);
                quellSpuren[q] = sp;
                quellContainer[q] = d;
            }

            List<SpurInfo> zielSpuren;
            double zielContainer;
            if (!DateiInfo(ziel, kontext, out zielSpuren, out zielContainer)) return Texte.ZielPruefung;
            if (zielContainer <= 0) return Texte.ZielPruefung;

            // Erwartete Dauer: laengste ausgewaehlte Video-/Tonspur aus ihrer jeweiligen Quelle;
            // externe Tonspuren mit ihrem Zeitversatz.
            double erwartet = 0;
            bool dauerBekannt = false;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                if (s.Typ != "video" && s.Typ != "audio") continue;
                double d = SpurDauerInQuelle(quellSpuren, quellContainer, j, s) + s.VersatzMs / 1000.0;
                if (d > 0)
                {
                    dauerBekannt = true;
                    if (d > erwartet) erwartet = d;
                }
            }
            // Nur eine kuerzere Zieldauer deutet auf Verlust. Eine laengere entsteht bei Quellen
            // mit Zeitstempelspruengen (z. B. TS mit .mkv-Endung) oder durch laengere externe
            // Tonspuren: Der Remux ist vollstaendig, die Quellangabe zu klein.
            if (dauerBekannt)
            {
                if (zielContainer < erwartet - 1.0) return Texte.DauerWeicht(erwartet, zielContainer);
                if (zielContainer > erwartet + 1.0)
                    Protokoll.Schreibe(ProtokollStufe.Info, "Pruefung: " + j.Name
                        + ": Zieldauer ueber Quellangabe (" + erwartet + " -> " + zielContainer
                        + ") - Dauerangabe der Quelle abweichend.");
            }
            else
            {
                bool verworfeneSpuren = false;
                foreach (Spur s in j.Spuren) if (!s.Ausgewaehlt) verworfeneSpuren = true;
                if (!verworfeneSpuren)
                {
                    double qc;
                    if (!quellContainer.TryGetValue(j.Quelle, out qc) || qc <= 0) return Texte.QuellePruefung;
                    if (zielContainer < qc - 0.5) return Texte.DauerWeicht(qc, zielContainer);
                    if (zielContainer > qc + 0.5)
                        Protokoll.Schreibe(ProtokollStufe.Info, "Pruefung: " + j.Name
                            + ": Zieldauer ueber Quellangabe (" + qc + " -> " + zielContainer
                            + ") - Dauerangabe der Quelle abweichend.");
                }
            }

            // Codecs je Spur in der Zieldatei (konvertierte Untertitel erwarten mov_text)
            List<string> erwartetCodecs = new List<string>();
            foreach (Spur s in j.Spuren)
                if (s.Ausgewaehlt) erwartetCodecs.Add(s.Konvertieren ? "mov_text" : s.Codec);
            List<string> vorhanden = new List<string>();
            foreach (SpurInfo si in zielSpuren)
            {
                if (si.Typ != "video" && si.Typ != "audio" && si.Typ != "subtitle") continue;
                vorhanden.Add(si.Codec);
            }
            if (erwartetCodecs.Count != vorhanden.Count)
                return Texte.SpurzahlWeicht(erwartetCodecs.Count, vorhanden.Count);
            for (int i = 0; i < erwartetCodecs.Count; i++)
                if (erwartetCodecs[i] != vorhanden[i]) return Texte.SpurWeicht(erwartetCodecs[i], vorhanden[i]);

            // Pakete zaehlen und dabei echten Fortschritt melden: alle Quellen 50-70 %, Ziel
            // 70-100 %. Die Zieldatei wird unabhaengig von den Quellzaehlungen vollstaendig geprueft.
            Dictionary<string, Dictionary<int, long>> quellPakete =
                new Dictionary<string, Dictionary<int, long>>(StringComparer.OrdinalIgnoreCase);
            long gesamtGroesse = 0;
            foreach (string q in quellen)
            {
                try
                {
                    long l = new FileInfo(q).Length;
                    if (l > 0) gesamtGroesse += l;
                }
                catch { }
            }
            long gelesen = 0;
            bool alleQuellenVollstaendig = true;
            foreach (string q in quellen)
            {
                long groesse = 0;
                try { groesse = new FileInfo(q).Length; } catch { }
                if (groesse < 0) groesse = 0;
                double von = 50, bis = 70;
                if (gesamtGroesse > 0)
                {
                    von = 50.0 + 20.0 * ((double)gelesen / gesamtGroesse);
                    bis = 50.0 + 20.0 * ((double)(gelesen + groesse) / gesamtGroesse);
                }
                gelesen += groesse;
                Dictionary<int, long> pk;
                if (!ZaehlePakete(j, q, von, bis, kontext, out pk)) alleQuellenVollstaendig = false;
                quellPakete[q] = pk;
            }
            if (!alleQuellenVollstaendig && kontext.IstAbgebrochen) return null;
            if (!alleQuellenVollstaendig) unvollstaendig = Texte.PruefungUnvollstaendigQuelle;

            Dictionary<int, long> zielPakete;
            bool zielVollstaendig = ZaehlePakete(j, ziel, 70, 100, kontext, out zielPakete);
#if AUDIT_ZIELFEHLER
            if (!kontext.IstAbgebrochen) zielVollstaendig = false;   // Testbuild: Zielpruefung scheitert
#endif
            if (!zielVollstaendig)
            {
                if (kontext.IstAbgebrochen) { unvollstaendig = null; return null; }
                // Ziel nicht pruefbar: bestehender Integritaetsschutz, blockiert das Ersetzen.
                return Texte.ZielPruefung;
            }
            if (!alleQuellenVollstaendig)
            {
                long zielSumme = 0;
                foreach (long n in zielPakete.Values) zielSumme += n;
                Protokoll.Schreibe(ProtokollStufe.Info, "Pruefung: " + j.Name
                    + ": Zieldatei vollstaendig gezaehlt (" + zielSumme + " Pakete) - Quellvergleich nicht moeglich.");
                return null;
            }

            List<int> zV = Indizes(zielSpuren, "video"), zA = Indizes(zielSpuren, "audio");
            int vZiel = 0, aZiel = 0;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                int zIdx;
                if (s.Typ == "video")
                {
                    if (vZiel >= zV.Count) return Texte.ZielPruefung;
                    zIdx = zV[vZiel++];
                }
                else if (s.Typ == "audio")
                {
                    if (aZiel >= zA.Count) return Texte.ZielPruefung;
                    zIdx = zA[aZiel++];
                }
                else continue;

                string datei = s.Extern ? s.Datei : j.Quelle;
                Dictionary<int, long> pk;
                long p1, p2;
                if (!quellPakete.TryGetValue(datei, out pk)) return Texte.QuellePruefung;
                if (!pk.TryGetValue(s.DateiIndex, out p1)) return Texte.QuellePruefung;
                if (!zielPakete.TryGetValue(zIdx, out p2)) return Texte.ZielPruefung;
                // MPEG-TS buendelt mehrere Frames je Paket; beim Remux entstehen daraus einzelne
                // Pakete. Ein Ziel mit MEHR Paketen ist daher kein Verlust (Dauer wurde oben
                // bereits geprueft). Nur weniger Pakete im Ziel sind ein Fehler.
                if (p2 < p1) return Texte.SpurPaketeWeichen(s.Bezeichnung, p1, p2);
                if (p2 > p1)
                    Protokoll.Schreibe(ProtokollStufe.Info, "Pakete gebuendelt (" + s.Bezeichnung + "): "
                        + p1 + " -> " + p2 + " - kein Paketverlust.");
            }
            return null;
        }

        private static bool EnthaeltPfad(List<string> liste, string pfad)
        {
            foreach (string p in liste)
                if (string.Equals(p, pfad, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // Dauer einer Spur in ihrer tatsaechlichen Quelldatei; Ersatz ist die Containerdauer.
        private static double SpurDauerInQuelle(Dictionary<string, List<SpurInfo>> spuren,
            Dictionary<string, double> container, Job j, Spur s)
        {
            string datei = s.Extern ? s.Datei : j.Quelle;
            List<SpurInfo> liste;
            if (spuren.TryGetValue(datei, out liste))
                foreach (SpurInfo si in liste)
                    if (si.Index == s.DateiIndex && si.Dauer > 0) return si.Dauer;
            double d;
            return container.TryGetValue(datei, out d) ? d : 0;
        }
        // Beendet einen Prozess samt Kindern (cmd.exe startet z. B. ping; das Kind haelt sonst die
        // stdout-Pipe offen und das Lesen blockiert weiter).
        internal static void ProzessBaumBeenden(Process p)
        {
            try
            {
                if (p.HasExited) return;
                int pid;
                try { pid = p.Id; } catch { return; }
                // Zuerst den Baum (taskkill /T), sonst haelt ein Kind die stdout-Pipe offen.
                try
                {
                    ProcessStartInfo tsi = new ProcessStartInfo("taskkill", "/F /T /PID " + pid);
                    tsi.UseShellExecute = false;
                    tsi.CreateNoWindow = true;
                    using (Process t = Process.Start(tsi)) { try { t.WaitForExit(3000); } catch { } }
                }
                catch { }
                try { if (!p.HasExited) p.Kill(); } catch { }
            }
            catch { }
        }

        // Liest die Pakete einer Datei als Strom und meldet den Fortschritt ueber die Dateiposition.
        // exeOverride/argsOverride/limitOverride dienen nur dem Test mit einem kontrollierten
        // Prozess; der Produktivpfad nutzt immer ffprobe mit groessenabhaengigem Limit.
        private bool ZaehlePakete(Job j, string datei, double von, double bis, LaufKontext kontext, out Dictionary<int, long> pakete,
            string exeOverride = null, string argsOverride = null, long? limitOverride = null)
        {
            pakete = new Dictionary<int, long>();
            long groesse = 0;
            try { groesse = new FileInfo(datei).Length; } catch { }
            if (exeOverride == null && groesse <= 0) return false;

            string exe = exeOverride ?? _ffprobe;
            string args = argsOverride ?? ("-v error -show_packets -show_entries packet=stream_index,pos -of compact=p=0:nk=0 " + Helfer.Q(datei));
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            Process p = kontext.Starten(psi);
            if (p == null) return false;
            DateTime letzteMeldung = DateTime.MinValue;
            // Gesamtlimit fuer die Paketzaehlung: 30 s Grundzeit plus 0,3 s je MB (grosse Dateien
            // und Netzlaufwerke brauchen laenger). Ein Waechter beendet den Prozess auch dann,
            // wenn stdout blockiert und keine Zeile mehr kommt.
            DateTime start = DateTime.UtcNow;
            long limitMs = limitOverride ?? (30000 + (groesse / 1000000) * 300);
            bool zeitAbgelaufen = false;
            int waechterAusgeloest = 0;
            System.Threading.Timer waechter = new System.Threading.Timer(delegate
            {
                try
                {
                    if (!p.HasExited)
                    {
                        System.Threading.Interlocked.Exchange(ref waechterAusgeloest, 1);
                        ProzessBaumBeenden(p);
                    }
                }
                catch { }
            }, null, (int)Math.Min(limitMs, int.MaxValue), System.Threading.Timeout.Infinite);
            long maxPos = 0;
            try
            {
                Task<string> fehler = p.StandardError.ReadToEndAsync();
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    if (kontext.IstAbgebrochen) { ProzessBaumBeenden(p); break; }
                    if ((DateTime.UtcNow - start).TotalMilliseconds > limitMs)
                    {
                        ProzessBaumBeenden(p);
                        zeitAbgelaufen = true;
                        break;
                    }

                    int idx = -1;
                    long pos = 0;
                    foreach (string teil in line.Split('|'))
                    {
                        if (teil.StartsWith("stream_index=")) int.TryParse(teil.Substring(13), out idx);
                        else if (teil.StartsWith("pos=")) long.TryParse(teil.Substring(4), out pos);
                    }
                    if (idx < 0) continue;

                    long n;
                    pakete.TryGetValue(idx, out n);
                    pakete[idx] = n + 1;
                    if (pos > maxPos)
                    {
                        Interlocked.Add(ref _messBytes, pos - maxPos);
                        maxPos = pos;
                    }

                    DateTime jetzt = DateTime.UtcNow;
                    if ((jetzt - letzteMeldung).TotalMilliseconds >= 250)
                    {
                        letzteMeldung = jetzt;
                        double anteil = Math.Min(1.0, (double)maxPos / groesse);
                        int pz = (int)Math.Round(von + (bis - von) * anteil);
                        MeldeFortschritt(j, kontext, Helfer.Klemme(pz, 99));
                    }
                }
                waechter.Dispose();
                if (waechterAusgeloest != 0) zeitAbgelaufen = true;
                if (!p.WaitForExit(5000))
                {
                    ProzessBaumBeenden(p);
                    zeitAbgelaufen = true;
                }
                try { if (!fehler.Wait(2000)) { ProzessBaumBeenden(p); zeitAbgelaufen = true; } } catch { }
                // Exitcode auswerten: ein Fehler von ffprobe ist keine vollstaendige Pruefung.
                if (!zeitAbgelaufen)
                {
                    try
                    {
                        if (p.ExitCode != 0)
                        {
                            Protokoll.Schreibe(ProtokollStufe.Warnung, "Paketzaehlung fehlgeschlagen (Exitcode "
                                + p.ExitCode + "): " + Path.GetFileName(datei));
                            return false;
                        }
                        // ffprobe endet nach einem Schaedigungspunkt auch mit Exitcode 0
                        // (z. B. "max resync size reached, could not find sync byte"). Die
                        // Zaehlung ist dann vorzeitig beendet und nicht vollstaendig.
                        string meldung = null;
                        bool lesbar = true;
                        try { meldung = fehler.Result; } catch { lesbar = false; }
                        if (!lesbar || (meldung != null && meldung.Trim().Length > 0))
                        {
                            Protokoll.Schreibe(ProtokollStufe.Warnung,
                                "Paketzaehlung unvollstaendig (ffprobe meldet Lesefehler): " + Path.GetFileName(datei));
                            return false;
                        }
                    }
                    catch { return false; }
                }
            }
            finally
            {
                try { waechter.Dispose(); } catch { }
                kontext.ProzessEntfernen(p);
                p.Dispose();
            }
            if (zeitAbgelaufen)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Paketzaehlung abgebrochen (Zeitlimit): "
                    + Path.GetFileName(datei));
                return false;
            }
            if (kontext.IstAbgebrochen) return false;
            if (pakete.Count == 0) return false;
            return true;
        }
        // Dauer einer einzelnen Spur; false, wenn der Container keine liefert (typisch MKV).
        private bool SpurDauer(string datei, string typ, int index, LaufKontext kontext, out double dauer)
        {
            return DauerPerProbe("-select_streams " + TypKurz(typ) + ":" + index
                + " -show_entries stream=duration -of default=nw=1 " + Helfer.Q(datei), kontext, out dauer);
        }

        // Hinweis fuer die Statuszeile: verworfene Spuren gegenueber der Datei.
        private static string HinweisAuswahl(Job j)
        {
            int ut = 0, video = 0, daten = 0;
            foreach (Spur s in j.Spuren)
            {
                if (s.Ausgewaehlt) continue;
                if (s.Typ == "subtitle")
                {
                    if (s.Extrahieren) continue;   // wird als eigene Datei gespeichert
                    ut++;
                }
                else if (s.Typ == "video") video++;
                else if (s.Ignorierbar) daten++;
            }
            string text = Texte.Verworfen(ut, video, daten, j.UtUebernommen, j.AudioInkompatibel, j.AudioAbgewaehlt);
            // 23,9-Hz-Bug bleibt als Hinweis sichtbar (Tooltip), auch nach der Korrektur.
            if (j.Befund != null && j.Befund.Betroffen)
            {
                string bug = Texte.BugHinweis(j.Befund.P, j.Befund.Q, j.Befund.RasterFps);
                text = (text.Length > 0 ? bug + " " + text : bug);
            }
            if (!string.IsNullOrEmpty(j.UtHinweis)) text = (text.Length > 0 ? text + " " : "") + j.UtHinweis;
            // Pruef- und Forced-Warnungen bleiben bis zum Abschluss der Datei erhalten.
            if (!string.IsNullOrEmpty(j.PruefWarnung)) text = (text.Length > 0 ? text + " " : "") + j.PruefWarnung;
            if (!string.IsNullOrEmpty(j.ForcedWarnung)) text = (text.Length > 0 ? text + " " : "") + j.ForcedWarnung;
            return text;
        }
        // ------------------------------------------------------------ Steuerung

        // Oeffnet den Spurauswahldialog fuer die markierte Datei (auch wenn alles kompatibel ist).
        private void SpurenWaehlen()
        {
            if (_spurenBearbeitet != null) return;   // es ist bereits ein Spurdialog offen
            Job j = _liste.SelectedItem as Job;
            if (j == null)
            {
                ZeigeHinweis(_btnSpuren, Texte.HinweisVideoWaehlen);
                return;
            }
            if (j.Spuren == null)
            {
                SetzeStatus(Texte.AuswahlNichtBestaetigt, Helfer.Rot);
                return;
            }
            if (_einleseLaeuft)
            {
                // Waehrend des Einlesens ist die Liste noch nicht belastbar.
                SetzeStatus(Texte.EinlesenLaeuft, Helfer.TextGrau);
                return;
            }
            if (j.Status == JobStatus.Aktiv || j.Status == JobStatus.Pruefung)
            {
                SetzeStatus(Texte.W("Datei wird bereits verarbeitet.", "File is already being processed."),
                    Helfer.Rot);
                return;
            }

            // Der Job verlaesst fuer die Dauer der Bearbeitung die Warteschlange. Damit kann
            // ihn ein gleichzeitig fertig werdender anderer Job nicht starten, waehrend seine
            // Spurauswahl noch offen ist.
            _spurenBearbeitet = j;
            bool warEingereiht = WarteschlangeEntfernen(j);
            bool bestaetigt;
            try { bestaetigt = SpurauswahlDialog(j); }
            finally { _spurenBearbeitet = null; }

            if (bestaetigt)
            {
                j.Sperre = null;   // Auswahl geaendert: Quellkonflikt wird beim Start neu geprueft
                j.AuswahlBestaetigt = true;
                StringBuilder auswahl = new StringBuilder();
                foreach (Spur sp in j.Spuren)
                {
                    if (!sp.Ausgewaehlt) continue;
                    if (auswahl.Length > 0) auswahl.Append(", ");
                    auswahl.Append(sp.Bezeichnung);
                }
                Protokoll.Schreibe(ProtokollStufe.Info, "Spurauswahl bestaetigt: " + j.Name + ": "
                    + (auswahl.Length > 0 ? auswahl.ToString() : "keine Spur"));
                foreach (Spur sp in j.Spuren)
                {
                    if (!sp.Extern) continue;
                    Protokoll.Schreibe(sp.Ausgewaehlt ? ProtokollStufe.Info : ProtokollStufe.Warnung,
                        (sp.Ausgewaehlt ? "Externe Audiodatei: " : "Externe Audiodatei abgewaehlt: ")
                        + sp.Bezeichnung + " - " + Path.GetFileName(sp.Datei)
                        + (sp.VersatzMs != 0 ? ", Versatz " + sp.VersatzMs + " ms" : ""));
                }
                // Neue Quellen in den Schutz des laufenden Auftrags aufnehmen und den Job
                // gegen Quellkonflikte pruefen (auch jobuebergreifend).
                if (QuellkonfliktSetzen(j, true)) return;
                // Status erst nach der Konvertierbarkeitspruefung setzen: ein gesperrter oder
                // nicht konvertierbarer Job (z. B. ungepruefte MP4, fehlende Hauptspur) darf
                // nach "OK" im Spurdialog nicht als "Wartet" stehen bleiben.
                bool konvertierbar = IstInhaltlichKonvertierbar(j) && string.IsNullOrEmpty(j.Sperre);
                if (konvertierbar)
                {
                    if (j.Status == JobStatus.Auswahl || j.Status == JobStatus.Fehler || j.Status == JobStatus.Bereit)
                        j.Status = JobStatus.Wartet;
                }
                else if (j.Status == JobStatus.Wartet || j.Status == JobStatus.Bereit)
                    j.Status = JobStatus.Auswahl;
                StatistikAktualisieren();
                // Kein Direktstart: "OK" bestaetigt nur die Auswahl. Bei einem bereits laufenden
                // Auftrag kehrt der Job in die Warteschlange zurueck (auch pausiert); sonst
                // startet erst "Start".
                if (_laeuft && konvertierbar)
                {
                    if (Einreihen(j)) StarteNaechsten();
                    else if (j.Status == JobStatus.Wartet) j.Status = JobStatus.Auswahl;
                }
            }
            else if (warEingereiht && _laeuft)
            {
                // Abbrechen verwirft nur die Aenderungen; der Job wartet weiter im laufenden Auftrag.
                if (Einreihen(j)) StarteNaechsten();
                else if (j.Status == JobStatus.Wartet || j.Status == JobStatus.Bereit) j.Status = JobStatus.Auswahl;
            }
        }

        // Zentrale Forced-Pruefung fuer jeden Start (Stapel, Spurauswahl, nachtraeglich
        // hinzugefuegte Dateien): nicht integrierbare Forced-Untertitel nur mit Freigabe weglassen.
        private bool? _forcedFreigabe;
        // Solange die Abfrage offen ist, darf der Lauf nicht als beendet gelten.
        private bool _forcedFrageOffen;
        // Job, dessen Spurdialog offen ist: darf waehrenddessen nicht gestartet werden.
        private Job _spurenBearbeitet;

        private bool ForcedPruefen(Job j)
        {
            if (j == null) return true;

            // Bewusst im Spurdialog abgewaehlte Forced-Spuren: Entscheidung liegt vor, nur
            // dokumentieren und den Hinweis bis zum Abschluss mitfuehren.
            if (j.AuswahlBestaetigt && string.IsNullOrEmpty(j.ForcedAusgelassen) && j.Spuren != null)
            {
                string abgewaehlt = null;
                foreach (Spur s in j.Spuren)
                {
                    if (s.Typ != "subtitle" || !s.Kompatibel || s.Ausgewaehlt) continue;
                    if (!s.Forced && !s.ForcedVerdacht) continue;
                    if (abgewaehlt != null) abgewaehlt += ", ";
                    abgewaehlt += s.Bezeichnung;
                }
                if (abgewaehlt != null)
                {
                    j.ForcedAuswahlVerlust = abgewaehlt;
                    j.ForcedAusgelassen = abgewaehlt;
                    j.ForcedWarnung = Texte.ForcedAusgelassenHinweis;
                    j.Hinweis = Texte.ForcedAusgelassenHinweis;
                    Protokoll.Schreibe(ProtokollStufe.Warnung, "Forced-Untertitel bewusst abgewaehlt: "
                        + j.Name + ": " + abgewaehlt);
                }
            }

            if (!j.ForcedBild) return true;
            if (_forcedFreigabe == null)
            {
                string details = j.Name + ":\n" + (j.ForcedDetails ?? "");
                MeldungDialog frage = new MeldungDialog(Texte.Titel, Texte.ForcedBildFrage(details), 1);
                frage.Owner = this;
                _forcedFrageOffen = true;
                try { frage.ShowDialog(); }
                finally { _forcedFrageOffen = false; }
                if (frage.Abgebrochen)
                {
                    Protokoll.Schreibe(ProtokollStufe.Info, "Forced-Untertitel-Frage abgebrochen, Lauf wird beendet.");
                    Abbrechen();
                    return false;
                }
                _forcedFreigabe = frage.Bestaetigt;
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Forced-Untertitel (bildbasiert): "
                    + (_forcedFreigabe.Value ? "ohne diese umwandeln" : "Dateien werden uebersprungen"));
            }
            if (_forcedFreigabe == false)
            {
                Protokoll.Schreibe(ProtokollStufe.Warnung,
                    "Uebersprungen (Forced-Untertitel nicht in MP4 moeglich): " + j.Name
                    + (string.IsNullOrEmpty(j.ForcedDetails) ? "" : " - " + j.ForcedDetails));
                j.Status = JobStatus.Bereit;
                j.Hinweis = Texte.ForcedBildHinweis;
                j.ForcedWarnung = Texte.ForcedBildHinweis;
                StatistikAktualisieren();
                return false;
            }
            j.Hinweis = Texte.ForcedBildHinweis;
            j.ForcedWarnung = Texte.ForcedBildHinweis;
            j.ForcedAusgelassen = j.ForcedDetails;
            return true;
        }

        // Seriell aufgerufen (nie zwei Dialoge gleichzeitig).
        private bool SpurauswahlDialog(Job j)
        {
            QuellschutzSitzung sitzung = new QuellschutzSitzung(_dialogQuellen, _laufKontext);
            SpurDialog dialog = new SpurDialog(j.Quelle, j.Spuren, j.Kapitel, _ffprobe, j.Ziel, sitzung);
            dialog.Owner = this;
            dialog.ShowDialog();
            return dialog.Bestaetigt;
        }

        private void PauseUmschalten()
        {
            if (!_laeuft) return;
            _pausiert = !_pausiert;
            Knoepfe(_pausiert ? LaufZustand.Pausiert : LaufZustand.Laeuft);
            _stRechts.Text = _pausiert ? Texte.Pausiert : Texte.Laeuft;
            Protokoll.Schreibe(ProtokollStufe.Info, _pausiert
                ? "Pause: keine neuen Dateien, laufende werden fertiggestellt."
                : "Fortsetzung nach Pause.");
            if (!_pausiert)
            {
                int frei = ParallelAnzahl() - AktiveAnzahl();
                for (int k = 0; k < frei; k++) StarteNaechsten();
            }
        }

        private int AktiveAnzahl()
        {
            int n = 0;
            foreach (Job j in _jobs) if (j.Status == JobStatus.Aktiv || j.Status == JobStatus.Pruefung) n++;
            return n;
        }

        private void Abbrechen()
        {
            // Mehrfaches Abbrechen darf keinen zweiten Abschlussvorgang starten.
            if (!_laeuft || _abbruchLaeuft) return;
            _abbruchLaeuft = true;
            LaufKontext kontext;
            lock (_laufLock)
            {
                _abbrechen = true;
                _laufId++;                  // alle Meldungen des alten Laufs entwerten
                kontext = _laufKontext;
            }
            _einleseId++;
            _autostartEinleseId = 0;
            _zusatzJobs.Clear();
            NeuenScanStarten();              // laufende Einlesevorgaenge entwerten, neuen Rahmen bereitstellen
            AudioPruefungBeenden();
            TickerLeeren();                 // keine veralteten Vorgaenge weiter anzeigen
            _rateBytesProSek = 0;
            _restSek = 0;
            _letzteMessung = DateTime.MinValue;
            _stRechts.Text = Texte.AbbruchLaeuft;
            Knoepfe(LaufZustand.Laeuft);   // Start bleibt gesperrt, bis die Bereinigung fertig ist
            Protokoll.Schreibe(ProtokollStufe.Warnung, "Abbruch angefordert: " + AktiveAnzahl()
                + " Datei(en) aktiv, " + _warteschlange.Count + " wartend.");

            // Lauf-Prozesse (ffmpeg/ffprobe) beenden. Analyse- und Audio-Pruefprozesse werden beim
            // Programmende ausschliesslich von der Hintergrundbereinigung als vollstaendige
            // Prozessbaeume beendet (keine konkurrierenden Einzel-Kills).
            if (kontext != null) kontext.Abbrechen();
            if (!_schliessenBegonnen)
            {
                List<Process> proben;
                lock (Helfer.ProzessLock) { proben = new List<Process>(Helfer.Prozesse); }
                foreach (Process p in proben) { try { ProzessBaumBeenden(p); } catch { } }
                foreach (Process p in proben) { try { if (!p.HasExited) p.WaitForExit(3000); } catch { } }
            }

            // Die task-eigenen Temp-Dateien werden von den Tasks im finally entfernt;
            // AbbruchWarten wartet genau darauf. Keine Datei-I/O im UI-Thread.

            AbbruchWarten(kontext);
        }

        // Wartet asynchron, bis alle Tasks ihre Prozess- und Temp-Bereinigung abgeschlossen haben.
        // Ein abgelaufenes Warteintervall wird nicht als Erfolg gewertet; der Status bleibt sichtbar.
        private void AbbruchWarten(LaufKontext kontext)
        {
            Task.Run(delegate
            {
                while (kontext != null && !kontext.IstBeendet)
                {
                    kontext.WartenAufEnde(5000);
                    if (kontext.IstBeendet) break;
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (_laeuft) _stRechts.Text = Texte.BereinigungLaeuft;
                    }), System.Windows.Threading.DispatcherPriority.Background);
                }
                Dispatcher.BeginInvoke(new Action(delegate { AbbruchAbschliessen(kontext); }),
                    System.Windows.Threading.DispatcherPriority.Background);
            });
        }

        // UI-Zuruecksetzen nach abgeschlossener Task-/Prozess-/Temp-Bereinigung.
        private void AbbruchAbschliessen(LaufKontext kontext)
        {
            if (kontext != null && !kontext.IstBeendet)
            {
                // Sicherheit: niemals vorzeitig abschliessen.
                _stRechts.Text = Texte.BereinigungLaeuft;
                return;
            }
            _abbruchLaeuft = false;
            _warteschlange.Clear();
            _pausiert = false;
            _jobs.Clear();
            foreach (Job j in _alleJobs)
            {
                j.Prozent = 0;
                j.Fehler = null;
                j.Hinweis = null;
                j.Slot = 0;
                j.Ueberschreiben = false;
                j.UeberschreibLauf = 0;
                j.Status = File.Exists(j.Ziel) ? JobStatus.Vorhanden : JobStatus.Bereit;
                _jobs.Add(j);
            }
            _anzahlGesamt = _alleJobs.Count;
            _anzahlFertig = 0;
            _anzahlOhneUt = 0;
            _anzahlMitUt = 0;
            _anzahlUtExport = 0;
            _anzahlMitAudioVerworfen = 0;
            _anzahlMitVideo = 0;
            _anzahlMitWarnung = 0;

            lock (_laufLock)
            {
                if (kontext == _laufKontext) _laufKontext = null;
            }
            _laeuft = false;
            Knoepfe(LaufZustand.Bereit);
            StatistikAktualisieren();
            _barGesamt.Value = 0;
            _lblProzent.Text = Texte.ProzentNull;
            SetzeStatus(Texte.AbgebrochenKurz, Helfer.Rot);
            Protokoll.Schreibe(ProtokollStufe.Info,
                "Abbruch abgeschlossen: " + _anzahlGesamt + " Datei(en) wieder bereit");
            _stRechts.Text = Texte.Bereit;
            _stRechts.Foreground = Helfer.TextGrau;
            if (_schliessenNachAbbruch)
            {
                _schliessenNachAbbruch = false;
                Close();
            }
        }

        private void Abschluss()
        {
            if (!_laeuft) return;   // genau ein Abschluss je Lauf (mehrere Jobs enden gleichzeitig)
            // Waehrend eines Abbruchs darf kein regulaerer Laufabschluss die UI zuruecksetzen.
            if (_abbruchLaeuft || _abbrechen) return;
            if (_forcedFrageOffen) return;   // offene Forced-Abfrage: Lauf ist noch nicht beendet
            if (AktiveAnzahl() > 0 || _warteschlange.Count > 0) return;
            // Auch ein bereits auf Fertig gesetzter Job ist erst nach seiner UI-Finalisierung
            // (Zaehlung, Entfernen, Statistik) beendet. Kein Abschluss vorher.
            LaufKontext kontext;
            lock (_laufLock) { kontext = _laufKontext; }
            if (kontext == null || !kontext.IstAllesFinalisiert) return;
            _laeuft = false;
            Knoepfe(LaufZustand.Bereit);

            // Uebersprungene Dateien (MP4 war schon vorhanden) verlassen am Ende die Liste wie
            // fertige Dateien; der Zaehler und das Protokoll behalten sie.
            List<Job> uebersprungen = new List<Job>();
            foreach (Job j in new List<Job>(_jobs))
                if (_laufJobs.Contains(j) && j.Status == JobStatus.Vorhanden && !j.ReserviertBlockiert) uebersprungen.Add(j);
            foreach (Job j in uebersprungen) _jobs.Remove(j);
            if (uebersprungen.Count > 0)
                Protokoll.Schreibe(ProtokollStufe.Info, uebersprungen.Count
                    + " vorhandene MP4 aus der Liste entfernt (bereits vorhanden, nicht umgewandelt).");

            Zaehlung z = Zaehlen(_laufJobs);
            int fehler = z.Fehler, fertig = _anzahlFertig, ohneUt = _anzahlOhneUt, mitUt = _anzahlMitUt;
            int utExport = _anzahlUtExport, vid = _anzahlMitVideo, audioVerworfen = _anzahlMitAudioVerworfen;
            int warnungen = _anzahlMitWarnung;
            string fehlerName = z.ErsterFehlerName, fehlerGrund = z.ErsterFehlerGrund;

            // Wegen nicht uebernehmbarer Forced-Untertitel uebersprungene Dateien.
            int forcedUebersprungen = 0;
            foreach (Job j in _jobs)
                if (_laufJobs.Contains(j) && j.Status == JobStatus.Bereit && !string.IsNullOrEmpty(j.ForcedWarnung)) forcedUebersprungen++;

            _stRechts.Text = forcedUebersprungen > 0 && fertig == 0 && fehler == 0
                ? Texte.AbschlussUebersprungen(forcedUebersprungen)
                : Texte.Abschluss(fehler);
            _stRechts.Foreground = fehler > 0 ? Helfer.Rot : Helfer.Gruen;
            int gesamtLauf = _laufJobs.Count;
            string text = Texte.AbschlussLinks(fertig, gesamtLauf, ohneUt, mitUt, utExport, vid, audioVerworfen, warnungen);
            if (fehlerName != null && !string.IsNullOrEmpty(fehlerGrund))
                text += Texte.FehlerDetail(fehlerName, fehlerGrund);
            SetzeStatus(text, fehler > 0 ? Helfer.Rot : Helfer.TextGrau);
            StatistikAktualisieren();

            int sekunden = _laufStart == DateTime.MinValue ? 0 : (int)Math.Round((DateTime.Now - _laufStart).TotalSeconds);
            Protokoll.Schreibe(fehler > 0 ? ProtokollStufe.Warnung : ProtokollStufe.Erfolg,
                "Lauf beendet nach " + sekunden + " s: " + fertig + " von " + gesamtLauf + " Datei(en) fertig"
                + (fehler > 0 ? ", " + fehler + " Fehler" : "")
                + (forcedUebersprungen > 0 ? ", " + forcedUebersprungen + " uebersprungen (Forced-Untertitel)" : "")
                + (warnungen > 0 ? ", " + warnungen + " mit Pruefwarnung" : "")
                + (mitUt > 0 ? ", " + mitUt + " mit übernommenen Untertiteln" : "")
                + (utExport > 0 ? ", " + utExport + " mit separat gespeicherten Untertiteln" : "")
                + (audioVerworfen > 0 ? ", " + audioVerworfen + " mit verworfener Tonspur" : "")
                + (ohneUt > 0 ? ", " + ohneUt + " ohne Untertitelspur(en)" : "")
                + (vid > 0 ? ", " + vid + " mit nur einer Videospur" : ""));
            if (fehler > 0 && fehlerName != null && !string.IsNullOrEmpty(fehlerGrund))
                Protokoll.Schreibe(ProtokollStufe.Fehler, "Erster Fehler: " + fehlerName + ": " + fehlerGrund);
            // Lauf abgeschlossen: Protokoll automatisch im Ordner log neben der EXE ablegen.
            Protokoll.Speichern();
            _laufStart = DateTime.MinValue;
        }

        // Kontextmenue der Liste: nur die passenden Eintraege fuer MKV und vorhandene MP4.
        // Rechtsklick: Zeile waehlen und das Menue selbst oeffnen.
        private void ListeRechtsklick(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Right) return;
            Job j = _liste.SelectedItem as Job;
            if (j == null)
            {
                DependencyObject d = _liste.InputHitTest(e.GetPosition(_liste)) as DependencyObject;
                while (d != null && !(d is ListViewItem)) d = VisualTreeHelper.GetParent(d);
                if (d != null) j = ((ListViewItem)d).DataContext as Job;
                if (j == null) return;
                _liste.SelectedItem = j;
            }
            if (_liste.ContextMenu == null) _liste.ContextMenu = new ContextMenu();
            ContextMenu m = _liste.ContextMenu;
            m.PlacementTarget = _liste;
            // Nach dem Mausereignis oeffnen, sonst schliesst WPF das Menue sofort wieder.
            Dispatcher.BeginInvoke(new Action(delegate { m.IsOpen = true; }),
                System.Windows.Threading.DispatcherPriority.Input);
            e.Handled = true;
        }
        private void ListeKontextmenue(object sender, ContextMenuEventArgs e)
        {
            Job j = _liste.SelectedItem as Job;
            if (j == null)
            {
                // Rechtsklick ohne vorherige Auswahl: Zeile unter dem Mauszeiger verwenden.
                DependencyObject d = _liste.InputHitTest(Mouse.GetPosition(_liste)) as DependencyObject;
                while (d != null && !(d is ListViewItem)) d = VisualTreeHelper.GetParent(d);
                if (d != null) j = ((ListViewItem)d).DataContext as Job;
                if (j != null) _liste.SelectedItem = j;
            }
            if (j == null)
            {
                e.Handled = true;
                return;
            }
            bool mp4Da = File.Exists(j.Ziel);
            bool mkvDa = File.Exists(j.Quelle);
            _miInfoMkv.IsEnabled = mkvDa;
            _miInfoMp4.Visibility = mp4Da ? Visibility.Visible : Visibility.Collapsed;
            _miExpMkv.IsEnabled = mkvDa;
            _miExpMp4.Visibility = mp4Da ? Visibility.Visible : Visibility.Collapsed;
        }

        private static MenuItem MenuePunkt(string text, Action aktion)
        {
            MenuItem mi = new MenuItem();
            mi.Header = text;
            mi.Click += delegate { aktion(); };
            return mi;
        }

        // Ordner oeffnen und die Datei markieren; funktioniert auch fuer UNC-Pfade.
        private void ImExplorer(string pfad)
        {
            if (!File.Exists(pfad))
            {
                SetzeStatus(Texte.DateiFehlt(pfad), Helfer.Rot);
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Im Explorer: " + Texte.DateiFehlt(pfad).Replace("\n", " "));
                return;
            }
            try
            {
                Process.Start("explorer.exe", "/select,\"" + pfad + "\"");
            }
            catch (Exception ex)
            {
                SetzeStatus("Explorer: " + ex.Message, Helfer.Rot);
            }
        }

        // Dateiinformationen: alle Dateisystem- und ffprobe-Zugriffe laufen im Hintergrund;
        // bekannte Analyseergebnisse und ein Info-Cache vermeiden unnoetige Wiederholungen.
        private void DateiInfoZeigen(Job j, bool mp4)
        {
            if (j == null || _schliessenBegonnen) return;
            string pfad = mp4 ? j.Ziel : j.Quelle;
            if (_infoLaeuft && object.ReferenceEquals(_infoLaufendJob, j)
                && string.Equals(_infoLaufendPfad, pfad, StringComparison.OrdinalIgnoreCase))
                return;   // identische Anfrage laeuft bereits

            List<Spur> bekannteSpuren = (!mp4 && j.Spuren != null) ? KopieListe(j.Spuren) : null;
            int bekannterKapitel = mp4 ? 0 : j.Kapitel;
            double bekannteDauer = mp4 ? 0 : j.Dauer;
            long jobGroesse = j.Groesse;
            DateTime jobMtime = j.QuelleMtimeUtc;
            int id = ++_infoAnfrageId;
            _infoLaeuft = true;
            _infoLaufendPfad = pfad;
            _infoLaufendJob = j;
            SetzeStatus(Texte.DateiInfoLaeuft + " " + Path.GetFileName(pfad), Helfer.TextGrau);
            Task.Run(new Action(delegate
            {
                DateiInfoArbeit(id, j, mp4, pfad, bekannteSpuren, bekannterKapitel, bekannteDauer, jobGroesse, jobMtime);
            }));
        }

        private void DateiInfoFehlerMelden(int id, string text)
        {
            AufUi(delegate
            {
                if (id != _infoAnfrageId) return;
                _infoLaeuft = false;
                if (_schliessenBegonnen) return;
                SetzeStatus(text, Helfer.Rot);
            });
        }

        private void DateiInfoGeaendertMelden(int id)
        {
            DateiInfoFehlerMelden(id, Texte.DateiInfoGeaendert);
        }

        // Baut den Anzeigetext aus den aktuellen Spuren (inkl. Spurauswahl, externer Spuren,
        // Sprache, Titel, Default, Versatz) und den physischen Dateidaten.
        private static string DateiInfoText(string name, string vollpfad, long groesse, double dauer,
            DateTime erstellt, DateTime geaendert, List<Spur> spuren, int kapitel)
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine(Texte.InfoDatei + " " + name);
            s.AppendLine(Texte.InfoPfad + " " + vollpfad);
            s.AppendLine(Texte.InfoGroesse + " " + Helfer.Groesse(groesse));
            if (dauer > 0)
                s.AppendLine(Texte.InfoLaufzeit + " " + TimeSpan.FromSeconds(dauer).ToString(@"hh\:mm\:ss"));
            else
                s.AppendLine(Texte.InfoLaufzeit + " -");
            s.AppendLine(Texte.InfoErstellt + " " + erstellt.ToString("yyyy-MM-dd HH:mm:ss"));
            s.AppendLine(Texte.InfoGeaendert + " " + geaendert.ToString("yyyy-MM-dd HH:mm:ss"));
            s.AppendLine();
            foreach (Spur sp in spuren)
            {
                string zeile = (sp.Extern ? "[" + Path.GetFileName(sp.Datei) + "] " : "")
                    + sp.Bezeichnung + ": " + (sp.Sprache == "-" ? "" : sp.Sprache + ", ")
                    + sp.Codec + (string.IsNullOrEmpty(sp.Details) ? "" : ", " + sp.Details);
                if (sp.Standard) zeile += Texte.InfoStandard;
                if (sp.VersatzMs != 0) zeile += Texte.InfoVersatz(sp.VersatzMs);
                if (!sp.Kompatibel) zeile += Texte.InfoNichtMp4(sp.Grund);
                else if (!sp.Ausgewaehlt) zeile += Texte.InfoAbgewaehlt;
                s.AppendLine(zeile);
            }
            if (spuren.Count == 0) s.AppendLine(Texte.InfoKeineSpur);
            if (kapitel > 0)
            {
                s.AppendLine();
                s.AppendLine(Texte.InfoKapitel(kapitel));
            }
            return s.ToString();
        }

        private void DateiInfoArbeit(int id, Job anfrageJob, bool mp4, string pfad, List<Spur> bekannteSpuren,
            int bekannterKapitel, double bekannteDauer, long jobGroesse, DateTime jobMtime)
        {
            try
            {
                FileInfo fi;
                try
                {
                    fi = new FileInfo(pfad);
                    if (!fi.Exists)
                    {
                        DateiInfoFehlerMelden(id, Texte.DateiFehlt(pfad));
                        return;
                    }
                }
                catch (Exception ex)
                {
                    DateiInfoFehlerMelden(id, Texte.DateiInfoMeldung(ex.Message));
                    return;
                }
                long groesse = fi.Length;
                DateTime mtime = fi.LastWriteTimeUtc;
                string key = Helfer.PfadSchluessel(pfad);

                List<Spur> spuren = null;
                int kapitel = 0;
                double dauer = 0;
                bool dauerBekannt = false;

                // Aktuelle Spuren des Jobs (inkl. Benutzereinstellungen) nur bei unveraenderter
                // Quelle wiederverwenden; kein Info-Cache-Text, der Einstellungen einfriert.
                if (!mp4 && bekannteSpuren != null && jobGroesse == groesse && jobMtime == mtime)
                {
                    spuren = bekannteSpuren;
                    kapitel = bekannterKapitel;
                    if (bekannteDauer > 0)
                    {
                        dauer = bekannteDauer;
                        dauerBekannt = true;
                    }
                }

                if (spuren == null)
                {
                    // Physischer Info-Cache: nur Dateianalysedaten, keine Benutzereinstellungen.
                    InfoCacheEintrag cache = null;
                    lock (_infoCacheLock)
                    {
                        InfoCacheEintrag ce;
                        if (_infoCache.TryGetValue(key, out ce)
                            && ce.Groesse == groesse && ce.Mtime == mtime && ce.Spuren != null)
                            cache = ce;
                    }
                    if (cache != null)
                    {
                        spuren = KopieListe(cache.Spuren);
                        kapitel = cache.Kapitel;
                        dauer = cache.Dauer;
                        dauerBekannt = dauer > 0;
                    }
                    else
                    {
                        string fehler;
                        double dauerFrisch = 0;
                        List<Spur> frisch = Analysiere(pfad, out fehler, out kapitel, out dauerFrisch);
                        if (frisch == null)
                        {
                            DateiInfoFehlerMelden(id, Texte.DateiFehlt(pfad) + " " + (fehler ?? ""));
                            return;
                        }
                        spuren = frisch;
                        dauer = dauerFrisch;
                        if (dauer <= 0)
                        {
                            foreach (Spur sp in spuren)
                                if (!sp.Extern && sp.Dauer > dauer) dauer = sp.Dauer;
                        }
                        if (dauer <= 0)
                        {
                            double d;
                            if (DauerErmitteln(pfad, null, out d) && d > 0) dauer = d;
                        }
                        dauerBekannt = true;
                        // Datei waehrend der Analyse geaendert: Ergebnis verwerfen, nicht cachen.
                        if (!Helfer.DateiNochUnveraendert(pfad, groesse, mtime))
                        {
                            DateiInfoGeaendertMelden(id);
                            return;
                        }
                        InfoCacheEintrag neu = new InfoCacheEintrag();
                        neu.Groesse = groesse;
                        neu.Mtime = mtime;
                        neu.Spuren = KopieListe(spuren);
                        neu.Kapitel = kapitel;
                        neu.Dauer = dauer;
                        lock (_infoCacheLock) { _infoCache[key] = neu; }
                    }
                }
                if (!dauerBekannt)
                {
                    foreach (Spur sp in spuren)
                        if (!sp.Extern && sp.Dauer > dauer) dauer = sp.Dauer;
                    if (dauer <= 0)
                    {
                        double d;
                        if (DauerErmitteln(pfad, null, out d) && d > 0) dauer = d;
                        if (!Helfer.DateiNochUnveraendert(pfad, groesse, mtime))
                        {
                            DateiInfoGeaendertMelden(id);
                            return;
                        }
                    }
                }
                // Aktualitaetspruefung fuer alle Pfade (Job-Spuren, Cache-Treffer, frische Analyse).
                if (!Helfer.DateiNochUnveraendert(pfad, groesse, mtime))
                {
                    DateiInfoGeaendertMelden(id);
                    return;
                }

                string text = DateiInfoText(fi.Name, fi.FullName, groesse, dauer, fi.CreationTime, fi.LastWriteTime, spuren, kapitel);
                string endText = text;
                string titel = Texte.InfoTitel + " — " + Path.GetFileName(pfad);
                AufUi(delegate
                {
                    if (id != _infoAnfrageId) return;
                    _infoLaeuft = false;
                    if (_schliessenBegonnen) return;
                    // Zwischenzeitlicher Datei-/Auswahlwechsel: veraltetes Ergebnis verwerfen.
                    if (!object.ReferenceEquals(_liste.SelectedItem, anfrageJob)) return;
                    DateiInfoFenster f = new DateiInfoFenster(titel, endText);
                    f.Owner = this;
                    f.ShowDialog();
                });
            }
            catch (Exception ex)
            {
                DateiInfoFehlerMelden(id, Texte.DateiInfoMeldung(ex.Message));
            }
        }

        private void StatusPruefen()
        {
            string quelle = _txtQuelle.Text.Trim();
            bool da = quelle.Length > 0 && Directory.Exists(quelle);
            SetzeStatus(da ? Texte.Verbunden(quelle) : Texte.QuellordnerFehlt, da ? Helfer.TextGrau : Helfer.Rot);
            _stRechts.Text = _laeuft ? Texte.Laeuft : Texte.Bereit;
        }

        private void OnClosing(object sender, CancelEventArgs e)
        {
            if (!_schliessenBegonnen && Application.Current != null)
            {
                // Einen offenen modalen Spurdialog nicht synchron aus OnClosing schliessen
                // (Reentranz der verschachtelten ShowDialog-Schleife): erst asynchron schliessen
                // und danach das Hauptfenster erneut schliessen. Der Dialog bricht laufende
                // Analysen ueber sein Token ab und raeumt nach Prozessende auf.
                List<SpurDialog> offeneDialoge = new List<SpurDialog>();
                foreach (Window offen in Application.Current.Windows)
                    if (offen is SpurDialog) offeneDialoge.Add((SpurDialog)offen);
                if (offeneDialoge.Count > 0)
                {
                    e.Cancel = true;
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        foreach (SpurDialog dlg in offeneDialoge)
                        {
                            try { dlg.Close(); } catch { }
                        }
                        try { Close(); } catch { }
                    }), System.Windows.Threading.DispatcherPriority.Background);
                    return;
                }
            }
            if (_schliessenBegonnen)
            {
                // Erneuter Close()-Aufruf nach der Bereinigung: erst schliessen, wenn alles beendet ist.
                if (!_analyseBereinigungFertig || _analyseBereinigungLaeuft || _laeuft || _abbruchLaeuft)
                {
                    e.Cancel = true;
                    return;
                }
                LaufKontext offen;
                lock (_laufLock) offen = _laufKontext;
                if (offen != null && !offen.IstBeendet) { e.Cancel = true; return; }
                return;
            }
            _schliessenBegonnen = true;
            _einleseId++;
            _autostartEinleseId = 0;
            _zusatzJobs.Clear();
            ScanAbbrechen();
            AudioPruefungStoppen();
            // Analyseprozesse dieser Instanz endgueltig stoppen; keine neuen Starts mehr zulassen.
            // Die Bereinigung laeuft im Hintergrund, damit die Oberflaeche nicht blockiert.
            List<Process> analysen = Helfer.ProgrammendeEinleiten();
            List<Process> audio = AudioProzesseSnapshot();
            if (analysen.Count == 0 && audio.Count == 0)
            {
                _analyseBereinigungFertig = true;
            }
            else
            {
                _analyseBereinigungFertig = false;
                AnalysenBeendenStarten(analysen, audio);
            }
            if (_laeuft)
            {
                e.Cancel = true;
                _schliessenNachAbbruch = true;
                Abbrechen();
                return;
            }
            LaufKontext kontext;
            lock (_laufLock) kontext = _laufKontext;
            if (kontext != null && !kontext.IstBeendet)
            {
                // Bereinigung laeuft noch; erst nach ihrem Abschluss schliessen.
                e.Cancel = true;
                _schliessenNachAbbruch = true;
                if (!_abbruchLaeuft)
                {
                    _abbruchLaeuft = true;
                    kontext.Abbrechen();
                    AbbruchWarten(kontext);
                }
                return;
            }
            if (!_analyseBereinigungFertig) e.Cancel = true;
        }

        // Beendet ausschliesslich die eigenen Analyseprozesse (einschliesslich Kindprozesse)
        // im Hintergrund und schliesst das Fenster erst nach vollstaendiger Bereinigung.
        private void AnalysenBeendenStarten(List<Process> helfer, List<Process> audio)
        {
            if (_analyseBereinigungLaeuft) return;
            _analyseBereinigungLaeuft = true;
            Task.Run(new Action(delegate
            {
                if (helfer == null)
                {
                    lock (Helfer.ProzessLock) helfer = new List<Process>(Helfer.Prozesse);
                    audio = AudioProzesseSnapshot();
                }
                foreach (Process p in helfer) { try { ProzessBaumBeenden(p); } catch { } }
                foreach (Process p in audio) { try { ProzessBaumBeenden(p); } catch { } }
                foreach (Process p in helfer) { try { if (!p.HasExited) p.WaitForExit(3000); } catch { } }
                foreach (Process p in audio) { try { if (!p.HasExited) p.WaitForExit(3000); } catch { } }
                bool helferLeer = Helfer.WartenAufProzesseBeendet(3000);
                bool audioFertig = true;
                foreach (Process p in audio)
                {
                    try { if (!p.HasExited) audioFertig = false; }
                    catch { }   // bereits beendet und freigegeben
                }
                bool fertig = helferLeer && audioFertig;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _analyseBereinigungLaeuft = false;
                    if (fertig)
                    {
                        _analyseBereinigungFertig = true;
                        VersuchSchliessen();
                    }
                    else
                    {
                        AnalysenBeendenStarten(null, null);
                    }
                }), System.Windows.Threading.DispatcherPriority.Background);
            }));
        }

        private void VersuchSchliessen()
        {
            if (_schliessenAbgeschlossen || !_schliessenBegonnen) return;
            if (!_analyseBereinigungFertig || _analyseBereinigungLaeuft) return;
            if (_laeuft || _abbruchLaeuft) return;
            LaufKontext kontext;
            lock (_laufLock) kontext = _laufKontext;
            if (kontext != null && !kontext.IstBeendet) return;
            Close();
        }
    }

    // Auswahldialog fuer die Spuren einer Datei (nur Stream Copy, keine Neukodierung).
    internal sealed class SpurDialog : Window
    {
        private const string Xaml = @"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='$TITEL$' Width='1170' Height='620' MinWidth='900' MinHeight='460'
        $FENSTERKOPF$
  <Window.Resources>
    $BTNSTYLE$
  </Window.Resources>
  <Grid Margin='10'>
    <Grid.RowDefinitions>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='*'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>
    <TextBlock x:Name='LblDatei' Grid.Row='0' FontWeight='Bold' Foreground='#1F2937' Margin='0,0,0,6'/>
    <Grid Grid.Row='1' Margin='0,0,0,6'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='*'/>
      </Grid.ColumnDefinitions>
      <Button x:Name='BtnHinzu' Grid.Column='0' Content='$HINZU$' Style='{StaticResource Btn}' Width='200' Height='26' Margin='0,0,6,0'/>
      <Button x:Name='BtnWeg' Grid.Column='1' Content='$WEG$' Style='{StaticResource Btn}' Width='210' Height='26' Margin='0,0,10,0'/>
      <TextBlock x:Name='LblMeldung' Grid.Column='2' VerticalAlignment='Center' TextWrapping='Wrap' Foreground='#4B5563'/>
    </Grid>
    <ListView x:Name='Liste' Grid.Row='2' BorderBrush='#D8DDE4' BorderThickness='1' Background='White'
              SelectionMode='Extended' ScrollViewer.HorizontalScrollBarVisibility='Auto'>
      <ListView.View>
        <GridView>
          <GridViewColumn Header='$AUSWAHL$' Width='50'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <CheckBox AutomationProperties.AutomationId='AuswahlCheck' IsChecked='{Binding Ausgewaehlt, Mode=TwoWay}' IsEnabled='{Binding Kompatibel}' HorizontalAlignment='Center'/>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$UTSEP$' Width='62'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <CheckBox AutomationProperties.AutomationId='UtCheck' IsChecked='{Binding Extrahieren, Mode=TwoWay}' IsEnabled='{Binding KannExtrahieren}'
                          Visibility='{Binding ExtrahierenSichtbar}' HorizontalAlignment='Center'
                          ToolTip='$UTTIP$'/>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$SPUR$' Width='165'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding Bezeichnung}' Foreground='{Binding ZeilenFarbe}' ToolTip='{Binding Bezeichnung}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$HERKUNFT$' Width='115'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding HerkunftText}' Foreground='{Binding ZeilenFarbe}' ToolTip='{Binding HerkunftText}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$SPRACHE$' Width='70'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <Grid>
                  <TextBlock Text='{Binding Sprache}' Foreground='{Binding ZeilenFarbe}' Visibility='{Binding AnzeigeSichtbar}'/>
                  <TextBox AutomationProperties.AutomationId='SpracheEdit' Text='{Binding SpracheCode, Mode=TwoWay, UpdateSourceTrigger=LostFocus}' Visibility='{Binding BearbeitenSichtbar}'
                           Height='20' Padding='2,0' BorderBrush='#C9D0D9' ToolTip='$SPRACHTIP$'/>
                </Grid>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$TITELSPALTE$' Width='95'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <Grid>
                  <TextBlock Text='{Binding Titel}' Foreground='{Binding ZeilenFarbe}' Visibility='{Binding AnzeigeSichtbar}'/>
                  <TextBox AutomationProperties.AutomationId='TitelEdit' Text='{Binding Titel, Mode=TwoWay, UpdateSourceTrigger=LostFocus}' Visibility='{Binding BearbeitenSichtbar}'
                           Height='20' Padding='2,0' BorderBrush='#C9D0D9'/>
                </Grid>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$CODEC$' Width='62'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding Codec}' Foreground='{Binding ZeilenFarbe}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$DETAILS$' Width='120'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding Details}' Foreground='{Binding ZeilenFarbe}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$STANDARD$' Width='52'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <CheckBox AutomationProperties.AutomationId='StandardCheck' IsChecked='{Binding Standard, Mode=TwoWay}' IsEnabled='{Binding Bearbeitbar}' HorizontalAlignment='Center'/>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$LAUFZEIT$' Width='68'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding DauerText}' Foreground='{Binding ZeilenFarbe}' HorizontalAlignment='Center'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$VERSATZ$' Width='70'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <Grid>
                  <TextBlock Text='-' Foreground='{Binding ZeilenFarbe}' HorizontalAlignment='Center' Visibility='{Binding AnzeigeSichtbar}'/>
                  <TextBox AutomationProperties.AutomationId='VersatzEdit' Text='{Binding VersatzText, Mode=TwoWay, UpdateSourceTrigger=LostFocus}' Visibility='{Binding BearbeitenSichtbar}'
                           Height='20' Padding='2,0' BorderBrush='#C9D0D9' ToolTip='$VERSTIP$'/>
                </Grid>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$KOMPAT$' Width='180'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding KompatibilitaetText}' Foreground='{Binding ZeilenFarbe}' TextWrapping='Wrap'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
        </GridView>
      </ListView.View>
    </ListView>
    <TextBlock x:Name='LblInfo' Grid.Row='3' Margin='0,6,0,0' TextWrapping='Wrap' Foreground='#4B5563'/>
    <TextBlock x:Name='LblHinweis' Grid.Row='4' Margin='0,6,0,0' TextWrapping='Wrap' Foreground='#B91C1C' MaxHeight='95'/>
    <StackPanel Grid.Row='5' Orientation='Horizontal' HorizontalAlignment='Right' Margin='0,8,0,0'>
      <Button x:Name='BtnAlle' Content='$ALLE$' Style='{StaticResource Btn}' Width='200' Height='28' Margin='0,0,6,0'/>
      <Button x:Name='BtnOk' Content='$OK$' Style='{StaticResource Btn}' Width='260' Height='28' Margin='0,0,6,0'/>
      <Button x:Name='BtnAbbr' Content='$ABBR$' Style='{StaticResource Btn}' Width='110' Height='28'/>
    </StackPanel>
  </Grid>
</Window>";

        private readonly List<Spur> _spuren;                 // Original des Jobs (nur bei OK ersetzt)
        private readonly ObservableCollection<Spur> _arbeit; // Arbeitskopie (Abbrechen verwirft sie)
        private readonly string _datei;
        private readonly string _ffprobe;
        private readonly string _ziel;
        private readonly int _kapitel;
        private readonly QuellschutzSitzung _schutz;
        private readonly Dictionary<string, QuellReservierung> _reserviert =
            new Dictionary<string, QuellReservierung>(StringComparer.OrdinalIgnoreCase);
        private readonly object _analyseLock = new object();
        private readonly HashSet<string> _analyseLaufend = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AudioAnalyseEintrag> _audioCache =
            new Dictionary<string, AudioAnalyseEintrag>(StringComparer.OrdinalIgnoreCase);
        private CancellationTokenSource _audioAnalyseCts;
        private bool _audioAnalyseAktiv;
        private bool _dialogGeschlossen;
        private int _audioAnalyseNeu;
        private string _audioAnalyseMeldung;
        private bool _audioAnalyseFehler;
        private Button _btnOk;
        private ListView _liste;
        private TextBlock _lblMeldung, _lblHinweis, _lblInfo;

        // Nur erfolgreiche Audioanalysen werden gespeichert (Fehler nie als Cache-Ergebnis).
        private sealed class AudioAnalyseEintrag
        {
            public long Groesse;
            public DateTime Mtime;
            public List<Spur> Spuren;
        }

        private sealed class AudioDateiErgebnis
        {
            public string Datei;
            public List<Spur> Spuren;
            public string Fehler;
            public string Meldung;
            public string LogWarnung;
        }

        public bool Bestaetigt { get; private set; }

        public SpurDialog(string datei, List<Spur> spuren, int kapitel, string ffprobe, string ziel,
            QuellschutzSitzung schutz)
        {
            _datei = datei;
            _spuren = spuren;
            _ffprobe = ffprobe;
            _ziel = ziel;
            _kapitel = kapitel;
            _schutz = schutz;

            // Arbeitskopie: Aenderungen (Auswahl, neue Spuren, Sprache/Titel/Versatz) wirken erst
            // mit OK auf den Job. Abbrechen verwirft sie vollstaendig.
            _arbeit = new ObservableCollection<Spur>();
            foreach (Spur s in spuren) _arbeit.Add(s.Kopie());

            string xaml = Xaml
                .Replace("$TITEL$", Texte.SpurenTitel)
                .Replace("$AUSWAHL$", Texte.SpalteAuswahl)
                .Replace("$SPUR$", Texte.SpalteSpur)
                .Replace("$HERKUNFT$", Texte.SpalteHerkunft)
                .Replace("$SPRACHE$", Texte.SpalteSprache)
                .Replace("$TITELSPALTE$", Texte.SpalteTitel)
                .Replace("$CODEC$", Texte.SpalteCodec)
                .Replace("$DETAILS$", Texte.SpalteDetails)
                .Replace("$STANDARD$", Texte.SpalteStandard)
                .Replace("$LAUFZEIT$", Texte.SpalteLaufzeit)
                .Replace("$VERSATZ$", Texte.SpalteVersatz)
                .Replace("$VERSTIP$", Texte.VersatzTip)
                .Replace("$SPRACHTIP$", Texte.SprachCodeTip)
                .Replace("$UTSEP$", Texte.SpalteUt)
                .Replace("$UTTIP$", Texte.UtTip)
                .Replace("$KOMPAT$", Texte.SpalteKompatibel)
                .Replace("$HINZU$", Texte.AudioHinzufuegen)
                .Replace("$WEG$", Texte.AudioEntfernen)
                .Replace("$ALLE$", Texte.AlleKompatiblen)
                .Replace("$OK$", Texte.Fortfahren)
                .Replace("$ABBR$", Texte.Abbrechen)
                .Replace("$BTNSTYLE$", XamlStil.Btn)
                .Replace("$FENSTERKOPF$", FensterStil.Kopf);

            Window w = (Window)XamlReader.Parse(xaml);
            Helfer.UebernehmeFenster(this, w);

            ((TextBlock)w.FindName("LblDatei")).Text = Path.GetFileName(datei);
            _liste = (ListView)w.FindName("Liste");
            _liste.ItemsSource = _arbeit;
            _lblMeldung = (TextBlock)w.FindName("LblMeldung");
            _lblHinweis = (TextBlock)w.FindName("LblHinweis");
            _lblInfo = (TextBlock)w.FindName("LblInfo");
            HinweisAktualisieren();

            ((Button)w.FindName("BtnAlle")).Click += delegate
            {
                foreach (Spur s in _arbeit) if (s.Kompatibel) s.Ausgewaehlt = true;
            };
            ((Button)w.FindName("BtnHinzu")).Click += delegate { AudiodateienHinzufuegen(); };
            ((Button)w.FindName("BtnWeg")).Click += delegate { SpurenEntfernen(); };
            _btnOk = (Button)w.FindName("BtnOk");
            _btnOk.Click += delegate { Fortfahren(); };
            ((Button)w.FindName("BtnAbbr")).Click += delegate
            {
                Bestaetigt = false;
                // Freigabe laufender Reservierungen erst nach tatsaechlichem Analyseende (OnClosed
                // bzw. AnalyseBeendetAufraeumen im Analyse-Task).
                Close();
            };
        }

        private void SetzeMeldung(string text, Brush farbe)
        {
            _lblMeldung.Text = text ?? "";
            _lblMeldung.Foreground = farbe;
        }

        // Hinweise (inkompatible Spuren, Kapitel) nach jeder Aenderung neu aufbauen.
        private void HinweisAktualisieren()
        {
            StringBuilder hinweis = new StringBuilder();
            foreach (Spur s in _arbeit)
                if (!s.Kompatibel) hinweis.AppendLine(s.Bezeichnung + ": " + s.Grund);
            if (_kapitel > 0) hinweis.AppendLine(Texte.KapitelHinweis(_kapitel));
            _lblHinweis.Text = hinweis.ToString();

            int videos = 0;
            foreach (Spur s in _arbeit) if (s.Typ == "video") videos++;
            _lblInfo.Text = videos > 1 ? Texte.SpurenGeltenFuerDatei : "";
        }

        // Fuehrt eine UI-Aktion aus der Hintergrundanalyse aus; echte Fehler nicht verschlucken.
        private void AufDialogUi(Action aktion)
        {
            try
            {
                if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                Dispatcher.Invoke(aktion);
            }
            catch (TaskCanceledException) { }
            catch (InvalidOperationException)
            {
                if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
                throw;
            }
        }

        // Nativer Windows-Dateidialog mit Mehrfachauswahl; Reservierung, Dateisystempruefung und
        // ffprobe-Analyse laufen vollstaendig im Hintergrund. Der Dialog bleibt bedienbar.
        private void AudiodateienHinzufuegen()
        {
            if (string.IsNullOrEmpty(_ffprobe))
            {
                SetzeMeldung(Texte.FfmpegFehlt, Helfer.Rot);
                return;
            }
            if (_audioAnalyseAktiv)
            {
                SetzeMeldung(Texte.AudioAnalyseLaeuft, Helfer.TextGrau);
                return;
            }
            using (System.Windows.Forms.OpenFileDialog d = new System.Windows.Forms.OpenFileDialog())
            {
                d.Title = Texte.AudioHinzufuegen;
                d.Filter = Texte.AudioFilter;
                d.Multiselect = true;
                d.CheckFileExists = true;
                d.CheckPathExists = true;
                string start = Path.GetDirectoryName(_datei);
                if (!string.IsNullOrEmpty(start)) d.InitialDirectory = start;
                if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

                List<string> dateien = new List<string>();
                HashSet<string> gesehen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string f in d.FileNames)
                {
                    if (string.IsNullOrEmpty(f)) continue;
                    if (gesehen.Add(Helfer.PfadSchluessel(f))) dateien.Add(f);
                }
                if (dateien.Count == 0) return;

                _audioAnalyseAktiv = true;
                _audioAnalyseNeu = 0;
                _audioAnalyseMeldung = null;
                _audioAnalyseFehler = false;
                if (_btnOk != null) _btnOk.IsEnabled = false;
                CancellationTokenSource alte = _audioAnalyseCts;
                _audioAnalyseCts = new CancellationTokenSource();
                if (alte != null) { try { alte.Cancel(); } catch { } }
                CancellationToken token = _audioAnalyseCts.Token;
                SetzeMeldung(Texte.AudioAnalyseLaeuft, Helfer.TextGrau);
                Task.Run(new Action(delegate { AudioAnalyseArbeit(dateien, token); }));
            }
        }

        // Hintergrundanalyse aller ausgewaehlten Audiodateien: reserviert vor der Analyse,
        // analysiert mit Abbruchmoeglichkeit, cached nur erfolgreiche unveraenderte Analysen und
        // meldet Ergebnisse nur an den noch offenen Dialog zurueck. Reservierungen werden erst
        // nach tatsaechlichem Task-/Prozessende freigegeben (AnalyseBeendetAufraeumen).
        private void AudioAnalyseArbeit(List<string> dateien, CancellationToken token)
        {
            try
            {
                foreach (string f in dateien)
                {
                    if (token.IsCancellationRequested) return;
                    AudioDateiErgebnis erg = new AudioDateiErgebnis();
                    erg.Datei = f;
                    try
                    {
                        if (!string.IsNullOrEmpty(_ziel) && Helfer.PfadGleich(f, _ziel))
                        {
                            erg.Meldung = Texte.AudioIstZiel(f);
                        }
                        else if (string.Equals(f, _datei, StringComparison.OrdinalIgnoreCase))
                        {
                            erg.Meldung = Texte.AudioIstQuelle;
                        }
                        else
                        {
                            QuellReservierung reservierung = null;
                            string grund = null;
                            bool schonReserviert;
                            lock (_analyseLock) { schonReserviert = _reserviert.ContainsKey(f); }
                            if (!schonReserviert)
                            {
                                reservierung = _schutz.Reserviere(f, out grund);
                                if (grund == null && token.IsCancellationRequested)
                                {
                                    if (reservierung != null) _schutz.Freigeben(reservierung);
                                    return;
                                }
                                if (grund != null)
                                {
                                    erg.Meldung = grund;
                                    erg.LogWarnung = "Audiodatei abgewiesen: " + f + ": " + grund;
                                }
                            }
                            if (grund == null)
                            {
                                lock (_analyseLock)
                                {
                                    if (_dialogGeschlossen || token.IsCancellationRequested)
                                    {
                                        if (reservierung != null) _schutz.Freigeben(reservierung);
                                        return;
                                    }
                                    if (!_reserviert.ContainsKey(f)) _reserviert[f] = reservierung;
                                    _analyseLaufend.Add(f);
                                }

                                long len; DateTime mtime;
                                bool zustand = Helfer.DateiZustand(f, out len, out mtime);
                                string key = Helfer.PfadSchluessel(f);
                                List<Spur> gefunden = null;
                                string fehler = null;
                                bool ausCache = false;
                                if (zustand)
                                {
                                    lock (_analyseLock)
                                    {
                                        AudioAnalyseEintrag ce;
                                        if (_audioCache.TryGetValue(key, out ce)
                                            && ce.Groesse == len && ce.Mtime == mtime && ce.Spuren != null)
                                        {
                                            ausCache = true;
                                            gefunden = MainWindow.KopieListe(ce.Spuren);
                                        }
                                    }
                                }
                                if (!ausCache)
                                {
                                    if (!zustand)
                                    {
                                        fehler = Texte.AudioDateiGeaendert(f);
                                    }
                                    else
                                    {
                                        gefunden = MainWindow.AnalysiereAudioDatei(_ffprobe, f, out fehler, token);
                                        if (token.IsCancellationRequested) return;
                                        if (gefunden != null)
                                        {
                                            // Datei waehrend der Analyse geaendert/verschwunden:
                                            // Ergebnis verwerfen und nicht cachen.
                                            long nachLen; DateTime nachMtime;
                                            bool nochDa = Helfer.DateiZustand(f, out nachLen, out nachMtime);
                                            if (!nochDa || nachLen != len || nachMtime != mtime)
                                            {
                                                gefunden = null;
                                                fehler = Texte.AudioDateiGeaendert(f);
                                            }
                                            else
                                            {
                                                lock (_analyseLock)
                                                {
                                                    AudioAnalyseEintrag neu = new AudioAnalyseEintrag();
                                                    neu.Groesse = len;
                                                    neu.Mtime = mtime;
                                                    neu.Spuren = MainWindow.KopieListe(gefunden);
                                                    _audioCache[key] = neu;
                                                }
                                            }
                                        }
                                    }
                                }
                                if (gefunden == null)
                                {
                                    erg.Fehler = fehler ?? Texte.AudioAnalyseFehler(f, null);
                                    erg.LogWarnung = "Audiodatei nicht uebernommen: " + f
                                        + (string.IsNullOrEmpty(fehler) ? "" : ": " + fehler);
                                }
                                else
                                {
                                    erg.Spuren = gefunden;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        erg.Fehler = Texte.AudioAnalyseFehler(f, ex.Message);
                        erg.LogWarnung = "Audiodatei nicht uebernommen: " + f + ": " + ex.Message;
                    }
                    if (token.IsCancellationRequested) return;
                    AudioDateiErgebnis fertig = erg;
                    try
                    {
                        AufDialogUi(delegate
                        {
                            if (_dialogGeschlossen || token.IsCancellationRequested) return;
                            AudioErgebnisUebernehmen(fertig);
                        });
                    }
                    catch (Exception ex)
                    {
                        // Uebernahmefehler nicht verschlucken: sichtbar melden und Analyse
                        // abschliessen, damit Fortfahren nicht dauerhaft gesperrt bleibt.
                        try
                        {
                            AufDialogUi(delegate
                            {
                                if (_dialogGeschlossen) return;
                                _audioAnalyseMeldung = Texte.AudioAnalyseFehler(f, ex.Message);
                                _audioAnalyseFehler = true;
                                Protokoll.Schreibe(ProtokollStufe.Fehler,
                                    "Audioanalyse-Ergebnis nicht uebernommen: " + ex.Message);
                            });
                        }
                        catch { }
                    }
                }
            }
            finally
            {
                try
                {
                    AufDialogUi(delegate
                    {
                        if (_dialogGeschlossen || token.IsCancellationRequested) return;
                        AudioAnalyseAbgeschlossen();
                    });
                }
                catch (Exception ex)
                {
                    try
                    {
                        AufDialogUi(delegate
                        {
                            if (_dialogGeschlossen) return;
                            _audioAnalyseAktiv = false;
                            if (_btnOk != null) _btnOk.IsEnabled = true;
                            lock (_analyseLock) { _analyseLaufend.Clear(); }
                            ReservierungenAktualisieren();
                            SetzeMeldung(Texte.AudioanalyseMeldung(ex.Message), Helfer.Rot);
                        });
                    }
                    catch { }
                }
                finally
                {
                    // Erst nach Rueckkehr der Analyse (Prozess beendet/abgewartet) und nach dem
                    // Abschluss auf dem UI-Thread: bei geschlossenem Dialog alle Reservierungen frei.
                    AnalyseBeendetAufraeumen();
                }
            }
        }

        // Laeuft im Analyse-Task, nachdem alle Analysen und Prozesse beendet sind. Bei
        // geschlossenem Dialog werden die noch vorhandenen Reservierungen freigegeben; bei
        // offenem Dialog bleiben sie fuer die uebernommenen Spuren bis zur Bestaetigung bestehen.
        private void AnalyseBeendetAufraeumen()
        {
            List<QuellReservierung> frei = null;
            lock (_analyseLock)
            {
                _analyseLaufend.Clear();
                if (!_dialogGeschlossen) return;
                if (_reserviert.Count > 0)
                {
                    frei = new List<QuellReservierung>(_reserviert.Values);
                    _reserviert.Clear();
                }
            }
            if (frei != null)
                foreach (QuellReservierung r in frei) _schutz.Freigeben(r);
        }

        // Uebernimmt ein einzelnes Analyseergebnis auf dem UI-Thread.
        private void AudioErgebnisUebernehmen(AudioDateiErgebnis erg)
        {
            if (_dialogGeschlossen) return;
            lock (_analyseLock) { _analyseLaufend.Remove(erg.Datei); }
            if (!string.IsNullOrEmpty(erg.LogWarnung))
                Protokoll.Schreibe(ProtokollStufe.Warnung, erg.LogWarnung);
            if (!string.IsNullOrEmpty(erg.Meldung))
            {
                _audioAnalyseMeldung = erg.Meldung;
                _audioAnalyseFehler = true;
            }
            if (erg.Spuren == null)
            {
                if (!string.IsNullOrEmpty(erg.Fehler))
                {
                    _audioAnalyseMeldung = erg.Fehler;
                    _audioAnalyseFehler = true;
                }
                ReservierungenAktualisieren();
                HinweisAktualisieren();
                return;
            }
            foreach (Spur s in erg.Spuren)
            {
                bool doppelt = false;
                foreach (Spur vorhanden in _arbeit)
                    if (vorhanden.Extern
                        && string.Equals(vorhanden.Datei, erg.Datei, StringComparison.OrdinalIgnoreCase)
                        && vorhanden.DateiIndex == s.DateiIndex)
                    {
                        doppelt = true;
                        break;
                    }
                if (doppelt)
                {
                    _audioAnalyseMeldung = Texte.AudioBereitsVorhanden(erg.Datei, s.Bezeichnung);
                    continue;
                }
                _arbeit.Add(s);
                _audioAnalyseNeu++;
            }
            ReservierungenAktualisieren();
            HinweisAktualisieren();
        }

        private void AudioAnalyseAbgeschlossen()
        {
            if (_dialogGeschlossen) return;
            _audioAnalyseAktiv = false;
            if (_btnOk != null) _btnOk.IsEnabled = true;
            lock (_analyseLock) { _analyseLaufend.Clear(); }
            ReservierungenAktualisieren();
            if (_audioAnalyseFehler && !string.IsNullOrEmpty(_audioAnalyseMeldung))
                SetzeMeldung(_audioAnalyseMeldung, Helfer.Rot);
            else if (_audioAnalyseNeu > 0)
                SetzeMeldung(Texte.AudioHinzugefuegt(_audioAnalyseNeu), Helfer.TextGrau);
            else if (!string.IsNullOrEmpty(_audioAnalyseMeldung))
                SetzeMeldung(_audioAnalyseMeldung, Helfer.Rot);
            else
                SetzeMeldung("", Helfer.TextGrau);
            HinweisAktualisieren();
        }

        // Entfernt ausschliesslich hinzugefuegte (externe) Spuren; Spuren der Videodatei bleiben.
        private void SpurenEntfernen()
        {
            List<Spur> weg = new List<Spur>();
            foreach (object o in _liste.SelectedItems)
            {
                Spur s = o as Spur;
                if (s != null && s.Extern && !weg.Contains(s)) weg.Add(s);
            }
            if (weg.Count == 0)
            {
                SetzeMeldung(Texte.AudioNichtsMarkiert, Helfer.Rot);
                return;
            }
            foreach (Spur s in weg) _arbeit.Remove(s);
            ReservierungenAktualisieren();
            SetzeMeldung(Texte.AudioEntfernt(weg.Count), Helfer.TextGrau);
            HinweisAktualisieren();
        }

        // Gibt Reservierungen frei, zu denen keine externe Spur mehr in der Arbeitsliste steht.
        private void ReservierungenAktualisieren()
        {
            List<string> weg = new List<string>();
            lock (_analyseLock)
            {
                foreach (string p in _reserviert.Keys)
                {
                    // Noch laufende Analysen behalten ihre Reservierung bis zum Ergebnis.
                    if (_analyseLaufend.Contains(p)) continue;
                    bool vorhanden = false;
                    foreach (Spur s in _arbeit)
                        if (s.Extern && string.Equals(s.Datei, p, StringComparison.OrdinalIgnoreCase))
                        {
                            vorhanden = true;
                            break;
                        }
                    if (!vorhanden) weg.Add(p);
                }
            }
            foreach (string p in weg)
            {
                QuellReservierung r;
                lock (_analyseLock)
                {
                    if (!_reserviert.TryGetValue(p, out r)) continue;
                    _reserviert.Remove(p);
                }
                _schutz.Freigeben(r);
            }
        }

        // Gibt alle Reservierungen frei. Nur aufrufen, wenn keine Analyse mehr aktiv ist
        // (OnClosed prueft _audioAnalyseAktiv/_analyseLaufend); laufende Analysen werden
        // ausschliesslich in AnalyseBeendetAufraeumen nach dem Prozessende freigegeben.
        private void ReservierungenFreigeben()
        {
            List<QuellReservierung> offen;
            lock (_analyseLock)
            {
                offen = new List<QuellReservierung>(_reserviert.Values);
                _reserviert.Clear();
                _analyseLaufend.Clear();
            }
            foreach (QuellReservierung r in offen) _schutz.Freigeben(r);
        }

        private void Fortfahren()
        {
            if (_dialogGeschlossen) return;
            if (_audioAnalyseAktiv)
            {
                SetzeMeldung(Texte.AudioAnalyseUnvollstaendig, Helfer.Rot);
                return;
            }
            // Zeitversatz pruefen (ganze Millisekunden, positiv oder negativ).
            foreach (Spur s in _arbeit)
            {
                if (!s.Bearbeitbar) continue;
                string t = (s.VersatzText ?? "").Trim();
                if (t.Length == 0)
                {
                    s.VersatzMs = 0;
                    continue;
                }
                int ms;
                if (!int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out ms)
                    || ms < -3600000 || ms > 3600000)
                {
                    SetzeMeldung(Texte.VersatzUngueltig(s.Bezeichnung), Helfer.Rot);
                    MeldungDialog fehler = new MeldungDialog(Title, Texte.VersatzUngueltig(s.Bezeichnung), 2);
                    fehler.Owner = this;
                    fehler.ShowDialog();
                    return;
                }
                s.VersatzMs = ms;
            }

            // Ausgewaehlte externe Dateien muessen noch vorhanden sein.
            foreach (Spur s in _arbeit)
            {
                if (!s.Extern || !s.Ausgewaehlt) continue;
                if (!File.Exists(s.Datei))
                {
                    SetzeMeldung(Texte.ExternFehlt(s.Datei), Helfer.Rot);
                    MeldungDialog fehler = new MeldungDialog(Title, Texte.ExternFehlt(s.Datei), 2);
                    fehler.Owner = this;
                    fehler.ShowDialog();
                    return;
                }
            }

            // Quellenschutz auch fuer (noch) nicht ausgewaehlte hinzugefuegte Dateien: die
            // Zieldatei des Jobs darf keine dieser Dateien sein.
            if (!string.IsNullOrEmpty(_ziel))
            {
                foreach (Spur s in _arbeit)
                {
                    if (!s.Extern) continue;
                    if (Helfer.PfadGleich(s.Datei, _ziel))
                    {
                        string text = Texte.AudioIstZiel(s.Datei);
                        SetzeMeldung(text, Helfer.Rot);
                        MeldungDialog fehler = new MeldungDialog(Title, text, 2);
                        fehler.Owner = this;
                        fehler.ShowDialog();
                        return;
                    }
                }
            }

            bool hatVideo = false;
            List<string> entfaellt = new List<string>();
            foreach (Spur s in _arbeit)
            {
                if (s.Typ == "video" && s.Ausgewaehlt) hatVideo = true;
                if (!s.Ausgewaehlt)
                    entfaellt.Add(s.Bezeichnung + " (" + (s.Kompatibel ? Texte.Abgewaehlt : s.Grund) + ")");
            }
            if (!hatVideo)
            {
                MeldungDialog hinweis = new MeldungDialog(Title, Texte.MindestensEinVideo, 2);
                hinweis.Owner = this;
                hinweis.ShowDialog();
                return;
            }
            if (entfaellt.Count > 0)
            {
                MeldungDialog frage = new MeldungDialog(Title,
                    Texte.EntfaelltFrage(string.Join("\n", entfaellt.ToArray())), 0);
                frage.Owner = this;
                frage.ShowDialog();
                if (!frage.Bestaetigt) return;
            }

            // Erst jetzt die bestaetigte Auswahl auf den Job uebernehmen. Nur Reservierungen
            // ausgewaehlter externer Spuren gehen in den laufenden Laufschutz ueber; abgewaehlte
            // werden freigegeben und bleiben nicht dauerhaft gesperrt.
            List<QuellReservierung> uebernehmen = new List<QuellReservierung>();
            List<QuellReservierung> freigeben = new List<QuellReservierung>();
            lock (_analyseLock)
            {
                foreach (KeyValuePair<string, QuellReservierung> eintrag in _reserviert)
                {
                    bool verwendet = false;
                    foreach (Spur s in _arbeit)
                    {
                        if (s.Extern && s.Ausgewaehlt
                            && string.Equals(s.Datei, eintrag.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            verwendet = true;
                            break;
                        }
                    }
                    if (verwendet) uebernehmen.Add(eintrag.Value);
                    else freigeben.Add(eintrag.Value);
                }
                _reserviert.Clear();
            }
            foreach (QuellReservierung r in uebernehmen) _schutz.Uebernehmen(r);
            foreach (QuellReservierung r in freigeben) _schutz.Freigeben(r);
            _spuren.Clear();
            foreach (Spur s in _arbeit) _spuren.Add(s);
            Bestaetigt = true;
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            // Schliessen beendet die Annahme spaeterer Ergebnisse. Laufende Analysen werden ueber
            // das Token abgebrochen; ihre Reservierungen bleiben wirksam, bis der Analyse-Task
            // Prozessende und Aufraeumen abgeschlossen hat (AnalyseBeendetAufraeumen). Nur wenn
            // keine Analyse mehr aktiv ist, werden Reservierungen hier sofort freigegeben.
            bool analysenAktiv;
            CancellationTokenSource cts;
            lock (_analyseLock)
            {
                _dialogGeschlossen = true;
                analysenAktiv = _audioAnalyseAktiv || _analyseLaufend.Count > 0;
                cts = _audioAnalyseCts;
                _audioAnalyseCts = null;
            }
            if (cts != null)
            {
                try { cts.Cancel(); } catch { }
            }
            if (!analysenAktiv) ReservierungenFreigeben();
            base.OnClosed(e);
        }
    }

    // Frage-/Hinweisfenster im Stil des Hauptfensters (abgerundete Buttons, gleiche Farben).
    internal sealed class MeldungDialog : Window
    {
        private const string Xaml = @"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='$TITEL$' Width='470' SizeToContent='Height' ResizeMode='NoResize'
        WindowStartupLocation='CenterOwner' ShowInTaskbar='False' FontFamily='Segoe UI' FontSize='12'
        Background='#FAFBFD' UseLayoutRounding='True' SnapsToDevicePixels='True'>
  <Window.Resources>
    $BTNSTYLE$
  </Window.Resources>
  <Grid Margin='18'>
    <Grid.RowDefinitions>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>
    <TextBlock x:Name='LblText' TextWrapping='Wrap' Foreground='#1F2937' FontSize='13' LineHeight='19'/>
    <StackPanel Grid.Row='1' Orientation='Horizontal' HorizontalAlignment='Right' Margin='0,18,0,0'>
      <Button x:Name='BtnJa' Content='$JA$' Style='{StaticResource Btn}' Width='110' Margin='0,0,8,0'/>
      <Button x:Name='BtnNein' Content='$NEIN$' Style='{StaticResource Btn}' Width='110' Margin='0,0,8,0'/>
      <Button x:Name='BtnOk' Content='$OK$' Style='{StaticResource Btn}' Width='110'/>
      <Button x:Name='BtnAbbr' Content='$ABBR$' Style='{StaticResource Btn}' Width='120'/>
    </StackPanel>
  </Grid>
</Window>";

        public bool Bestaetigt { get; private set; }
        public bool Abgebrochen { get; private set; }

        // modus: 0 = Ja/Nein, 1 = Ja/Nein/Abbrechen, 2 = OK
        public MeldungDialog(string titel, string text, int modus)
        {
            string xaml = Xaml
                .Replace("$TITEL$", titel)
                .Replace("$JA$", Texte.Ja)
                .Replace("$NEIN$", Texte.Nein)
                .Replace("$OK$", Texte.Ok)
                .Replace("$ABBR$", Texte.Abbrechen)
                .Replace("$BTNSTYLE$", XamlStil.Btn)
                .Replace("$FENSTERKOPF$", FensterStil.Kopf);

            Window w = (Window)XamlReader.Parse(xaml);
            Helfer.UebernehmeFenster(this, w);
            Icon = Helfer.Logo();

            ((TextBlock)w.FindName("LblText")).Text = text;

            Button ja = (Button)w.FindName("BtnJa");
            Button nein = (Button)w.FindName("BtnNein");
            Button ok = (Button)w.FindName("BtnOk");
            Button abbr = (Button)w.FindName("BtnAbbr");

            ja.Visibility = modus == 2 ? Visibility.Collapsed : Visibility.Visible;
            nein.Visibility = modus == 2 ? Visibility.Collapsed : Visibility.Visible;
            ok.Visibility = modus == 2 ? Visibility.Visible : Visibility.Collapsed;
            abbr.Visibility = modus == 1 ? Visibility.Visible : Visibility.Collapsed;

            ja.Click += delegate { Bestaetigt = true; Close(); };
            nein.Click += delegate { Bestaetigt = false; Close(); };
            ok.Click += delegate { Bestaetigt = true; Close(); };
            abbr.Click += delegate { Abgebrochen = true; Close(); };
        }


    }

    // Programmprotokoll im Ordner log neben der EXE (portable), eine Datei je Sitzung, Aufbewahrung
    // 20 Dateien / 5 MB; zusaetzlich ein Ringpuffer fuer das Protokollfenster.
    internal enum ProtokollStufe { Info, Erfolg, Warnung, Fehler }

    internal sealed class ProtokollZeile
    {
        public DateTime Zeit;
        public ProtokollStufe Stufe;
        public string Text;

        public Color Farbe()
        {
            switch (Stufe)
            {
                case ProtokollStufe.Erfolg: return Color.FromRgb(0x15, 0x80, 0x3D);
                case ProtokollStufe.Warnung: return Color.FromRgb(0xB4, 0x53, 0x09);
                case ProtokollStufe.Fehler: return Color.FromRgb(0xB9, 0x1C, 0x1C);
                default: return Color.FromRgb(0x37, 0x41, 0x51);
            }
        }

        public string Kuerzel()
        {
            switch (Stufe)
            {
                case ProtokollStufe.Erfolg: return "OK    ";
                case ProtokollStufe.Warnung: return "WARN  ";
                case ProtokollStufe.Fehler: return "FEHLER";
                default: return "INFO  ";
            }
        }

        public string AlsZeile()
        {
            return Zeit.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  "
                + Kuerzel() + "  " + Text;
        }
    }

    internal static class Protokoll
    {
#if KLEINES_LOG
        private const int MaxBytes = 4 * 1024;           // Testbuild: kleine Grenze
        private const int MaxDateien = 6;                // Testbuild: kleine Aufbewahrung
#else
        private const int MaxBytes = 5 * 1024 * 1024;    // je Datei
        private const int MaxDateien = 20;               // gesamt im Ordner log
#endif
        private const int PufferGroesse = 2000;          // Zeilen im Fenster
        // Grenzen des Dateipuffers (noch nicht gespeicherte Zeilen): hoechstens 5000 Zeilen und
        // etwa 4 Mio. gezaehlte Zeichen. Aeltere Zeilen werden verworfen und beim Speichern
        // ausdruecklich als fehlend gekennzeichnet; der Speicherbedarf bleibt damit begrenzt.
        private const int DateiPufferGroesse = 5000;
        private const int DateiPufferMaxZeichen = 4 * 1024 * 1024;
        private const int ZeilenOverhead = 40;           // Zeitstempel/Stufe/Newline je Zeile

        private static readonly object Sperre = new object();
        private static readonly List<ProtokollZeile> Puffer = new List<ProtokollZeile>();
        // Noch nicht in eine Logdatei geschriebene Zeilen. Getrennt vom Fensterpuffer, damit die
        // Logdatei auch bei mehr als PufferGroesse Zeilen je Lauf vollstaendig bleibt; mengen-
        // und zeichenmaessig begrenzt. DateiVerworfen zaehlt die seit dem letzten erfolgreichen
        // Speichern verdraengten Zeilen.
        private static List<ProtokollZeile> DateiPuffer = new List<ProtokollZeile>();
        private static int DateiPufferZeichen;
        private static int DateiVerworfen;

        public static event Action<ProtokollZeile> NeueZeile;

        public static List<ProtokollZeile> Alle()
        {
            lock (Sperre) { return new List<ProtokollZeile>(Puffer); }
        }

        // Eine Sitzung beginnt: nur der Puffer wird gefuehrt, Dateien entstehen beim Abschluss.
        public static void Starten()
        {
            lock (Sperre)
            {
                Puffer.Clear();
                DateiPuffer = new List<ProtokollZeile>();
                DateiPufferZeichen = 0;
                DateiVerworfen = 0;
            }
        }

        // Programmende: nur festhalten; Dateien entstehen beim Abschluss eines Laufs.
        public static void Beenden()
        {
            Schreibe(ProtokollStufe.Info, "Programm beendet");
        }

        public static void Schreibe(ProtokollStufe stufe, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            ProtokollZeile z = new ProtokollZeile();
            z.Zeit = DateTime.Now;
            z.Stufe = stufe;
            z.Text = text;

            lock (Sperre)
            {
                Puffer.Add(z);
                if (Puffer.Count > PufferGroesse)
                {
                    int weg = Puffer.Count - PufferGroesse;
                    Puffer.RemoveRange(0, weg);
                }
                DateiPuffer.Add(z);
                DateiPufferZeichen += ZeilenGroesse(z);
                DateiPufferKuerzen();
            }

            Action<ProtokollZeile> neu = NeueZeile;
            if (neu != null) neu(z);
        }

        // Grobe Speichergroesse einer Zeile (Text + Zeitstempel/Stufe/Newline in der Datei).
        private static int ZeilenGroesse(ProtokollZeile z)
        {
            if (z == null) return 0;
            return (z.Text == null ? 0 : z.Text.Length) + ZeilenOverhead;
        }

        // Haelt den Dateipuffer innerhalb seiner Grenzen; verworfene Zeilen bleiben gezaehlt
        // und werden beim naechsten erfolgreichen Speichern in der Logdatei gekennzeichnet.
        // Aufruf nur unter Sperre.
        private static void DateiPufferKuerzen()
        {
            while (DateiPuffer.Count > 0 && (DateiPuffer.Count > DateiPufferGroesse || DateiPufferZeichen > DateiPufferMaxZeichen))
            {
                DateiPufferZeichen -= ZeilenGroesse(DateiPuffer[0]);
                DateiPuffer.RemoveAt(0);
                DateiVerworfen++;
            }
            if (DateiPufferZeichen < 0) DateiPufferZeichen = 0;
        }

        // Stellt nicht geschriebene Zeilen wieder vor die inzwischen angekommenen Zeilen und
        // begrenzt erneut; verworfene Zeilen bleiben gezaehlt. Aufruf nur unter Sperre.
        private static void DateiPufferZurueckfuehren(List<ProtokollZeile> zeilen, int verworfen)
        {
            if (zeilen != null && zeilen.Count > 0)
            {
                DateiPuffer.InsertRange(0, zeilen);
                foreach (ProtokollZeile z in zeilen) DateiPufferZeichen += ZeilenGroesse(z);
            }
            DateiVerworfen += verworfen;
            DateiPufferKuerzen();
        }

        // Nach einem abgeschlossenen Lauf: den Puffer als Logdatei im Ordner "log" neben die EXE
        // schreiben (Vorgabe des Nutzers vom 2026-11-29).
        // Name mit Abschlusszeit; vorhandene Dateien werden nie ueberschrieben.
        public static string Speichern()
        {
            lock (Sperre)
            {
                if (DateiPuffer.Count == 0 && DateiVerworfen == 0) return null;
            }

            string basis = Helfer.ProgrammOrdner();
            if (string.IsNullOrEmpty(basis))
            {
                Schreibe(ProtokollStufe.Warnung, Texte.ProtokollNichtSpeicherbar("", Texte.ProgrammordnerUnbekannt));
                return null;
            }
            string ordner = Path.Combine(basis, "log");
            string stamm = "mkv2mp4_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string ergebnis = null;

            // Puffer einfrieren: Zeilen, die waehrend des Schreibens dazukommen, landen in einer
            // neuen Liste. Bei einem Schreibfehler kommen die eingefrorenen Zeilen wieder nach
            // vorn; der Speicher waechst auch bei wiederholten Fehlern nicht ueber die Grenze.
            List<ProtokollZeile> zeilen;
            int verworfen;
            lock (Sperre)
            {
                zeilen = DateiPuffer;
                DateiPuffer = new List<ProtokollZeile>();
                DateiPufferZeichen = 0;
                verworfen = DateiVerworfen;
                DateiVerworfen = 0;
            }
            if (verworfen > 0)
            {
                // Unvermeidbar verworfene Zeilen ausdruecklich in der Logdatei kennzeichnen.
                ProtokollZeile hinweis = new ProtokollZeile();
                hinweis.Zeit = DateTime.Now;
                hinweis.Stufe = ProtokollStufe.Warnung;
                hinweis.Text = "Protokoll gekuerzt: " + verworfen + " aeltere Zeile(n) nicht gespeichert (Puffergrenze "
                    + DateiPufferGroesse + " Zeilen / " + (DateiPufferMaxZeichen / (1024 * 1024)) + " MB).";
                zeilen.Insert(0, hinweis);
            }
            bool geschrieben = false;
            try
            {
                if (!Directory.Exists(ordner)) Directory.CreateDirectory(ordner);
                int teil = 1;
                int index = 0;
                while (index < zeilen.Count)
                {
                    string name = stamm + (teil > 1 ? "_teil" + teil : "") + ".log";
                    StringBuilder block = new StringBuilder();
                    int bytes = 0;
                    while (index < zeilen.Count)
                    {
                        string zeile = zeilen[index].AlsZeile() + Environment.NewLine;
                        int laenge = Encoding.UTF8.GetByteCount(zeile);
                        if (bytes > 0 && bytes + laenge > MaxBytes) break;
                        block.Append(zeile);
                        bytes += laenge;
                        index++;
                    }
                    string pfad = SchreibeEindeutig(ordner, name, block.ToString());
                    if (ergebnis == null) ergebnis = pfad;
                    if (index < zeilen.Count) teil++;
                }
                Aufraeumen(ordner, ergebnis);
                geschrieben = true;
                // Bestaetigung nur anzeigen, nicht in den Puffer: sonst entstuenden beim
                // naechsten Abschluss leere Folgedateien.
                ProtokollZeile z = new ProtokollZeile();
                z.Zeit = DateTime.Now;
                z.Stufe = ProtokollStufe.Erfolg;
                z.Text = "Protokoll gespeichert: " + ergebnis;
                Action<ProtokollZeile> neu = NeueZeile;
                if (neu != null) neu(z);
                return ergebnis;
            }
            catch (Exception ex)
            {
                Schreibe(ProtokollStufe.Warnung, Texte.ProtokollNichtSpeicherbar(ordner, ex.Message));
                return null;
            }
            finally
            {
                if (!geschrieben)
                {
                    lock (Sperre) { DateiPufferZurueckfuehren(zeilen, verworfen); }
                }
            }
        }

        // Vollstaendige ffmpeg-Ausgabe einer fehlgeschlagenen Umwandlung als Analysedatei im
        // Ordner log ablegen (neben dem Protokoll, keine temporaeren Dateien). Schreibfehler
        // werden im Fensterprotokoll gemeldet, nie still verschluckt.
        public static string SpeichereFfmpegAusgabe(string dateiname, string ausgabe)
        {
            if (string.IsNullOrEmpty(ausgabe)) return null;
            string ordner = null;
            try
            {
                string basis = Helfer.ProgrammOrdner();
                if (string.IsNullOrEmpty(basis))
                {
                    Schreibe(ProtokollStufe.Warnung, Texte.DiagnoseNichtSpeicherbar("", Texte.ProgrammordnerUnbekannt));
                    return null;
                }
                ordner = Path.Combine(basis, "log");
                if (!Directory.Exists(ordner)) Directory.CreateDirectory(ordner);
                StringBuilder sauber = new StringBuilder();
                foreach (char c in (dateiname ?? "datei"))
                {
                    if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.') sauber.Append(c);
                    else sauber.Append('_');
                }
                // Namensanteil begrenzen, damit der Pfad (log\ + Datum + Name) auch bei sehr
                // langen Videodateinamen nicht die Pfadlaenge sprengt und die Diagnose scheitert.
                if (sauber.Length > 48) sauber.Length = 48;
                // Groessenbegrenzung je Datei: hoechstens 5 MB UTF-8, mit eindeutigem Hinweis.
                const int MaxDiagBytes = 5 * 1024 * 1024;
                string text = ausgabe;
                string hinweis = "\n... (Diagnose gekuerzt: maximal 5 MB je Datei)";
                if (Encoding.UTF8.GetByteCount(text) > MaxDiagBytes)
                {
                    int unten = 0, oben = text.Length;
                    while (unten < oben)
                    {
                        int mitte = (unten + oben + 1) / 2;
                        if (Encoding.UTF8.GetByteCount(text.Substring(0, mitte)) + Encoding.UTF8.GetByteCount(hinweis) <= MaxDiagBytes)
                            unten = mitte;
                        else oben = mitte - 1;
                    }
                    text = text.Substring(0, unten) + hinweis;
                }
                string name = "ffmpeg_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + "_" + sauber + ".txt";
                string pfad = SchreibeEindeutig(ordner, name, text);
                return pfad;
            }
            catch (Exception ex)
            {
                Schreibe(ProtokollStufe.Warnung, Texte.DiagnoseNichtSpeicherbar(ordner ?? "", ex.Message));
                return null;
            }
        }

        // CreateNew ist atomar: vorhandene Dateien werden nie ueberschrieben, gleichzeitig
        // speichernde Instanzen bekommen automatisch _2, _3 ...
        private static string SchreibeEindeutig(string ordner, string name, string inhalt)
        {
            string endung = name.Length > 4 ? name.Substring(name.Length - 4) : "";
            string stamm = name.Length > 4 ? name.Substring(0, name.Length - 4) : name;
            int nummer = 1;
            while (true)
            {
                string kandidat = Path.Combine(ordner, nummer == 1 ? name : stamm + "_" + nummer + endung);
                try
                {
                    using (FileStream fs = new FileStream(kandidat, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                    using (StreamWriter w = new StreamWriter(fs, new UTF8Encoding(false)))
                        w.Write(inhalt);
                    return kandidat;
                }
                catch (IOException)
                {
                    if (nummer >= 1000) throw;
                    nummer++;
                }
            }
        }

        // Aufbewahrung: nur eigene Dateien, hoechstens 20, aelteste zuerst; die neue bleibt.
        private static void Aufraeumen(string ordner, string neu)
        {
            // Regulaere Logdateien (mkv2mp4_*.log) begrenzen.
            try
            {
                List<string> eigene = new List<string>();
                foreach (string p in Directory.GetFiles(ordner, "mkv2mp4_*.log"))
                {
                    if (string.Equals(p, neu, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!Path.GetFileName(p).StartsWith("mkv2mp4_", StringComparison.OrdinalIgnoreCase)) continue;
                    eigene.Add(p);
                }
                if (eigene.Count > MaxDateien - 1)
                {
                    eigene.Sort(delegate(string a, string b)
                    {
                        return File.GetLastWriteTime(a).CompareTo(File.GetLastWriteTime(b));
                    });
                    while (eigene.Count > MaxDateien - 1)
                    {
                        string alt = eigene[0];
                        try { File.Delete(alt); }
                        catch (Exception ex)
                        {
                            Schreibe(ProtokollStufe.Warnung, "Altes Protokoll nicht entfernt (" + Path.GetFileName(alt) + "): " + ex.Message);
                        }
                        eigene.RemoveAt(0);
                    }
                }
            }
            catch (Exception ex)
            {
                Schreibe(ProtokollStufe.Warnung, "Protokollaufbewahrung fehlgeschlagen: " + ex.Message);
            }

            // FFmpeg-Diagnosedateien (ffmpeg_*.txt) unabhaengig davon begrenzen (hoechstens 20).
            try
            {
                List<string> diag = new List<string>();
                foreach (string p in Directory.GetFiles(ordner, "ffmpeg_*.txt"))
                    if (Path.GetFileName(p).StartsWith("ffmpeg_", StringComparison.OrdinalIgnoreCase)) diag.Add(p);
                if (diag.Count > 20)
                {
                    diag.Sort(delegate(string a, string b)
                    {
                        return File.GetLastWriteTime(a).CompareTo(File.GetLastWriteTime(b));
                    });
                    while (diag.Count > 20)
                    {
                        try { File.Delete(diag[0]); }
                        catch (Exception ex)
                        {
                            Schreibe(ProtokollStufe.Warnung, "Alte Diagnosedatei nicht entfernt (" + Path.GetFileName(diag[0]) + "): " + ex.Message);
                        }
                        diag.RemoveAt(0);
                    }
                }
            }
            catch (Exception ex)
            {
                Schreibe(ProtokollStufe.Warnung, "Diagnoseaufbewahrung fehlgeschlagen: " + ex.Message);
            }
        }
    }

    // Eigenes Fenster fuer das Protokoll: zeigt ausschliesslich den aktuellen Lauf,
    // Kopieren, Speichern, Schliessen.
    internal sealed class ProtokollFenster : Window
    {
        private const string Xaml = @"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='$TITEL$' Width='920' Height='580' MinWidth='640' MinHeight='360'
        $FENSTERKOPF$
  <Window.Resources>
    $BTNSTYLE$
  </Window.Resources>
  <Grid Margin='10'>
    <Grid.RowDefinitions>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='*'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>
    <TextBlock x:Name='LblPfad' Grid.Row='0' Margin='0,0,0,6' Foreground='#4B5563'
               TextTrimming='CharacterEllipsis'/>
    <RichTextBox x:Name='TxtLog' Grid.Row='1' IsReadOnly='True' BorderBrush='#D8DDE4' BorderThickness='1'
                 Background='White' FontFamily='Consolas' FontSize='11' VerticalScrollBarVisibility='Auto'
                 HorizontalScrollBarVisibility='Auto' IsDocumentEnabled='False'/>
    <StackPanel Grid.Row='2' Orientation='Horizontal' HorizontalAlignment='Right' Margin='0,8,0,0'>
      <Button x:Name='BtnKopieren' Content='$KOPIEREN$' Style='{StaticResource Btn}' Margin='0,0,6,0'/>
      <Button x:Name='BtnSpeichern' Content='$SPEICHERN$' Style='{StaticResource Btn}' Margin='0,0,6,0'/>
      <Button x:Name='BtnSchliessen' Content='$SCHLIESSEN$' Style='{StaticResource Btn}'/>
    </StackPanel>
  </Grid>
</Window>";

        private readonly RichTextBox _text;
        private readonly TextBlock _pfad;

        public ProtokollFenster()
        {
            string xaml = Xaml
                .Replace("$TITEL$", Texte.ProtokollTitel)
                .Replace("$BTNSTYLE$", XamlStil.Btn)
                .Replace("$FENSTERKOPF$", FensterStil.Kopf)
                .Replace("$KOPIEREN$", Texte.Kopieren)
                .Replace("$SPEICHERN$", Texte.Speichern)
                .Replace("$SCHLIESSEN$", Texte.Schliessen);

            Window w = (Window)XamlReader.Parse(xaml);
            Helfer.UebernehmeFenster(this, w);
            Icon = Helfer.Logo();

            _text = (RichTextBox)w.FindName("TxtLog");
            _pfad = (TextBlock)w.FindName("LblPfad");
            _text.Document.Blocks.Clear();
            _pfad.Text = Texte.ProtokollHinweis;

            ((Button)w.FindName("BtnKopieren")).Click += delegate { Kopieren(); };
            ((Button)w.FindName("BtnSpeichern")).Click += delegate { Speichern(); };
            ((Button)w.FindName("BtnSchliessen")).Click += delegate { Close(); };

            foreach (ProtokollZeile z in Protokoll.Alle()) Anhaengen(z);
        }

        public void Anhaengen(ProtokollZeile z)
        {
            Run lauf = new Run(z.AlsZeile());
            lauf.Foreground = new SolidColorBrush(z.Farbe());
            Paragraph absatz = new Paragraph(lauf);
            absatz.Margin = new Thickness(0);
            absatz.LineHeight = 15;
            _text.Document.Blocks.Add(absatz);
            _text.ScrollToEnd();
        }

        private string Inhalt()
        {
            TextRange bereich = new TextRange(_text.Document.ContentStart, _text.Document.ContentEnd);
            return bereich.Text;
        }

        private void Kopieren()
        {
            try { Clipboard.SetText(Inhalt()); } catch { }
        }

        private void Speichern()
        {
            Microsoft.Win32.SaveFileDialog d = new Microsoft.Win32.SaveFileDialog();
            d.Title = Texte.SpeicherDialog;
            d.Filter = Texte.ProtokollFilter;
            d.FileName = "mkv2mp4_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".log";
            if (d.ShowDialog(this) != true) return;
            try
            {
                File.WriteAllText(d.FileName, Inhalt(), new UTF8Encoding(true));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Texte.ProtokollTitel);
            }
        }
    }

    // Kompaktes Fenster mit den Dateiinformationen (Text, kopierbar).
    internal sealed class DateiInfoFenster : Window
    {
        private const string Xaml = @"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='$TITEL$' Width='760' Height='520' MinWidth='560' MinHeight='340'
        $FENSTERKOPF$
  <Window.Resources>
    $BTNSTYLE$
  </Window.Resources>
  <Grid Margin='10'>
    <Grid.RowDefinitions>
      <RowDefinition Height='*'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>
    <TextBox x:Name='TxtInfo' Grid.Row='0' IsReadOnly='True' BorderBrush='#D8DDE4' BorderThickness='1'
             Background='White' FontFamily='Consolas' FontSize='11' AcceptsReturn='True' TextWrapping='NoWrap'
             VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Auto'/>
    <Button x:Name='BtnSchliessen' Grid.Row='1' Content='$SCHLIESSEN$' Style='{StaticResource Btn}'
            HorizontalAlignment='Right' Margin='0,8,0,0'/>
  </Grid>
</Window>";

        public DateiInfoFenster(string titel, string inhalt)
        {
            string xaml = Xaml
                .Replace("$TITEL$", titel)
                .Replace("$BTNSTYLE$", XamlStil.Btn)
                .Replace("$FENSTERKOPF$", FensterStil.Kopf)
                .Replace("$SCHLIESSEN$", Texte.Schliessen);

            Window w = (Window)XamlReader.Parse(xaml);
            Helfer.UebernehmeFenster(this, w);
            Icon = Helfer.Logo();
            ((TextBox)w.FindName("TxtInfo")).Text = inhalt;
            ((Button)w.FindName("BtnSchliessen")).Click += delegate { Close(); };
        }
    }

    // Optionales Diagnoseprotokoll fuer Drag & Drop, nur mit Kommandozeile -dndlog aktiv.
    // Schreibt sofort (nicht erst nach einem Lauf) nach log\dnd_diagnose.log im Programmordner.
    internal static class DndDiagnose
    {
        public static volatile bool Aktiv;
        private static readonly object Sperre = new object();

        public static void Schreibe(string text)
        {
            if (!Aktiv || string.IsNullOrEmpty(text)) return;
            try
            {
                string basis = Helfer.ProgrammOrdner();
                if (string.IsNullOrEmpty(basis)) return;
                string ordner = Path.Combine(basis, "log");
                lock (Sperre)
                {
                    Directory.CreateDirectory(ordner);
                    string zeile = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                        + " [" + Process.GetCurrentProcess().Id + "] " + text + Environment.NewLine;
                    File.AppendAllText(Path.Combine(ordner, "dnd_diagnose.log"), zeile, new UTF8Encoding(false));
                }
            }
            catch { }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            string quelle = null;
            bool autostart = false;
            bool? ueberschreiben = null;
            bool alleSpuren = false;
            string dateienArg = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-autostart", StringComparison.OrdinalIgnoreCase)) autostart = true;
                else if (string.Equals(args[i], "-quelle", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) quelle = args[++i];
                else if (string.Equals(args[i], "-ueberschreiben", StringComparison.OrdinalIgnoreCase)) ueberschreiben = true;
                else if (string.Equals(args[i], "-behalten", StringComparison.OrdinalIgnoreCase)) ueberschreiben = false;
                else if (string.Equals(args[i], "-alle", StringComparison.OrdinalIgnoreCase)) alleSpuren = true;
                else if (string.Equals(args[i], "-dateien", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) dateienArg = args[++i];
                else if (string.Equals(args[i], "-sprache", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) Texte.Setze(args[++i]);
                else if (string.Equals(args[i], "-dndlog", StringComparison.OrdinalIgnoreCase)) DndDiagnose.Aktiv = true;
            }

            try
            {
                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);

                Application app = new Application();
                Protokoll.Starten();
                Protokoll.Schreibe(ProtokollStufe.Info, "Programm gestartet, Version " + Helfer.ProgrammVersion());
                string[] dateien = null;
            if (!string.IsNullOrEmpty(dateienArg))
                dateien = ZerlegeDateien(dateienArg);
            app.Run(new MainWindow(quelle, autostart, ueberschreiben, alleSpuren, dateien));
                Protokoll.Beenden();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "mkv2mp4");
            }
        }

        // "-dateien" nimmt einen einzelnen Pfad oder mehrere durch ';' getrennte Pfade.
        // Ein Semikolon ist in Windows-Dateinamen erlaubt: Existiert das ganze Argument als
        // Datei oder Ordner, wird es nicht getrennt; sonst gilt die bisherige Trennung an ';'.
        internal static string[] ZerlegeDateien(string arg)
        {
            if (string.IsNullOrEmpty(arg)) return null;
            bool existiert;
            try { existiert = File.Exists(arg) || Directory.Exists(arg); } catch { existiert = false; }
            if (existiert) return new string[] { arg };
            return arg.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
