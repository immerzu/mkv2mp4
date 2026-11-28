using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace Mkv2Mp4
{
    internal enum JobStatus { Wartet, Bereit, Aktiv, Pruefung, Fertig, Fehler, Vorhanden, Abgebrochen, Auswahl }

    // Eine Spur der Quelldatei mit Kompatibilitaetsbewertung fuer MP4.
    internal sealed class Spur : INotifyPropertyChanged
    {
        private bool _ausgewaehlt;

        public string Typ { get; set; }          // video, audio, subtitle, attachment, data
        public int TypNr { get; set; }           // Index innerhalb des Typs (0,1,2 ...)
        public string Bezeichnung { get; set; }  // "Video 1", "Audio 2", "Untertitel 1"
        public string Codec { get; set; }
        public string Details { get; set; }      // Auflösung/FPS bzw. Kanäle/Bitrate
        public string Sprache { get; set; }      // z. B. "Deutsch"; "-" wenn unbekannt
        public string Titel { get; set; }
        public bool Standard { get; set; }
        public bool Kompatibel { get; set; }
        public bool Ignorierbar { get; set; }   // technischer Zusatzstrom (z. B. timed_id3), blockiert nicht
        public string Grund { get; set; }        // bei inkompatibel: konkreter Grund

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
            get { return Kompatibel ? "Kompatibel" : "Inkompatibel: " + Grund; }
        }

        public Brush ZeilenFarbe
        {
            get { return Kompatibel ? Helfer.Text : Helfer.Rot; }
        }

        public event PropertyChangedEventHandler PropertyChanged;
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
        public static string MkvKopf { get { return Header("MKV – Quelldateien", "MKV – source files"); } }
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
        public static string DateienWaehlen { get { return W("MKV-Dateien auswählen", "Select MKV files"); } }
        public static string MkvFilter { get { return W("MKV-Dateien (*.mkv)|*.mkv|Alle Dateien (*.*)|*.*", "MKV files (*.mkv)|*.mkv|All files (*.*)|*.*"); } }
        public static string Hinzugefuegt(int n) { return De ? n + " Datei(en) hinzugefügt." : n + " file(s) added."; }
        public static string NichtsHinzugefuegt { get { return W("Keine neuen Dateien hinzugefügt.", "No new files added."); } }

        public static string QuellordnerFehlt { get { return W("Quellordner nicht erreichbar.", "Source folder not reachable."); } }
        public static string EinleseFehler(string msg) { return W("Fehler beim Einlesen: ", "Scan error: ") + msg; }
        public static string KeineMkv { get { return W("Keine MKV-Dateien gefunden.", "No MKV files found."); } }
        public static string Eingelesen(int n) { return De ? n + " MKV-Datei(en) eingelesen." : n + " MKV file(s) loaded."; }

        // Kopf-/Titelleisten-Zaehler, z. B. "5 MKV-Dateien eingelesen - 3 MP4-Dateien umgewandelt".
        public static string Zaehler(int mkv, int mp4)
        {
            if (De)
                return (mkv == 1 ? "1 MKV-Datei eingelesen" : mkv + " MKV-Dateien eingelesen")
                     + " - "
                     + (mp4 == 1 ? "1 MP4-Datei umgewandelt" : mp4 + " MP4-Dateien umgewandelt");
            return (mkv == 1 ? "1 MKV file loaded" : mkv + " MKV files loaded")
                 + " - "
                 + (mp4 == 1 ? "1 MP4 file converted" : mp4 + " MP4 files converted");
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
        public static string SpurenWaehlen { get { return W("Spuren auswählen …", "Select tracks …"); } }

        // Protokoll
        public static string Protokoll { get { return W("Protokoll", "Log"); } }
        public static string ProtokollTitel { get { return W("Protokoll — mkv2mp4", "Log — mkv2mp4"); } }
        public static string Kopieren { get { return W("Kopieren", "Copy"); } }
        public static string Speichern { get { return W("Speichern …", "Save …"); } }
        public static string Schliessen { get { return W("Schließen", "Close"); } }
        public static string SpeicherDialog { get { return W("Protokoll speichern", "Save log"); } }
        public static string Protokolle { get { return W("Protokolle:", "Logs:"); } }
        public static string Loeschen { get { return W("Löschen", "Delete"); } }
        public static string ProtokollLeer { get { return W("Kein Protokoll vorhanden.", "No log available."); } }
        public static string ProtokollLive { get { return W("  (live)", "  (live)"); } }
        public static string ProtokollNurFenster { get { return W("Diese Sitzung (nur im Fenster)", "This session (window only)"); } }
        public static string ProtokollAktivSchutz { get { return W("Das laufende Protokoll kann nicht gelöscht werden.", "The current log cannot be deleted."); } }
        public static string ProtokollLoeschenFrage(string datei)
        {
            return De ? "Protokoll löschen?\n\n" + datei : "Delete log?\n\n" + datei;
        }
        public static string SpalteAuswahl { get { return W("Auswahl", "Include"); } }
        public static string SpalteSpur { get { return W("Spur", "Track"); } }
        public static string SpalteSprache { get { return W("Sprache", "Language"); } }
        public static string SpalteCodec { get { return W("Codec", "Codec"); } }
        public static string SpalteDetails { get { return W("Details", "Details"); } }
        public static string SpalteKompatibel { get { return W("Kompatibilität", "Compatibility"); } }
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

        public static string KeineDateiGewaehlt
        {
            get { return W("Bitte zuerst eine Datei in der Liste auswählen.", "Select a file in the list first."); }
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
        public static string VersionAnzeige(string version) { return W("Version " + version, "Version " + version); }
        public static string NichtGeloescht(int n, string name)
        {
            return De ? n + " Datei(en) konnten nicht gelöscht werden (z. B. " + name + ")."
                      : n + " file(s) could not be deleted (e.g. " + name + ").";
        }
        public static string AbbruchLaeuft { get { return W("Abbruch läuft...", "Cancelling..."); } }

        public static string Abschluss(int fehler)
        {
            return fehler > 0
                ? (De ? "Fertig mit " + fehler + " Fehler(n)" : "Finished with " + fehler + " error(s)")
                : W("Konvertierung abgeschlossen", "Conversion finished");
        }

        public static string AbschlussLinks(int fertig, int gesamt, int ohneUt, int ohneVideo)
        {
            string s = De ? "Fertig: " + fertig + " von " + gesamt + " Datei(en)."
                          : "Done: " + fertig + " of " + gesamt + " file(s).";
            if (ohneUt > 0) s += De ? " " + ohneUt + " Datei(en) ohne Untertitelspur(en)."
                                   : " " + ohneUt + " file(s) without subtitle tracks.";
            if (ohneVideo > 0) s += De ? " " + ohneVideo + " Datei(en) mit verworfener Videospur."
                                      : " " + ohneVideo + " file(s) with dropped video track.";
            return s;
        }

        public static string FehlerDetail(string name, string grund)
        {
            return De ? " Fehler bei '" + name + "': " + grund
                      : " Error in '" + name + "': " + grund;
        }

        // Hinweis für den Tooltip, wenn Spuren verworfen wurden (leer, wenn nichts verworfen wurde).
        public static string Verworfen(int untertitel, int video, int daten)
        {
            string s = "";
            if (untertitel > 0) s += De ? untertitel + " Untertitelspur(en) nicht übernommen."
                                       : untertitel + " subtitle track(s) not copied.";
            if (video > 0) s += (s.Length > 0 ? " " : "") + (De ? video + " weitere Videospur(en) nicht übernommen."
                                                                : video + " extra video track(s) not copied.");
            if (daten > 0) s += (s.Length > 0 ? " " : "") + (De ? daten + " Datenstrom/Datenströme nicht übernommen (z. B. timed_id3)."
                                                                : daten + " data stream(s) not copied (e.g. timed_id3).");
            return s;
        }

        public static string Verbunden(string pfad) { return W("Zielordner verbunden: ", "Target folder connected: ") + pfad; }

        // Status einer Datei
        public static string Status(JobStatus s, int slot, int untertitel, int video)
        {
            switch (s)
            {
                case JobStatus.Aktiv: return W("Aktiv ", "Active ") + slot;
                case JobStatus.Pruefung: return W("Prüfung", "Verifying");
                case JobStatus.Fertig:
                    if (untertitel > 0) return W("Fertig (ohne UT)", "Done (no subs)");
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
        public static string KeinVideo { get { return W("keine Videospur", "no video track"); } }
        public static string ProbeFehlt { get { return W("ffprobe konnte die Datei nicht lesen", "ffprobe could not read the file"); } }
        public static string FfmpegCode(int code) { return W("ffmpeg endete mit Code ", "ffmpeg exited with code ") + code; }
        public static string QuellePruefung { get { return W("Prüfung der Quelle nicht möglich", "cannot verify source"); } }
        public static string ZielPruefung { get { return W("Prüfung der Zieldatei nicht möglich", "cannot verify output"); } }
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

    internal sealed class Job : INotifyPropertyChanged
    {
        private int _prozent;
        private bool _unbestimmt;
        private JobStatus _status = JobStatus.Wartet;
        private string _fehler;
        private string _hinweis;

        public string Name { get; set; }
        public string ZielName { get; set; }
        public string Quelle { get; set; }
        public string Ziel { get; set; }
        public long Groesse { get; set; }
        public double Dauer { get; set; }
        public int Slot { get; set; }
        public int Untertitel { get; set; }
        public int WeitereVideo { get; set; }
        public List<Spur> Spuren { get; set; }
        public bool AuswahlBestaetigt { get; set; }
        public int Kapitel { get; set; }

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
            get { return Texte.Status(_status, Slot, Untertitel, WeitereVideo); }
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
        private void Melde(string name)
        {
            PropertyChangedEventHandler h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }

    internal static class Helfer
    {
        public static readonly Brush Blau = new SolidColorBrush(Color.FromRgb(59, 130, 246));
        public static readonly Brush Gruen = new SolidColorBrush(Color.FromRgb(46, 160, 67));
        public static readonly Brush Grau = new SolidColorBrush(Color.FromRgb(156, 163, 175));
        public static readonly Brush Rot = new SolidColorBrush(Color.FromRgb(220, 38, 38));
        public static readonly Brush Text = new SolidColorBrush(Color.FromRgb(31, 41, 55));
        public static readonly Brush TextGrau = new SolidColorBrush(Color.FromRgb(75, 85, 99));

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
        // Keine Abhaengigkeit vom aktuellen Arbeitsverzeichnis.
        public static string ProgrammOrdner()
        {
            string basis = null;
            try { basis = AppDomain.CurrentDomain.BaseDirectory; } catch { }
            if (string.IsNullOrEmpty(basis))
            {
                try { basis = Path.GetDirectoryName(typeof(Helfer).Assembly.Location); } catch { }
            }
            if (string.IsNullOrEmpty(basis)) basis = Directory.GetCurrentDirectory();
            return basis.TrimEnd('\\');
        }

        // Zuletzt verwendeter Ordner - liegt neben der EXE (portabel).
        private static string LetzterOrdnerDatei()
        {
            return Path.Combine(ProgrammOrdner(), "lastdir.txt");
        }

        public static string LetzterOrdner()
        {
            try
            {
                string p = LetzterOrdnerDatei();
                return File.Exists(p) ? File.ReadAllText(p).Trim() : null;
            }
            catch { return null; }
        }

        public static void LetzterOrdnerMerken(string ordner)
        {
            try
            {
                string p = LetzterOrdnerDatei();
                File.WriteAllText(p, ordner);
            }
            catch { }
        }

        public static string Q(string s)
        {
            return "\"" + s.Replace("\"", "\\\"") + "\"";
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

        // Laufende ffprobe-Prozesse (fuer den Abbruch), threadsicher.
        public static readonly List<Process> Prozesse = new List<Process>();
        public static readonly object ProzessLock = new object();

        public static int Run(string exe, string args, out string stdout, out string stderr)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            Process p = Process.Start(psi);
            lock (ProzessLock) { Prozesse.Add(p); }
            try
            {
                Task<string> o = p.StandardOutput.ReadToEndAsync();
                Task<string> e = p.StandardError.ReadToEndAsync();
                p.WaitForExit();
                stdout = o.Result;
                stderr = e.Result;
                return p.ExitCode;
            }
            finally
            {
                lock (ProzessLock) { Prozesse.Remove(p); }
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

                string path = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string p in path.Split(';'))
                {
                    if (p.Trim().Length == 0) continue;
                    string cand = Path.Combine(p.Trim(), name + ".exe");
                    if (File.Exists(cand)) return cand;
                }
            }
            catch { }
            return null;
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
      <StackPanel Grid.Column='2' Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
        <Button x:Name='BtnProtokoll' Content='$PROTOKOLL$' Style='{StaticResource Btn}' Width='104' Height='26' Margin='0,0,8,0'/>
        <Button x:Name='BtnLogo' HorizontalAlignment='Right' VerticalAlignment='Center'
                Cursor='Hand' Focusable='False'>
          <Button.Template>
            <ControlTemplate TargetType='Button'>
              <Border Background='Transparent'><ContentPresenter/></Border>
            </ControlTemplate>
          </Button.Template>
          <Image x:Name='LogoBild' Width='36' Height='36'/>
        </Button>
      </StackPanel>
    </Grid>

    <Grid Grid.Row='1'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='56'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='128'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$QUELLE$' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBox x:Name='TxtQuelle' Grid.Column='1' Height='24' VerticalContentAlignment='Center' Padding='4,0'/>
      <Button x:Name='BtnQuelle' Grid.Column='2' Content='$DURCH$' Style='{StaticResource Btn}' Margin='6,0,0,0'/>
    </Grid>

    <Grid Grid.Row='2' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='56'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='128'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$ZIEL$' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBox x:Name='TxtZiel' Grid.Column='1' Height='24' VerticalContentAlignment='Center' Padding='4,0'/>
      <Button x:Name='BtnZiel' Grid.Column='2' Content='$DURCH$' Style='{StaticResource Btn}' Margin='6,0,0,0'/>
    </Grid>

    <Grid Grid.Row='3' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='Auto'/>
      </Grid.ColumnDefinitions>
      <CheckBox x:Name='ChkUnter' Content='$UNTER$' IsChecked='True' VerticalAlignment='Center'/>
      <TextBlock Grid.Column='1' Text='$PARALLEL$' Margin='14,0,6,0' VerticalAlignment='Center' Foreground='#4B5563'/>
      <ComboBox x:Name='CmbParallel' Grid.Column='2' Width='54' Height='24'></ComboBox>
      <Button x:Name='BtnSpuren' Grid.Column='3' Content='$SPUREN$' Style='{StaticResource Btn}' Width='190' HorizontalAlignment='Right' Margin='0,0,6,0'/>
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
              Background='White' FontFamily='Segoe UI' FontSize='12' ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
      <ListView.View>
        <GridView>
          <GridViewColumn Header='$NAME$' Width='190' DisplayMemberBinding='{Binding Name}'/>
          <GridViewColumn Header='$GROESSE$' Width='84'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding GroesseText}' TextAlignment='Right' Foreground='#4B5563'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$NAME$' Width='175' DisplayMemberBinding='{Binding ZielName}'/>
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
          <GridViewColumn Header='$STAT$' Width='115'>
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
      </Grid.ColumnDefinitions>
      <TextBlock Text='$GESAMT$' VerticalAlignment='Center' Foreground='#4B5563'/>
      <ProgressBar x:Name='BarGesamt' Grid.Column='1' Height='12' VerticalAlignment='Center'
                   Foreground='#3B82F6' Background='#E5E7EB' BorderThickness='0'/>
      <TextBlock x:Name='LblProzent' Grid.Column='2' Text='$P0$' TextAlignment='Right' VerticalAlignment='Center' Foreground='#4B5563'/>
      <Button x:Name='BtnStart' Grid.Column='3' Content='$START$' Style='{StaticResource Btn}' Margin='8,0,0,0'/>
      <Button x:Name='BtnPause' Grid.Column='4' Content='$PAUSE$' Style='{StaticResource Btn}' Margin='4,0,0,0' IsEnabled='False'/>
      <Button x:Name='BtnAbbruch' Grid.Column='5' Content='$ABBRUCH$' Style='{StaticResource Btn}' Margin='4,0,0,0' IsEnabled='False'/>
    </Grid>

    <Border Grid.Row='8' Margin='0,6,0,0' Background='#EEF1F5' BorderBrush='#D8DDE4' BorderThickness='0,1,0,0' Padding='6,3'>
      <Grid>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width='*'/>
          <ColumnDefinition Width='Auto'/>
        </Grid.ColumnDefinitions>
        <TextBlock x:Name='StLinks' Text='$BEREIT$' Foreground='#4B5563'/>
        <TextBlock x:Name='StRechts' Grid.Column='1' Text='' Foreground='#4B5563'/>
      </Grid>
    </Border>
  </Grid>
</Window>";

        private readonly string _ffmpeg;
        private readonly string _ffprobe;

        private readonly ObservableCollection<Job> _jobs = new ObservableCollection<Job>();
        private readonly Queue<Job> _warteschlange = new Queue<Job>();
        // Hoechstzahl gleichzeitig laufender Konvertierungen (Scheduler, Anzeige, Auswahlfeld).
        private const int MaxSlots = 3;

        private readonly bool[] _slots = new bool[MaxSlots];
        private readonly List<Process> _prozesse = new List<Process>();
        private readonly List<Job> _alleJobs = new List<Job>();
        private volatile int _laufId;
        private readonly object _prozessLock = new object();

        private TextBox _txtQuelle, _txtZiel;
        private CheckBox _chkUnter;
        private ComboBox _cmbParallel;
        private ListView _liste;
        private TextBlock _lblMkvKopf, _lblMp4Kopf, _lblZaehler, _lblGesamt, _lblFertig, _lblAktiv, _lblWartend, _lblFehler, _lblProzent;
        private ProgressBar _barGesamt;
        private Button _btnStart, _btnPause, _btnAbbruch, _btnQuelle, _btnZiel, _btnNeu, _btnSpuren;
        private TextBlock _stLinks, _stRechts;
        private Button _btnLogo;
        private Popup _toast;
        private System.Windows.Threading.DispatcherTimer _toastTimer;
        private ProtokollFenster _protokollFenster;
        private DateTime _laufStart;

        private volatile bool _abbrechen;
        private bool _pausiert;
        private bool _laeuft;
        private string _startQuelle, _startZiel;
        private bool _autostart;
        private bool? _ueberschreiben;
        private string[] _startDateien;
        private bool _alleSpuren;

        // Gesamtzahlen bleiben erhalten, auch wenn fertige Dateien aus der Liste verschwinden.
        private int _anzahlGesamt, _anzahlFertig, _anzahlMitUt, _anzahlMitVideo;
        private long _bytesGesamt;


        private static string XamlBauen()
        {
            return Xaml
                .Replace("$TITEL$", Texte.Titel)
                .Replace("$APPTITEL$", Texte.Titel)
                .Replace("$PROTOKOLL$", Texte.Protokoll)
                .Replace("$QUELLE$", Texte.Quelle)
                .Replace("$ZIEL$", Texte.Ziel)
                .Replace("$DURCH$", Texte.Durchsuchen)
                .Replace("$UNTER$", Texte.Unterordner)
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
                .Replace("$ABBRUCH$", Texte.Abbruch)
                .Replace("$BEREIT$", Texte.Bereit);
        }

        public MainWindow(string quelle, string ziel, bool autostart, bool? ueberschreiben, bool alleSpuren, string[] dateien)
        {
            _startQuelle = quelle;
            _startZiel = ziel;
            _autostart = autostart;
            _ueberschreiben = ueberschreiben;
            _alleSpuren = alleSpuren;
            _startDateien = dateien;

            _ffmpeg = Helfer.FindTool("ffmpeg");
            _ffprobe = Helfer.FindTool("ffprobe");

            Window w = (Window)XamlReader.Parse(XamlBauen());

            // Inhalte des geparsten Fensters übernehmen
            Helfer.UebernehmeFenster(this, w);


            _txtQuelle = (TextBox)w.FindName("TxtQuelle");
            _txtZiel = (TextBox)w.FindName("TxtZiel");
            _chkUnter = (CheckBox)w.FindName("ChkUnter");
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
            _btnStart = (Button)w.FindName("BtnStart");
            _btnPause = (Button)w.FindName("BtnPause");
            _btnAbbruch = (Button)w.FindName("BtnAbbruch");
            _btnQuelle = (Button)w.FindName("BtnQuelle");
            _btnZiel = (Button)w.FindName("BtnZiel");
            _btnNeu = (Button)w.FindName("BtnNeu");
            _btnSpuren = (Button)w.FindName("BtnSpuren");
            _stLinks = (TextBlock)w.FindName("StLinks");
            _stRechts = (TextBlock)w.FindName("StRechts");

            Image logo = (Image)w.FindName("LogoBild");
            if (logo != null) logo.Source = Helfer.Logo();
            _btnLogo = (Button)w.FindName("BtnLogo");
            if (_btnLogo != null)
            {
                _btnLogo.ToolTip = Texte.VersionAnzeige(Helfer.ProgrammVersion());
                _btnLogo.Click += delegate { ZeigeVersion(); };
            }

            _liste.ItemsSource = _jobs;

            _btnQuelle.Click += delegate { DateienWaehlen(); };
            _btnZiel.Click += delegate { OrdnerWaehlen(_txtZiel); };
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
            Closed += delegate { Application.Current.Shutdown(); };
            // Drag und Drop fuer Ordner/Dateien, auch direkt in die Textfelder:
            // Preview-Ereignisse am Fenster laufen vor der TextBox und verhindern das Verbotsschild.
            AllowDrop = true;
            PreviewDragOver += OnDragOver;
            PreviewDrop += OnDrop;

            if (!string.IsNullOrEmpty(quelle)) _txtQuelle.Text = quelle;
            if (!string.IsNullOrEmpty(ziel)) _txtZiel.Text = ziel;

            Loaded += delegate
            {
                if (_autostart)
                {
                    Einlesen(false);
                    if (_jobs.Count > 0) Starten();
                }
                else if (!string.IsNullOrEmpty(_startQuelle))
                {
                    // -quelle oder ein auf die EXE gezogener Ordner: sofort einlesen (ohne Start).
                    if (string.IsNullOrEmpty(_txtZiel.Text.Trim())) _txtZiel.Text = _startQuelle;
                    Einlesen(false);
                }
                if (_startDateien != null && _startDateien.Length > 0)
                {
                    if (string.IsNullOrEmpty(_txtZiel.Text.Trim()))
                    {
                        string ordner = Path.GetDirectoryName(_startDateien[0]);
                        if (!string.IsNullOrEmpty(ordner)) _txtZiel.Text = ordner;
                    }
                    DateienHinzufuegen(_startDateien);
                }
            };
        }

        // ------------------------------------------------------------ Ordner

        private void OrdnerWaehlen(TextBox ziel)
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog())
            {
                d.Description = Texte.OrdnerWaehlen;
                d.ShowNewFolderButton = true;
                if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    ziel.Text = d.SelectedPath;
                    if (ziel == _txtQuelle)
                    {
                        if (string.IsNullOrEmpty(_txtZiel.Text.Trim())) _txtZiel.Text = d.SelectedPath;
                        Einlesen(false);
                    }
                    else StatusPruefen();
                }
            }
        }

        // Linke Statuszeile: Text und Farbe an genau einer Stelle setzen.
        private void SetzeStatus(string text, Brush farbe)
        {
            _stLinks.Text = text;
            _stLinks.Foreground = farbe;
        }

        // ------------------------------------------------------------ Drag und Drop

        private void OnDragOver(object sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.None;
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] pfade = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (pfade != null && pfade.Length > 0 && (Directory.Exists(pfade[0]) || File.Exists(pfade[0])))
                    e.Effects = DragDropEffects.Copy;
            }
            e.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] pfade = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (pfade == null || pfade.Length == 0) return;
            QuelleUebernehmen(pfade[0]);
        }

        // Ordner oder Datei als Quelle uebernehmen und sofort einlesen.
        private void QuelleUebernehmen(string pfad)
        {
            if (_laeuft) return;
            if (File.Exists(pfad)) pfad = Path.GetDirectoryName(pfad);
            if (string.IsNullOrEmpty(pfad) || !Directory.Exists(pfad))
            {
                SetzeStatus(Texte.QuellordnerFehlt, Helfer.Rot);
                return;
            }
            _txtQuelle.Text = pfad;
            // Ziel anzeigen: der Ordner, in dem die MP4 abgelegt werden (Struktur wie die Quelle).
            _txtZiel.Text = pfad;
            Einlesen(false);
        }

        // Baut einen Job fuer eine MKV-Datei (Ziel, Groesse, Spurenanalyse).
        // quelle = Basisordner fuer die relative Ablage; null = Ziel flach bzw. neben der Datei.
        private Job ErzeugeJob(string f, string ziel, string quelle)
        {
            FileInfo fi;
            try { fi = new FileInfo(f); } catch { return null; }

            Job j = new Job();
            j.Quelle = f;
            j.Name = Path.GetFileName(f);
            if (ziel.Length == 0) j.Ziel = Path.ChangeExtension(f, ".mp4");
            else if (quelle != null) j.Ziel = Path.ChangeExtension(Path.Combine(ziel, Relativ(quelle, f)), ".mp4");
            else j.Ziel = Path.ChangeExtension(Path.Combine(ziel, Path.GetFileName(f)), ".mp4");
            j.ZielName = Path.GetFileName(j.Ziel);
            j.Groesse = fi.Length;
            if (File.Exists(j.Ziel)) { j.Status = JobStatus.Vorhanden; j.Prozent = 0; }

            int kapitel;
            string analyseFehler;
            List<Spur> spuren = Analysiere(f, out analyseFehler, out kapitel);
            if (spuren == null)
            {
                if (j.Status != JobStatus.Vorhanden)
                {
                    j.Status = JobStatus.Fehler;
                    j.Fehler = analyseFehler;
                    j.Hinweis = analyseFehler;
                }
            }
            else
            {
                j.Spuren = spuren;
                j.Kapitel = kapitel;
                bool alleKompatibel = true;
                foreach (Spur s in spuren)
                {
                    if (!s.Kompatibel && !s.Ignorierbar) alleKompatibel = false;
                    if (s.Typ == "subtitle") j.Untertitel++;
                    if (s.Typ == "video" && s.TypNr > 0) j.WeitereVideo++;
                }
                j.AuswahlBestaetigt = alleKompatibel;
            }
            return j;
        }

        // Ergaenzt die Liste um ausgewaehlte Dateien (keine Duplikate, bestehende bleiben).
        private void DateienHinzufuegen(string[] dateien)
        {
            if (_laeuft || dateien == null || dateien.Length == 0) return;
            string ziel = _txtZiel.Text.Trim();

            // Quelle anzeigen: Ordner der ersten hinzugefuegten Datei, solange das Feld leer ist.
            if (string.IsNullOrEmpty(_txtQuelle.Text.Trim()))
            {
                string quellOrdner = Path.GetDirectoryName(dateien[0]);
                if (!string.IsNullOrEmpty(quellOrdner)) _txtQuelle.Text = quellOrdner;
            }

            int neu = 0;
            foreach (string f in dateien)
            {
                if (!string.Equals(Path.GetExtension(f), ".mkv", StringComparison.OrdinalIgnoreCase)) continue;
                bool schonDa = false;
                foreach (Job vorhanden in _jobs)
                    if (string.Equals(vorhanden.Quelle, f, StringComparison.OrdinalIgnoreCase)) { schonDa = true; break; }
                if (schonDa) continue;

                Job j = ErzeugeJob(f, ziel, null);
                if (j == null) continue;
                _jobs.Add(j);
                _alleJobs.Add(j);
                _bytesGesamt += j.Groesse;
                ProtokollDatei(j);
                neu++;
            }
            _anzahlGesamt = _jobs.Count;
            _lblMkvKopf.Text = Texte.MitAnzahl(Texte.MkvKopf, _anzahlGesamt);
            StatistikAktualisieren();
            SetzeStatus(neu > 0 ? Texte.Hinzugefuegt(neu) : Texte.NichtsHinzugefuegt,
                neu > 0 ? Helfer.TextGrau : Helfer.Grau);
            if (neu > 0)
                Protokoll.Schreibe(ProtokollStufe.Info, neu + " Datei(en) hinzugefuegt (" + _anzahlGesamt + " in der Liste)");
        }

        // Windows-Dateiauswahl (Explorer-Stil, Mehrfachauswahl, MKV-Filter).
        private void DateienWaehlen()
        {
            if (_laeuft) return;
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
                if (string.IsNullOrEmpty(_txtZiel.Text.Trim())) _txtZiel.Text = ordner;
            }
            DateienHinzufuegen(d.FileNames);
        }

        // ------------------------------------------------------------ Einlesen

        private void Einlesen(bool mitMeldung)
        {
            if (_laeuft) return;

            string quelle = _txtQuelle.Text.Trim();
            if (quelle.Length == 0 || !Directory.Exists(quelle))
            {
                SetzeStatus(Texte.QuellordnerFehlt, Helfer.Rot);
                return;
            }

            // Ziel ist optional: ohne Ziel landet jede MP4 neben ihrer MKV.
            string ziel = _txtZiel.Text.Trim();
            Protokoll.Schreibe(ProtokollStufe.Info, "Einlesen: " + quelle
                + (_chkUnter.IsChecked == true ? " (mit Unterordnern)" : "")
                + (ziel.Length > 0 ? " -> " + ziel : " (Ziel neben der Quelle)"));

            int uebersprungen;
            List<string> dateien;
            try { dateien = SucheMkv(quelle, _chkUnter.IsChecked == true, out uebersprungen); }
            catch (Exception ex)
            {
                SetzeStatus(Texte.EinleseFehler(ex.Message), Helfer.Rot);
                Protokoll.Schreibe(ProtokollStufe.Fehler, "Einlesen fehlgeschlagen (" + quelle + "): " + ex.Message);
                return;
            }

            _jobs.Clear();
            _alleJobs.Clear();
            _anzahlGesamt = 0;
            _anzahlFertig = 0;
            _anzahlMitUt = 0;
            _anzahlMitVideo = 0;
            _bytesGesamt = 0;
            _barGesamt.Value = 0;
            _lblProzent.Text = Texte.ProzentNull;
            _lblFehler.Visibility = Visibility.Collapsed;

            foreach (string f in dateien)
            {
                Job j = ErzeugeJob(f, ziel, quelle);
                if (j == null) continue;
                _jobs.Add(j);
                _alleJobs.Add(j);
                _bytesGesamt += j.Groesse;
                ProtokollDatei(j);
            }
            _anzahlGesamt = _jobs.Count;

            _lblMkvKopf.Text = Texte.MitAnzahl(Texte.MkvKopf, _anzahlGesamt);
            StatistikAktualisieren();
            string status = _anzahlGesamt == 0 ? Texte.KeineMkv : Texte.Eingelesen(_anzahlGesamt);
            if (uebersprungen > 0) status += Texte.OrdnerUebersprungen(uebersprungen);
            SetzeStatus(status, _anzahlGesamt == 0 ? Helfer.Grau : Helfer.TextGrau);
            Protokoll.Schreibe(_anzahlGesamt == 0 ? ProtokollStufe.Warnung : ProtokollStufe.Info,
                "Eingelesen: " + _anzahlGesamt + " Datei(en)"
                + (uebersprungen > 0 ? ", " + uebersprungen + " Ordner ohne Zugriff" : ""));
            if (mitMeldung) StatusPruefen();
        }

        // Eine eingelesene Datei mit Ziel und Spuren protokollieren.
        private static void ProtokollDatei(Job j)
        {
            Protokoll.Schreibe(ProtokollStufe.Info, "Datei: " + j.Name + " (" + Helfer.Groesse(j.Groesse) + ")"
                + "  Quelle: " + j.Quelle + "  Ziel: " + j.Ziel);
            if (j.Spuren == null || j.Spuren.Count == 0)
            {
                Protokoll.Schreibe(ProtokollStufe.Fehler, "Analyse fehlgeschlagen: " + j.Name + ": " + (j.Fehler ?? "-"));
                return;
            }

            StringBuilder s = new StringBuilder();
            int inkompatibel = 0, abgewaehlt = 0;
            foreach (Spur sp in j.Spuren)
            {
                if (s.Length > 0) s.Append("; ");
                s.Append(sp.Bezeichnung).Append(' ').Append(sp.Codec);
                if (sp.Sprache != "-") s.Append('/').Append(sp.Sprache);
                if (!sp.Kompatibel) { s.Append(" [inkompatibel]"); inkompatibel++; }
                else if (!sp.Ausgewaehlt) { s.Append(" [abgewaehlt]"); abgewaehlt++; }
            }
            Protokoll.Schreibe(ProtokollStufe.Info, "Spuren: " + j.Name + ": " + s);
            if (inkompatibel > 0 || abgewaehlt > 0)
                Protokoll.Schreibe(ProtokollStufe.Warnung, "Nicht uebernommen: " + j.Name + ": "
                    + (inkompatibel > 0 ? inkompatibel + " inkompatible" : "")
                    + (inkompatibel > 0 && abgewaehlt > 0 ? ", " : "")
                    + (abgewaehlt > 0 ? abgewaehlt + " abgewaehlte" : "") + " Spur(en)");
        }

        private static string Relativ(string basis, string pfad)
        {
            if (pfad.StartsWith(basis, StringComparison.OrdinalIgnoreCase))
                return pfad.Substring(basis.Length).TrimStart('\\', '/');
            return Path.GetFileName(pfad);
        }

        // Rekursive Suche, die unzugaengliche Unterordner (typisch auf NAS-Freigaben) ueberspringt.
        private static List<string> SucheMkv(string ordner, bool unterordner, out int uebersprungen)
        {
            List<string> dateien = new List<string>();
            uebersprungen = 0;
            Queue<string> offen = new Queue<string>();
            offen.Enqueue(ordner);
            while (offen.Count > 0)
            {
                string aktuell = offen.Dequeue();
                try
                {
                    dateien.AddRange(Directory.GetFiles(aktuell, "*.mkv", SearchOption.TopDirectoryOnly));
                    if (unterordner)
                        foreach (string unter in Directory.GetDirectories(aktuell)) offen.Enqueue(unter);
                }
                catch (Exception)
                {
                    // Wurzelordner: Fehler weiterreichen; Unterordner: ueberspringen und zaehlen.
                    if (string.Equals(aktuell, ordner, StringComparison.OrdinalIgnoreCase)) throw;
                    uebersprungen++;
                }
            }
            dateien.Sort(StringComparer.OrdinalIgnoreCase);
            return dateien;
        }

        // Einmalige Auswertung aller Jobs; Statistik und Abschluss nutzen dieselbe Zaehlung.
        private sealed class Zaehlung
        {
            public int Fertig, Aktiv, Wartend, Fehler, Vorhanden;
            public long Bytes;
            public int ProzentSumme;
            public string ErsterFehlerName, ErsterFehlerGrund;
        }

        private Zaehlung Zaehlen()
        {
            Zaehlung z = new Zaehlung();
            foreach (Job j in _jobs)
            {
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

        // Neue Eintraege aus allen Threads in das offene Fenster uebernehmen.
        private void ProtokollVerbinden()
        {
            Protokoll.NeueZeile += delegate(ProtokollZeile z)
            {
                ProtokollFenster f = _protokollFenster;
                if (f == null) return;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_protokollFenster == f) f.Anhaengen(z);
                }), System.Windows.Threading.DispatcherPriority.Background);
            };
        }

        // Klick auf das Logo: Hinweis mit der Programmversion, nach zwei Sekunden wieder aus.
        private void ZeigeVersion()
        {
            if (_btnLogo == null) return;
            if (_toast == null)
            {
                TextBlock text = new TextBlock();
                text.FontSize = 12;
                text.Foreground = new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37));
                text.Text = Texte.VersionAnzeige(Helfer.ProgrammVersion());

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

                _toast = new Popup();
                _toast.Child = rahmen;
                _toast.PlacementTarget = _btnLogo;
                _toast.Placement = PlacementMode.Bottom;
                _toast.VerticalOffset = 4;
                _toast.StaysOpen = true;
                _toast.AllowsTransparency = true;
                _toast.PopupAnimation = PopupAnimation.Fade;

                _toastTimer = new System.Windows.Threading.DispatcherTimer();
                _toastTimer.Interval = TimeSpan.FromSeconds(2);
                _toastTimer.Tick += delegate { _toastTimer.Stop(); _toast.IsOpen = false; };
            }
            // Rechtsbuendig unter dem Logo: Breite messen, dann den Versatz setzen.
            _toast.Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _toast.HorizontalOffset = _btnLogo.ActualWidth - _toast.Child.DesiredSize.Width;
            if (!_toast.IsOpen) _toast.IsOpen = true;   // kein zweites Fenster bei erneutem Klick
            _toastTimer.Stop();
            _toastTimer.Start();                        // die zwei Sekunden beginnen neu
        }
        private void StatistikAktualisieren()
        {
            Zaehlung z = Zaehlen();

            _lblMp4Kopf.Text = Texte.MitAnzahl(Texte.Mp4Kopf, z.Vorhanden);
            string zaehler = Texte.Zaehler(_anzahlGesamt, _anzahlFertig);
            _lblZaehler.Text = zaehler;
            Title = Texte.Titel + " — " + zaehler;
            _lblGesamt.Text = Texte.StatistikGesamt(_anzahlGesamt, Helfer.Groesse(_bytesGesamt));
            _lblFertig.Text = Texte.Statistik(0, _anzahlFertig, 0);
            _lblAktiv.Text = Texte.Statistik(1, z.Aktiv, ParallelAnzahl());
            _lblWartend.Text = Texte.Statistik(2, z.Wartend, 0);
            _lblFehler.Text = Texte.Statistik(3, z.Fehler, 0);
            _lblFehler.Visibility = z.Fehler > 0 ? Visibility.Visible : Visibility.Collapsed;

            double summe = _anzahlFertig * 100.0 + z.ProzentSumme;
            int p = _anzahlGesamt == 0 ? 0 : (int)Math.Round(summe / _anzahlGesamt);
            p = Helfer.Klemme(p, 100);
            _barGesamt.Value = p;
            _lblProzent.Text = Helfer.Prozent(p);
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
        }

        private void Starten()
        {
            if (_laeuft || _jobs.Count == 0) return;
            if (_ffmpeg == null || _ffprobe == null)
            {
                SetzeStatus(Texte.FfmpegFehlt, Helfer.Rot);
                return;
            }

            string zielOrdner = _txtZiel.Text.Trim();
            if (zielOrdner.Length > 0)
            {
                try { Directory.CreateDirectory(zielOrdner); }
                catch (Exception ex)
                {
                    SetzeStatus(Texte.ZielFehlt(ex.Message), Helfer.Rot);
                    return;
                }
            }

            // Vorhandene MP4: fragen, ob ueberschrieben werden soll (CLI kann vorab entscheiden).
            List<Job> vorhanden = new List<Job>();
            foreach (Job j in _jobs) if (j.Status == JobStatus.Vorhanden) vorhanden.Add(j);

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
            }

            _warteschlange.Clear();
            if (_alleSpuren) foreach (Job j in _jobs) j.AuswahlBestaetigt = true;
            // Dateien ohne Entscheidung nur als "Auswahl" markieren; kompatible laufen unabhaengig weiter.
            int offen = 0;
            foreach (Job j in _jobs)
            {
                if (j.Spuren == null || j.AuswahlBestaetigt) continue;
                if (j.Status == JobStatus.Fertig || j.Status == JobStatus.Fehler) continue;
                j.Status = JobStatus.Auswahl;
                offen++;
            }

            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Fertig) continue;
                if (j.Spuren == null) continue;
                if (j.Status == JobStatus.Auswahl && !j.AuswahlBestaetigt) continue;
                if (j.Status == JobStatus.Vorhanden)
                {
                    if (!ueberschreiben) continue;
                    // Vorhandene ersetzen: ffmpeg ueberschreibt (-y), alte Datei bleibt bis dahin liegen.
                }
                else
                {
                    Aufraeumen(j);
                }
                j.Status = JobStatus.Wartet;
                j.Prozent = 0;
                j.Fehler = null;
                j.Hinweis = null;
                j.Untertitel = 0;
                j.WeitereVideo = 0;
                foreach (Spur s in j.Spuren)
                {
                    if (s.Typ == "subtitle") j.Untertitel++;
                    if (s.Typ == "video" && s.TypNr > 0) j.WeitereVideo++;
                }
                _warteschlange.Enqueue(j);
            }
            if (_warteschlange.Count == 0)
            {
                SetzeStatus(vorhanden.Count > 0 ? Texte.NichtsZuTunVorhanden(vorhanden.Count) : Texte.NichtsZuTun,
                    Helfer.Grau);
                _stRechts.Text = Texte.Bereit;
                _stRechts.Foreground = Helfer.TextGrau;
                return;
            }

            _laeuft = true;
            _laufId++;
            _abbrechen = false;
            _pausiert = false;
            _laufStart = DateTime.Now;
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

        private void StarteNaechsten()
        {
            if (_abbrechen || _pausiert) return;

            Job job = null;
            if (_warteschlange.Count > 0) job = _warteschlange.Dequeue();
            if (job == null)
            {
                if (AktiveAnzahl() == 0) Abschluss();
                return;
            }

            int slot = -1;
            for (int s = 0; s < MaxSlots; s++) if (!_slots[s]) { slot = s; break; }
            if (slot < 0) { _warteschlange.Enqueue(job); return; }

            _slots[slot] = true;
            job.Slot = slot + 1;
            job.Status = JobStatus.Aktiv;
            job.Prozent = 0;
            job.StatusAuffrischen();
            StatistikAktualisieren();

            Job aktuell = job;
            Task.Run(delegate { Arbeite(aktuell); });
        }

        private void Arbeite(Job j)
        {
            int lauf = _laufId;
            Stopwatch uhr = Stopwatch.StartNew();
            long remuxMs = 0, pruefMs = 0;
            try
            {
                double dauer;
                if (!SpurDauer(j.Quelle, "video", 0, out dauer) && !DauerErmitteln(j.Quelle, out dauer)) dauer = 0;
                j.Dauer = dauer;

                string ordner = Path.GetDirectoryName(j.Ziel);
                if (!string.IsNullOrEmpty(ordner) && !Directory.Exists(ordner)) Directory.CreateDirectory(ordner);

                Protokoll.Schreibe(ProtokollStufe.Info, "Konvertierung gestartet: " + j.Name
                    + (j.Status == JobStatus.Vorhanden ? " (vorhandene MP4 wird ersetzt)" : ""));

                int code = StarteFfmpeg(j, lauf);
                remuxMs = uhr.ElapsedMilliseconds;
                if (_abbrechen)
                {
                    // Nur die eigene, unvollstaendige Datei entfernen (nicht die eines neuen Laufs).
                    if (lauf == _laufId)
                    {
                        Aufraeumen(j);
                        Protokoll.Schreibe(ProtokollStufe.Warnung, "Abgebrochen: " + j.Name
                            + " nach " + Sekunden(remuxMs) + " - unvollstaendige MP4 entfernt.");
                    }
                    return;
                }
                if (code != 0 || !File.Exists(j.Ziel))
                    throw new InvalidOperationException(Texte.FfmpegCode(code));

                // Remux fertig (50 %); bis der Paketfortschritt greift, zeigt der Balken Aktivitaet.
                j.Prozent = Math.Max(j.Prozent, 50);
                j.Unbestimmt = true;
                j.Status = JobStatus.Pruefung;
                Dispatcher.Invoke(new Action(delegate { SetzeStatus(Texte.Pruefung(j.Name), Helfer.TextGrau); }));
                Protokoll.Schreibe(ProtokollStufe.Info, "Umwandlung fertig: " + j.Name + " (" + Sekunden(remuxMs) + ")");

                long pruefStart = uhr.ElapsedMilliseconds;
                string pruef = PruefePakete(j, lauf);
                pruefMs = uhr.ElapsedMilliseconds - pruefStart;
                if (pruef != null)
                    throw new InvalidOperationException(pruef);

                // 100 % und Fertig im selben Schritt: keine Wartezeit dazwischen.
                j.Unbestimmt = false;
                j.Prozent = 100;
                j.Hinweis = HinweisAuswahl(j);
                j.Status = JobStatus.Fertig;
                Protokoll.Schreibe(ProtokollStufe.Erfolg, "Fertig: " + j.Name
                    + " (Umwandlung " + Sekunden(remuxMs) + ", Pruefung " + Sekunden(pruefMs) + ")"
                    + (string.IsNullOrEmpty(j.Hinweis) ? "" : " - " + j.Hinweis));
            }
            catch (Exception ex)
            {
                if (lauf == _laufId && !_abbrechen) { j.Status = JobStatus.Fehler; j.Fehler = ex.Message; j.Hinweis = ex.Message; }
                if (lauf == _laufId)
                {
                    Aufraeumen(j);
                    if (!_abbrechen)
                        Protokoll.Schreibe(ProtokollStufe.Fehler, "Fehler bei '" + j.Name + "': " + ex.Message
                            + " (Umwandlung " + Sekunden(remuxMs)
                            + (pruefMs > 0 ? ", Pruefung " + Sekunden(pruefMs) : "") + ")");
                }
            }
            finally
            {
                Dispatcher.Invoke(new Action(delegate
                {
                    if (lauf != _laufId) return;
                    if (j.Slot >= 1 && j.Slot <= MaxSlots) _slots[j.Slot - 1] = false;
                    j.Slot = 0;
                    j.StatusAuffrischen();
                    if (j.Status == JobStatus.Fertig)
                    {
                        if (j.Hinweis != null && j.Hinweis.Length > 0)
                            SetzeStatus(j.Name + ": " + j.Hinweis, Helfer.TextGrau);
                        _anzahlFertig++;
                        if (j.Untertitel > 0) _anzahlMitUt++;
                        bool videoVerworfen = false;
                        if (j.Spuren != null)
                            foreach (Spur s in j.Spuren)
                                if (s.Typ == "video" && !s.Ausgewaehlt) videoVerworfen = true;
                        if (videoVerworfen) _anzahlMitVideo++;
                        _jobs.Remove(j);
                    }
                    StatistikAktualisieren();
                    if (!_abbrechen && !_pausiert) StarteNaechsten();
                }));
            }
        }

        // Millisekunden als Sekundenangabe fuer das Protokoll.
        private static string Sekunden(long ms)
        {
            return (ms / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s";
        }

        // Entfernt die Zieldatei; null = ok, sonst Meldung (Datei gesperrt/Rechte).
        // Windows gibt die Handles beendeter Prozesse kurz verzoegert frei -> kurz erneut versuchen.
        private string Aufraeumen(Job j)
        {
            string letzterFehler = null;
            for (int versuch = 0; versuch < 15; versuch++)
            {
                try
                {
                    if (!File.Exists(j.Ziel)) return null;
                    File.Delete(j.Ziel);
                    return null;
                }
                catch (Exception ex)
                {
                    letzterFehler = ex.Message;
                    System.Threading.Thread.Sleep(100);
                }
            }
            return letzterFehler;
        }

        // Meldet einen Dateifortschritt monoton (nie rueckwaerts) an die Oberflaeche.
        private void MeldeFortschritt(Job j, int lauf, int prozent)
        {
            if (prozent <= j.Prozent) return;
            Dispatcher.Invoke(new Action(delegate
            {
                if (lauf != _laufId || prozent <= j.Prozent) return;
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

        private int StarteFfmpeg(Job j, int lauf)
        {
            string movflags = IstNetzwerkpfad(j.Ziel) ? "" : " -movflags +faststart";
            string args = "-nostdin -hide_banner -loglevel error -stats_period 0.5 -progress pipe:1 -nostats"
                + " -i " + Helfer.Q(j.Quelle)
                + Mapping(j)
                + Dispositionen(j)
                + " -c copy -map_metadata 0 -map_chapters 0" + movflags + " -y " + Helfer.Q(j.Ziel);

            ProcessStartInfo psi = new ProcessStartInfo(_ffmpeg, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            Process p = Process.Start(psi);
            lock (_prozessLock) { _prozesse.Add(p); }

            // Groesse der Quelle als zweiter, unabhaengiger Fortschrittswert: am Ende des Remux
            // schreibt ffmpeg noch gepufferte Daten, waehrend out_time bereits am Ende steht.
            long quellGroesse = 0;
            try { quellGroesse = new FileInfo(j.Quelle).Length; } catch { }

            Task<string> fehlerTask = p.StandardError.ReadToEndAsync();
            string line;
            double anteilZeit = 0, anteilGroesse = 0;
            while ((line = p.StandardOutput.ReadLine()) != null)
            {
                if (_abbrechen || lauf != _laufId) { try { p.Kill(); } catch { } break; }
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
                    if (quellGroesse > 0) anteilGroesse = wert / quellGroesse;
                }
                else continue;

                double anteil = Math.Min(1.0, Math.Max(anteilZeit, anteilGroesse));
                MeldeFortschritt(j, lauf, Helfer.Klemme((int)Math.Round(anteil * 50.0), 50));
            }
            p.WaitForExit();
            string err = fehlerTask.Result;
            lock (_prozessLock) { _prozesse.Remove(p); }
            return p.ExitCode;
        }

        // Zentrale ffprobe-Abfrage: Exitcode und stdout, stderr wird nicht ausgewertet.
        private bool Probe(string args, out string stdout)
        {
            string stderr;
            return Helfer.Run(_ffprobe, "-v error " + args, out stdout, out stderr) == 0;
        }

        // ------------------------------------------------------------ Spuren

        private static string SpracheName(string code)
        {
            switch ((code ?? "").ToLowerInvariant())
            {
                case "ger": case "deu": case "de": return "Deutsch";
                case "eng": case "en": return "Englisch";
                case "fre": case "fra": case "fr": return "Französisch";
                case "spa": case "es": return "Spanisch";
                case "ita": case "it": return "Italienisch";
                case "rus": case "ru": return "Russisch";
                case "pol": case "pl": return "Polnisch";
                case "tur": case "tr": return "Türkisch";
                case "": case "und": return "-";
                default: return code;
            }
        }

        // MP4-Kompatibilitaet einer Spur (nur Stream Copy, keine Neukodierung).
        // ignorierbar: technischer Zusatzstrom ohne Wiedergabeinhalt, blockiert die Konvertierung nicht.
        private static bool IstKompatibel(string typ, string codec, bool attachedPic, out string grund, out bool ignorierbar)
        {
            grund = null;
            ignorierbar = false;
            if (typ == "video")
            {
                if (attachedPic)
                {
                    grund = "Titelbild (Cover) kann MP4 nicht als Cover aufnehmen";
                    return false;
                }
                string[] ok = new string[] { "h264", "hevc", "mpeg4", "av1", "vp9" };
                if (Array.IndexOf(ok, codec) >= 0) return true;
                grund = "Videocodec '" + codec + "' passt nicht in MP4";
                return false;
            }
            if (typ == "audio")
            {
                string[] ok = new string[] { "aac", "ac3", "eac3", "mp3", "alac", "opus", "flac", "dts" };
                if (Array.IndexOf(ok, codec) >= 0) return true;
                grund = "Tonspur-Codec '" + codec + "' lässt sich nicht per Stream Copy in MP4 schreiben";
                return false;
            }
            if (typ == "subtitle")
            {
                string[] ok = new string[] { "mov_text", "tx3g" };
                if (Array.IndexOf(ok, codec) >= 0) return true;
                grund = "Untertitel-Codec '" + codec + "' passt nicht in MP4 (nur mov_text/tx3g)";
                return false;
            }
            if (typ == "attachment")
            {
                grund = "Anhang (z. B. Schriftart) kann MP4 nicht aufnehmen";
                return false;
            }
            // Datenstroeme (timed_id3, SCTE-35 ...) tragen keinen Wiedergabeinhalt und blockieren nicht.
            grund = "Datenstrom ('" + codec + "') wird nicht übernommen";
            ignorierbar = true;
            return false;
        }

        // Liest alle Spuren einer Datei und bewertet sie fuer MP4 (zeilenweises ffprobe-Format).
        private List<Spur> Analysiere(string datei, out string fehler, out int kapitel)
        {
            fehler = null;
            kapitel = 0;
            string stdout;
            if (!Probe("-show_entries stream=codec_type,codec_name,width,height,r_frame_rate,channels,channel_layout,bit_rate:stream_tags=language,title:stream_disposition=default,attached_pic -of compact=p=0:nk=0 " + Helfer.Q(datei), out stdout))
            {
                fehler = Texte.ProbeFehlt;
                return null;
            }

            List<Spur> spuren = new List<Spur>();
            Dictionary<string, int> zaehler = new Dictionary<string, int>();
            foreach (string roh in stdout.Split('\n'))
            {
                string zeile = roh.Trim();
                if (zeile.Length == 0) continue;

                Dictionary<string, string> felder = Felder(zeile);

                string typ = Feld(felder, "codec_type") ?? "data";
                string codec = Feld(felder, "codec_name") ?? "-";
                int nr;
                zaehler.TryGetValue(typ, out nr);
                zaehler[typ] = nr + 1;

                bool attached = Feld(felder, "disposition:attached_pic") == "1";
                bool standard = Feld(felder, "disposition:default") == "1";
                string grund;
                Spur s = new Spur();
                s.Typ = typ;
                s.TypNr = nr;
                s.Codec = codec;
                s.Sprache = SpracheName(Feld(felder, "tag:language"));
                s.Titel = Feld(felder, "tag:title");
                s.Standard = standard;
                bool ignorierbar;
                s.Kompatibel = IstKompatibel(typ, codec, attached, out grund, out ignorierbar);
                s.Ignorierbar = ignorierbar;
                s.Grund = grund;
                s.Ausgewaehlt = s.Kompatibel;
                s.Bezeichnung = Bezeichnung(typ, nr, s.Titel);
                s.Details = Details(typ, felder);
                spuren.Add(s);
            }

            string kapitelText;
            if (Probe("-show_entries chapter=id -of csv=p=0 " + Helfer.Q(datei), out kapitelText))
                foreach (string zeile in kapitelText.Split('\n'))
                    if (zeile.Trim().Length > 0) kapitel++;

            bool hatVideo = false;
            foreach (Spur s in spuren) if (s.Typ == "video" && s.Kompatibel) { hatVideo = true; break; }
            if (!hatVideo)
            {
                fehler = Texte.KeinVideo;
                return null;
            }
            return spuren;
        }

        private static string Feld(Dictionary<string, string> d, string name)
        {
            string v;
            return d.TryGetValue(name, out v) ? v : null;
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
                return s;
            }
            if (typ == "audio")
            {
                List<string> teile = new List<string>();
                string lay = Feld(f, "channel_layout"), ch = Feld(f, "channels"), br = Feld(f, "bit_rate");
                if (!string.IsNullOrEmpty(lay)) teile.Add(lay);
                else if (!string.IsNullOrEmpty(ch)) teile.Add(ch + " Kanäle");
                long bits;
                if (!string.IsNullOrEmpty(br) && long.TryParse(br, out bits) && bits > 0)
                    teile.Add((bits / 1000) + " kbit/s");
                return string.Join(", ", teile.ToArray());
            }
            return "";
        }

        private static string Bezeichnung(string typ, int nr, string titel)
        {
            string basis;
            if (typ == "video") basis = "Video";
            else if (typ == "audio") basis = "Audio";
            else if (typ == "subtitle") basis = "Untertitel";
            else if (typ == "attachment") basis = "Anhang";
            else basis = "Daten";
            string s = basis + " " + (nr + 1);
            if (!string.IsNullOrEmpty(titel)) s += " (" + titel + ")";
            return s;
        }

        // Mapping fuer ffmpeg: nur die ausgewaehlten Spuren (Kurzform v/a/s).
        private static string Mapping(Job j)
        {
            StringBuilder b = new StringBuilder();
            foreach (Spur s in j.Spuren)
                if (s.Ausgewaehlt) b.Append(" -map 0:" + TypKurz(s.Typ) + ":" + s.TypNr);
            return b.ToString();
        }

        private static string TypKurz(string typ)
        {
            if (typ == "video") return "v";
            if (typ == "audio") return "a";
            if (typ == "subtitle") return "s";
            return typ;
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
                b.Append(" -disposition:" + TypKurz(s.Typ) + ":" + i + " " + (s.Standard ? "default" : "0"));
            }
            return b.ToString();
        }


        private bool DauerErmitteln(string datei, out double dauer)
        {
            dauer = 0;
            string stdout;
            if (!Probe("-show_entries format=duration -of default=nw=1 " + Helfer.Q(datei), out stdout))
                return false;
            string wert;
            if (Helfer.Werte(stdout).TryGetValue("duration", out wert))
                double.TryParse(wert, NumberStyles.Float, CultureInfo.InvariantCulture, out dauer);
            return dauer > 0;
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

        private bool DateiInfo(string datei, out List<SpurInfo> spuren, out double dauer)
        {
            spuren = new List<SpurInfo>();
            dauer = 0;
            string stdout;
            if (!Probe("-show_entries stream=index,codec_type,codec_name,duration:format=duration -of compact=p=0:nk=0 " + Helfer.Q(datei), out stdout))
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

        // Prueft Dauer, Spuranzahl/-codecs der Auswahl und Paketanzahl je ausgewaehlter Spur.
        private string PruefePakete(Job j, int lauf)
        {
            List<SpurInfo> quellSpuren, zielSpuren;
            double quellContainer, zielContainer;
            if (!DateiInfo(j.Quelle, out quellSpuren, out quellContainer)) return Texte.QuellePruefung;
            if (!DateiInfo(j.Ziel, out zielSpuren, out zielContainer)) return Texte.ZielPruefung;
            if (zielContainer <= 0) return Texte.ZielPruefung;

            // Dauer je ausgewaehlter Spur (MP4-Quellen liefern sie; MKV meist N/A).
            Dictionary<string, List<SpurInfo>> quellNachTyp = new Dictionary<string, List<SpurInfo>>();
            foreach (SpurInfo si in quellSpuren)
            {
                List<SpurInfo> liste;
                if (!quellNachTyp.TryGetValue(si.Typ ?? "", out liste))
                {
                    liste = new List<SpurInfo>();
                    quellNachTyp[si.Typ ?? ""] = liste;
                }
                liste.Add(si);
            }

            double erwartet = 0;
            bool dauerBekannt = false;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                List<SpurInfo> liste;
                if (!quellNachTyp.TryGetValue(s.Typ, out liste) || s.TypNr >= liste.Count) continue;
                double d = liste[s.TypNr].Dauer;
                if (d > 0)
                {
                    dauerBekannt = true;
                    if (d > erwartet) erwartet = d;
                }
            }
            if (dauerBekannt)
            {
                if (Math.Abs(erwartet - zielContainer) > 1.0) return Texte.DauerWeicht(erwartet, zielContainer);
            }
            else
            {
                bool verworfeneSpuren = false;
                foreach (Spur s in j.Spuren) if (!s.Ausgewaehlt) verworfeneSpuren = true;
                if (!verworfeneSpuren)
                {
                    if (quellContainer <= 0) return Texte.QuellePruefung;
                    if (Math.Abs(quellContainer - zielContainer) > 0.5) return Texte.DauerWeicht(quellContainer, zielContainer);
                }
            }

            // Codecs je Spur in der Zieldatei
            List<string> erwartetCodecs = new List<string>();
            foreach (Spur s in j.Spuren) if (s.Ausgewaehlt) erwartetCodecs.Add(s.Codec);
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

            // Pakete zaehlen und dabei echten Fortschritt melden: Quelle 50-70 %, Ziel 70-100 %.
            Dictionary<int, long> quellPakete, zielPakete;
            if (!ZaehlePakete(j, j.Quelle, 50, 70, lauf, out quellPakete)) return Texte.QuellePruefung;
            if (!ZaehlePakete(j, j.Ziel, 70, 100, lauf, out zielPakete)) return Texte.ZielPruefung;

            List<int> qv = Indizes(quellSpuren, "video"), zV = Indizes(zielSpuren, "video");
            List<int> qa = Indizes(quellSpuren, "audio"), zA = Indizes(zielSpuren, "audio");

            int vZiel = 0, aZiel = 0;
            foreach (Spur s in j.Spuren)
            {
                if (!s.Ausgewaehlt) continue;
                int qIdx, zIdx;
                if (s.Typ == "video")
                {
                    if (s.TypNr >= qv.Count || vZiel >= zV.Count) return Texte.QuellePruefung;
                    qIdx = qv[s.TypNr]; zIdx = zV[vZiel++];
                }
                else if (s.Typ == "audio")
                {
                    if (s.TypNr >= qa.Count || aZiel >= zA.Count) return Texte.QuellePruefung;
                    qIdx = qa[s.TypNr]; zIdx = zA[aZiel++];
                }
                else continue;

                long p1, p2;
                if (!quellPakete.TryGetValue(qIdx, out p1)) return Texte.QuellePruefung;
                if (!zielPakete.TryGetValue(zIdx, out p2)) return Texte.ZielPruefung;
                if (p1 != p2) return Texte.SpurPaketeWeichen(s.Bezeichnung, p1, p2);
            }
            return null;
        }
        // Liest die Pakete einer Datei als Strom und meldet den Fortschritt ueber die Dateiposition.
        private bool ZaehlePakete(Job j, string datei, double von, double bis, int lauf, out Dictionary<int, long> pakete)
        {
            pakete = new Dictionary<int, long>();
            long groesse = 0;
            try { groesse = new FileInfo(datei).Length; } catch { }
            if (groesse <= 0) return false;

            ProcessStartInfo psi = new ProcessStartInfo(_ffprobe,
                "-v error -show_packets -show_entries packet=stream_index,pos -of compact=p=0:nk=0 " + Helfer.Q(datei));
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            Process p = Process.Start(psi);
            lock (_prozessLock) { _prozesse.Add(p); }
            DateTime letzteMeldung = DateTime.MinValue;
            long maxPos = 0;
            try
            {
                Task<string> fehler = p.StandardError.ReadToEndAsync();
                string line;
                while ((line = p.StandardOutput.ReadLine()) != null)
                {
                    if (_abbrechen || lauf != _laufId) { try { p.Kill(); } catch { } break; }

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
                    if (pos > maxPos) maxPos = pos;

                    DateTime jetzt = DateTime.UtcNow;
                    if ((jetzt - letzteMeldung).TotalMilliseconds >= 250)
                    {
                        letzteMeldung = jetzt;
                        double anteil = Math.Min(1.0, (double)maxPos / groesse);
                        int pz = (int)Math.Round(von + (bis - von) * anteil);
                        MeldeFortschritt(j, lauf, Helfer.Klemme(pz, 99));
                    }
                }
                p.WaitForExit();
                string rest = fehler.Result;
            }
            finally
            {
                lock (_prozessLock) { _prozesse.Remove(p); }
                p.Dispose();
            }
            if (pakete.Count == 0) return false;
            return true;
        }
        // Dauer einer einzelnen Spur; false, wenn der Container keine liefert (typisch MKV).
        private bool SpurDauer(string datei, string typ, int index, out double dauer)
        {
            dauer = 0;
            string stdout;
            if (!Probe("-select_streams " + TypKurz(typ) + ":" + index + " -show_entries stream=duration -of default=nw=1 " + Helfer.Q(datei), out stdout))
                return false;
            string wert;
            if (Helfer.Werte(stdout).TryGetValue("duration", out wert))
                double.TryParse(wert, NumberStyles.Float, CultureInfo.InvariantCulture, out dauer);
            return dauer > 0;
        }

        // Hinweis fuer die Statuszeile: verworfene Spuren gegenueber der Datei.
        private static string HinweisAuswahl(Job j)
        {
            int ut = 0, video = 0, daten = 0;
            foreach (Spur s in j.Spuren)
            {
                if (s.Ausgewaehlt) continue;
                if (s.Typ == "subtitle") ut++;
                else if (s.Typ == "video") video++;
                else if (s.Ignorierbar) daten++;
            }
            return Texte.Verworfen(ut, video, daten);
        }
        // ------------------------------------------------------------ Steuerung

        // Oeffnet den Spurauswahldialog fuer die markierte Datei (auch wenn alles kompatibel ist).
        private void SpurenWaehlen()
        {
            Job j = _liste.SelectedItem as Job;
            if (j == null)
            {
                SetzeStatus(Texte.KeineDateiGewaehlt, Helfer.Rot);
                return;
            }
            if (j.Spuren == null)
            {
                SetzeStatus(Texte.AuswahlNichtBestaetigt, Helfer.Rot);
                return;
            }
            if (SpurauswahlDialog(j))
            {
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
                if (j.Status == JobStatus.Auswahl) j.Status = JobStatus.Wartet;
                StatistikAktualisieren();
                if (_laeuft && !_pausiert)
                {
                    _warteschlange.Enqueue(j);
                    StarteNaechsten();
                }
                else if (!_laeuft)
                {
                    // Nur diese Datei starten (keine globale Ueberschreib-Frage ausloesen).
                    _laeuft = true;
                    _abbrechen = false;
                    _pausiert = false;
                    Knoepfe(LaufZustand.Laeuft);
                    _stRechts.Text = Texte.Laeuft;
                    _stRechts.Foreground = Helfer.TextGrau;
                    for (int s = 0; s < MaxSlots; s++) _slots[s] = false;
                    _warteschlange.Clear();
                    _warteschlange.Enqueue(j);
                    StarteNaechsten();
                }
            }
        }

        // Seriell aufgerufen (nie zwei Dialoge gleichzeitig).
        private bool SpurauswahlDialog(Job j)
        {
            SpurDialog dialog = new SpurDialog(j.Name, j.Spuren, j.Kapitel);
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
            if (!_laeuft) return;
            _abbrechen = true;
            _laufId++;                      // alle Meldungen des alten Laufs entwerten
            _stRechts.Text = Texte.AbbruchLaeuft;
            Protokoll.Schreibe(ProtokollStufe.Warnung, "Abbruch angefordert: " + AktiveAnzahl()
                + " Datei(en) aktiv, " + _warteschlange.Count + " wartend.");

            // ffmpeg beenden
            lock (_prozessLock)
            {
                foreach (Process p in _prozesse) { try { p.Kill(); } catch { } }
                foreach (Process p in _prozesse) { try { p.WaitForExit(3000); } catch { } }
            }
            // ffprobe beenden (Pruefung/Analyse)
            List<Process> proben;
            lock (Helfer.ProzessLock) { proben = new List<Process>(Helfer.Prozesse); }
            foreach (Process p in proben) { try { p.Kill(); } catch { } }
            foreach (Process p in proben) { try { p.WaitForExit(3000); } catch { } }

            // Nur angefangene bzw. noch nicht geprueften Zieldateien entfernen.
            List<string> nichtGeloescht = new List<string>();
            foreach (Job j in _alleJobs)
            {
                if (j.Status != JobStatus.Aktiv && j.Status != JobStatus.Pruefung) continue;
                string meldung = Aufraeumen(j);
                if (meldung != null) nichtGeloescht.Add(j.Name);
            }

            // Auftraege und Anzeigen vollstaendig zuruecksetzen
            _warteschlange.Clear();
            _pausiert = false;
            _jobs.Clear();
            foreach (Job j in _alleJobs)
            {
                j.Prozent = 0;
                j.Fehler = null;
                j.Hinweis = null;
                j.Slot = 0;
                j.Status = File.Exists(j.Ziel) ? JobStatus.Vorhanden : JobStatus.Bereit;
                _jobs.Add(j);
            }
            _anzahlGesamt = _jobs.Count;
            _anzahlFertig = 0;
            _anzahlMitUt = 0;
            _anzahlMitVideo = 0;

            _laeuft = false;
            Knoepfe(LaufZustand.Bereit);
            StatistikAktualisieren();
            _barGesamt.Value = 0;
            _lblProzent.Text = Texte.ProzentNull;
            SetzeStatus(Texte.AbgebrochenKurz, Helfer.Rot);
            if (nichtGeloescht.Count > 0)
                SetzeStatus(Texte.NichtGeloescht(nichtGeloescht.Count, nichtGeloescht[0]), Helfer.Rot);
            Protokoll.Schreibe(nichtGeloescht.Count > 0 ? ProtokollStufe.Fehler : ProtokollStufe.Info,
                "Abbruch abgeschlossen: " + _anzahlGesamt + " Datei(en) wieder bereit"
                + (nichtGeloescht.Count > 0 ? ", " + nichtGeloescht.Count + " Datei(en) konnten nicht entfernt werden (z. B. " + nichtGeloescht[0] + ")" : ""));
            _stRechts.Text = Texte.Bereit;
            _stRechts.Foreground = Helfer.TextGrau;
        }

        private void Abschluss()
        {
            _laeuft = false;
            Knoepfe(LaufZustand.Bereit);

            Zaehlung z = Zaehlen();
            int fehler = z.Fehler, fertig = _anzahlFertig, ut = _anzahlMitUt, vid = _anzahlMitVideo;
            string fehlerName = z.ErsterFehlerName, fehlerGrund = z.ErsterFehlerGrund;

            _stRechts.Text = Texte.Abschluss(fehler);
            _stRechts.Foreground = fehler > 0 ? Helfer.Rot : Helfer.Gruen;
            string text = Texte.AbschlussLinks(fertig, _anzahlGesamt, ut, vid);
            if (fehlerName != null && !string.IsNullOrEmpty(fehlerGrund))
                text += Texte.FehlerDetail(fehlerName, fehlerGrund);
            SetzeStatus(text, fehler > 0 ? Helfer.Rot : Helfer.TextGrau);
            StatistikAktualisieren();

            int sekunden = _laufStart == DateTime.MinValue ? 0 : (int)Math.Round((DateTime.Now - _laufStart).TotalSeconds);
            Protokoll.Schreibe(fehler > 0 ? ProtokollStufe.Warnung : ProtokollStufe.Erfolg,
                "Lauf beendet nach " + sekunden + " s: " + fertig + " von " + _anzahlGesamt + " Datei(en) fertig"
                + (fehler > 0 ? ", " + fehler + " Fehler" : "")
                + (ut > 0 ? ", " + ut + " ohne Untertitelspur(en)" : "")
                + (vid > 0 ? ", " + vid + " mit nur einer Videospur" : ""));
            if (fehler > 0 && fehlerName != null && !string.IsNullOrEmpty(fehlerGrund))
                Protokoll.Schreibe(ProtokollStufe.Fehler, "Erster Fehler: " + fehlerName + ": " + fehlerGrund);
            _laufStart = DateTime.MinValue;
        }

        private void StatusPruefen()
        {
            string ziel = _txtZiel.Text.Trim();
            bool da = ziel.Length > 0 && Directory.Exists(ziel);
            SetzeStatus(da ? Texte.Verbunden(ziel) : Texte.ZielFehlt(ziel), da ? Helfer.TextGrau : Helfer.Rot);
            _stRechts.Text = _laeuft ? Texte.Laeuft : Texte.Bereit;
        }

        private void OnClosing(object sender, CancelEventArgs e)
        {
            if (_toast != null) _toast.IsOpen = false;
            if (_laeuft)
            {
                e.Cancel = true;
                Abbrechen();
            }
        }
    }

    // Auswahldialog fuer die Spuren einer Datei (nur Stream Copy, keine Neukodierung).
    internal sealed class SpurDialog : Window
    {
        private const string Xaml = @"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='$TITEL$' Width='880' Height='520' MinWidth='720' MinHeight='420'
        $FENSTERKOPF$
  <Window.Resources>
    $BTNSTYLE$
  </Window.Resources>
  <Grid Margin='10'>
    <Grid.RowDefinitions>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='*'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>
    <TextBlock x:Name='LblDatei' Grid.Row='0' FontWeight='Bold' Foreground='#1F2937' Margin='0,0,0,6'/>
    <ListView x:Name='Liste' Grid.Row='1' BorderBrush='#D8DDE4' BorderThickness='1' Background='White'
              ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
      <ListView.View>
        <GridView>
          <GridViewColumn Header='$AUSWAHL$' Width='60'>
            <GridViewColumn.CellTemplate>
              <DataTemplate>
                <CheckBox IsChecked='{Binding Ausgewaehlt, Mode=TwoWay}' IsEnabled='{Binding Kompatibel}' HorizontalAlignment='Center'/>
              </DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$SPUR$' Width='200'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding Bezeichnung}' Foreground='{Binding ZeilenFarbe}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$SPRACHE$' Width='100'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding Sprache}' Foreground='{Binding ZeilenFarbe}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$CODEC$' Width='120'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding Codec}' Foreground='{Binding ZeilenFarbe}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$DETAILS$' Width='170'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding Details}' Foreground='{Binding ZeilenFarbe}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='$KOMPAT$' Width='300'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding KompatibilitaetText}' Foreground='{Binding ZeilenFarbe}' TextWrapping='Wrap'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
        </GridView>
      </ListView.View>
    </ListView>
    <TextBlock x:Name='LblInfo' Grid.Row='2' Margin='0,6,0,0' TextWrapping='Wrap' Foreground='#4B5563'/>
    <TextBlock x:Name='LblHinweis' Grid.Row='3' Margin='0,6,0,0' TextWrapping='Wrap' Foreground='#B91C1C' MaxHeight='95'/>
    <StackPanel Grid.Row='4' Orientation='Horizontal' HorizontalAlignment='Right' Margin='0,8,0,0'>
      <Button x:Name='BtnAlle' Content='$ALLE$' Style='{StaticResource Btn}' Width='200' Height='28' Margin='0,0,6,0'/>
      <Button x:Name='BtnOk' Content='$OK$' Style='{StaticResource Btn}' Width='260' Height='28' Margin='0,0,6,0'/>
      <Button x:Name='BtnAbbr' Content='$ABBR$' Style='{StaticResource Btn}' Width='110' Height='28'/>
    </StackPanel>
  </Grid>
</Window>";

        private readonly List<Spur> _spuren;

        public bool Bestaetigt { get; private set; }

        public SpurDialog(string datei, List<Spur> spuren, int kapitel)
        {
            _spuren = spuren;

            string xaml = Xaml
                .Replace("$TITEL$", Texte.SpurenTitel)
                .Replace("$AUSWAHL$", Texte.SpalteAuswahl)
                .Replace("$SPUR$", Texte.SpalteSpur)
                .Replace("$SPRACHE$", Texte.SpalteSprache)
                .Replace("$CODEC$", Texte.SpalteCodec)
                .Replace("$DETAILS$", Texte.SpalteDetails)
                .Replace("$KOMPAT$", Texte.SpalteKompatibel)
                .Replace("$ALLE$", Texte.AlleKompatiblen)
                .Replace("$OK$", Texte.Fortfahren)
                .Replace("$ABBR$", Texte.Abbrechen)
                .Replace("$BTNSTYLE$", XamlStil.Btn)
                .Replace("$FENSTERKOPF$", FensterStil.Kopf);

            Window w = (Window)XamlReader.Parse(xaml);
            Helfer.UebernehmeFenster(this, w);


            ((TextBlock)w.FindName("LblDatei")).Text = datei;
            ListView liste = (ListView)w.FindName("Liste");
            liste.ItemsSource = _spuren;

            StringBuilder hinweis = new StringBuilder();
            foreach (Spur s in spuren)
                if (!s.Kompatibel) hinweis.AppendLine(s.Bezeichnung + ": " + s.Grund);
            if (kapitel > 0) hinweis.AppendLine(Texte.KapitelHinweis(kapitel));
            ((TextBlock)w.FindName("LblHinweis")).Text = hinweis.ToString();

            int videos = 0;
            foreach (Spur s in spuren) if (s.Typ == "video") videos++;
            ((TextBlock)w.FindName("LblInfo")).Text = videos > 1 ? Texte.SpurenGeltenFuerDatei : "";

            ((Button)w.FindName("BtnAlle")).Click += delegate
            {
                foreach (Spur s in _spuren) if (s.Kompatibel) s.Ausgewaehlt = true;
            };
            ((Button)w.FindName("BtnOk")).Click += delegate { Fortfahren(); };
            ((Button)w.FindName("BtnAbbr")).Click += delegate { Bestaetigt = false; Close(); };
        }

        private void Fortfahren()
        {
            bool hatVideo = false;
            List<string> entfaellt = new List<string>();
            foreach (Spur s in _spuren)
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
            Bestaetigt = true;
            Close();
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

    // Programmprotokoll neben der EXE (portable), eine Datei je Sitzung, Aufbewahrung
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

        // Deutet eine gespeicherte Zeile; unbekanntes Format bleibt als Info erhalten.
        public static ProtokollZeile AusZeile(string roh)
        {
            ProtokollZeile z = new ProtokollZeile();
            z.Zeit = DateTime.Now;
            z.Stufe = ProtokollStufe.Info;
            z.Text = roh;
            if (roh == null || roh.Length < 20) return z;
            DateTime zeit;
            if (DateTime.TryParseExact(roh.Substring(0, 23), "yyyy-MM-dd HH:mm:ss.fff",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out zeit))
                z.Zeit = zeit;
            if (roh.Length >= 32)
            {
                string kuerzel = roh.Substring(25, 6).Trim();
                if (kuerzel == "OK") z.Stufe = ProtokollStufe.Erfolg;
                else if (kuerzel == "WARN") z.Stufe = ProtokollStufe.Warnung;
                else if (kuerzel == "FEHLER") z.Stufe = ProtokollStufe.Fehler;
                z.Text = roh.Substring(32);
            }
            return z;
        }
    }

    internal static class Protokoll
    {
#if KLEINES_LOG
        private const int MaxBytes = 4 * 1024;           // Testbuild: kleine Grenze
        private const int MaxDateien = 6;                // Testbuild: kleine Aufbewahrung
#else
        private const int MaxBytes = 5 * 1024 * 1024;    // je Datei
        private const int MaxDateien = 20;               // gesamt im Ordner
#endif
        private const int PufferGroesse = 2000;          // Zeilen im Fenster
        private const int AnzeigeZeilen = 5000;          // Zeilen beim Anzeigen einer Datei
        private const string Praefix = "mkv2mp4_";
        private const string Endung = ".log";

        private static readonly object Sperre = new object();
        private static readonly List<ProtokollZeile> Puffer = new List<ProtokollZeile>();
        private static StreamWriter _schreiber;
        private static string _datei;
        private static string _basis;
        private static int _teil;
        private static long _groesse;
        private static bool _raeumtAuf;

        // Text, falls der Ordner nicht beschreibbar ist; null = alles in Ordnung.
        public static string Fehler { get; private set; }

        public static event Action<ProtokollZeile> NeueZeile;

        // Portable: alles liegt im Unterordner Logs neben der EXE.
        public static string Ordner()
        {
            // Portable: Protokolle liegen direkt neben der EXE, ohne Unterordner.
            return Helfer.ProgrammOrdner();
        }

        public static string Datei()
        {
            lock (Sperre) { return _datei; }
        }

        public static List<ProtokollZeile> Alle()
        {
            lock (Sperre) { return new List<ProtokollZeile>(Puffer); }
        }

        // Eine neue Sitzungsdatei anlegen: mkv2mp4_2026-11-28_09-15-38.log,
        // bei Namenskollision (gleiche Sekunde, zweite Instanz) mit _2, _3 ...
        public static void Starten()
        {
            string ordner = Ordner();
            try
            {
                Directory.CreateDirectory(ordner);
                lock (Sperre)
                {
                    _basis = Praefix + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                    _teil = 1;
                    _schreiber = OeffneEindeutig(ordner, DateiName(_basis, 1), out _datei);
                    _groesse = 0;
                    Fehler = null;
                }
                Schreibe(ProtokollStufe.Info, "Protokolldatei: " + Datei());
                AufraeumenMitMeldung();
            }
            catch (Exception ex)
            {
                Fehler = ex.Message;
                Schreibe(ProtokollStufe.Warnung, "Protokoll nicht speicherbar (" + ordner + "): " + ex.Message
                    + " - Eintraege bleiben nur im Fenster.");
            }
        }

        public static void Beenden()
        {
            Schreibe(ProtokollStufe.Info, "Programm beendet");
            lock (Sperre)
            {
                if (_schreiber != null)
                {
                    try { _schreiber.Dispose(); } catch { }
                    _schreiber = null;
                }
            }
        }

        public static void Schreibe(ProtokollStufe stufe, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            List<ProtokollZeile> melden = new List<ProtokollZeile>();

            lock (Sperre)
            {
                ProtokollZeile z = new ProtokollZeile();
                z.Zeit = DateTime.Now;
                z.Stufe = stufe;
                z.Text = text;
                Puffer.Add(z);
                melden.Add(z);

                if (_schreiber != null)
                {
                    string zeile = z.AlsZeile() + Environment.NewLine;
                    int bytes = Encoding.UTF8.GetByteCount(zeile);
                    if (_groesse + bytes > MaxBytes)
                    {
                        ProtokollZeile hinweis = Rotieren();
                        if (hinweis != null) melden.Add(hinweis);
                        bytes = Encoding.UTF8.GetByteCount(zeile);
                    }
                    try
                    {
                        _schreiber.Write(zeile);
                        _groesse += bytes;
                    }
                    catch (Exception ex)
                    {
                        Fehler = ex.Message;
                        try { _schreiber.Dispose(); } catch { }
                        _schreiber = null;
                        ProtokollZeile w = new ProtokollZeile();
                        w.Zeit = DateTime.Now;
                        w.Stufe = ProtokollStufe.Warnung;
                        w.Text = "Schreiben in die Protokolldatei fehlgeschlagen: " + ex.Message + " - Eintraege bleiben nur im Fenster.";
                        Puffer.Add(w);
                        melden.Add(w);
                    }
                }
                if (Puffer.Count > PufferGroesse) Puffer.RemoveRange(0, Puffer.Count - PufferGroesse);
            }

            Action<ProtokollZeile> neu = NeueZeile;
            if (neu == null) return;
            foreach (ProtokollZeile z in melden) neu(z);
        }

        // Fortsetzungsdatei bei erreichter Groessengrenze: mkv2mp4_<start>_teil2.log
        private static ProtokollZeile Rotieren()
        {
            string ordner = Ordner();
            try
            {
                if (_schreiber != null)
                {
                    try { _schreiber.Dispose(); } catch { }
                    _schreiber = null;
                }
                _teil++;
                string ziel;
                _schreiber = OeffneEindeutig(ordner, DateiName(_basis, _teil), out ziel);
                _datei = ziel;
                _groesse = 0;

                ProtokollZeile w = new ProtokollZeile();
                w.Zeit = DateTime.Now;
                w.Stufe = ProtokollStufe.Warnung;
                w.Text = "Groessengrenze erreicht - Fortsetzung in " + Path.GetFileName(ziel) + ".";
                Puffer.Add(w);
                _schreiber.Write(w.AlsZeile() + Environment.NewLine);
                _groesse += Encoding.UTF8.GetByteCount(w.AlsZeile()) + 2;
                AufraeumenMitMeldung();
                return w;
            }
            catch (Exception ex)
            {
                Fehler = ex.Message;
                ProtokollZeile w = new ProtokollZeile();
                w.Zeit = DateTime.Now;
                w.Stufe = ProtokollStufe.Fehler;
                w.Text = "Fortsetzungsdatei konnte nicht angelegt werden: " + ex.Message;
                Puffer.Add(w);
                return w;
            }
        }

        private static string DateiName(string basis, int teil)
        {
            return basis + (teil > 1 ? "_teil" + teil : "") + Endung;
        }

        // CreateNew ist atomar: gleichzeitig gestartete Instanzen bekommen nie dieselbe Datei.
        private static StreamWriter OeffneEindeutig(string ordner, string name, out string pfad)
        {
            string stamm = name.Substring(0, name.Length - Endung.Length);
            int nummer = 1;
            while (true)
            {
                string kandidat = Path.Combine(ordner, nummer == 1 ? name : stamm + "_" + nummer + Endung);
                try
                {
                    FileStream fs = new FileStream(kandidat, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite);
                    StreamWriter w = new StreamWriter(fs, new UTF8Encoding(false));
                    w.AutoFlush = true;
                    pfad = kandidat;
                    return w;
                }
                catch (IOException)
                {
                    if (nummer >= 1000) throw;
                    nummer++;
                }
            }
        }

        private static void AufraeumenMitMeldung()
        {
            List<string> fehler = Aufraeumen();
            foreach (string f in fehler)
            {
                lock (Sperre)
                {
                    ProtokollZeile w = new ProtokollZeile();
                    w.Zeit = DateTime.Now;
                    w.Stufe = ProtokollStufe.Warnung;
                    w.Text = f;
                    Puffer.Add(w);
                }
            }
        }

        // Nur eigene Dateien (Praefix + Endung) und nie die gerade aktive entfernen.
        private static List<string> Aufraeumen()
        {
            List<string> fehler = new List<string>();
            if (_raeumtAuf) return fehler;
            _raeumtAuf = true;
            try
            {
                string ordner;
                string aktiv;
                lock (Sperre) { ordner = Ordner(); aktiv = _datei; }
                List<string> eigene = new List<string>();
                foreach (string p in Directory.GetFiles(ordner, Praefix + "*" + Endung))
                {
                    if (string.Equals(p, aktiv, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!Path.GetFileName(p).StartsWith(Praefix, StringComparison.OrdinalIgnoreCase)) continue;
                    eigene.Add(p);
                }
                if (eigene.Count <= MaxDateien - 1) return fehler;

                eigene.Sort(delegate(string a, string b)
                {
                    return File.GetLastWriteTime(a).CompareTo(File.GetLastWriteTime(b));
                });
                while (eigene.Count > MaxDateien - 1)
                {
                    string alt = eigene[0];
                    try
                    {
                        File.Delete(alt);
                    }
                    catch (Exception ex)
                    {
                        fehler.Add("Altes Protokoll nicht entfernt (" + Path.GetFileName(alt) + "): " + ex.Message);
                    }
                    eigene.RemoveAt(0);
                }
            }
            catch (Exception ex)
            {
                fehler.Add("Protokollaufbewahrung fehlgeschlagen: " + ex.Message);
            }
            finally
            {
                _raeumtAuf = false;
            }
            return fehler;
        }

        // Protokolle im Ordner, neueste zuerst (fuer die Auswahlliste im Fenster).
        public static List<ProtokollDatei> Historie()
        {
            List<ProtokollDatei> liste = new List<ProtokollDatei>();
            try
            {
                string aktiv = Datei();
                foreach (string p in Directory.GetFiles(Ordner(), Praefix + "*" + Endung))
                {
                    ProtokollDatei d = new ProtokollDatei();
                    d.Pfad = p;
                    d.Teil = TeilAusName(p);
                    d.Zeit = ZeitAusName(p);
                    d.Aktiv = string.Equals(p, aktiv, StringComparison.OrdinalIgnoreCase);
                    string text = d.Zeit.ToString("yyyy-MM-dd HH:mm:ss");
                    if (d.Teil > 1) text += "  (Teil " + d.Teil + ")";
                    if (d.Aktiv) text += "  (aktiv)";
                    d.Anzeige = text;
                    liste.Add(d);
                }
            }
            catch { }
            liste.Sort(delegate(ProtokollDatei a, ProtokollDatei b)
            {
                int v = b.Zeit.CompareTo(a.Zeit);
                if (v != 0) return v;
                return b.Pfad.CompareTo(a.Pfad);
            });
            return liste;
        }

        private static DateTime ZeitAusName(string pfad)
        {
            string n = Path.GetFileNameWithoutExtension(pfad);
            if (n.StartsWith(Praefix, StringComparison.OrdinalIgnoreCase) && n.Length >= Praefix.Length + 19)
            {
                DateTime zeit;
                if (DateTime.TryParseExact(n.Substring(Praefix.Length, 19), "yyyy-MM-dd_HH-mm-ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out zeit))
                    return zeit;
            }
            try { return File.GetLastWriteTime(pfad); } catch { return DateTime.MinValue; }
        }

        private static int TeilAusName(string pfad)
        {
            string n = Path.GetFileNameWithoutExtension(pfad);
            int i = n.IndexOf("_teil", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return 1;
            int teil;
            if (int.TryParse(n.Substring(i + 5), out teil) && teil > 1) return teil;
            return 1;
        }

        // Inhalt einer abgeschlossenen Protokolldatei zum Anzeigen.
        public static List<ProtokollZeile> DateiLesen(string pfad)
        {
            List<ProtokollZeile> zeilen = new List<ProtokollZeile>();
            try
            {
                string[] roh = File.ReadAllLines(pfad);
                int von = Math.Max(0, roh.Length - AnzeigeZeilen);
                for (int i = von; i < roh.Length; i++)
                {
                    if (roh[i].Length == 0) continue;
                    zeilen.Add(ProtokollZeile.AusZeile(roh[i]));
                }
            }
            catch { }
            return zeilen;
        }
    }

    // Eine Protokolldatei in der Auswahlliste des Fensters.
    internal sealed class ProtokollDatei
    {
        public string Pfad;
        public string Anzeige;
        public DateTime Zeit;
        public int Teil;
        public bool Aktiv;
    }

    // Eigenes Fenster fuer das Protokoll: Auswahl der Sitzungen, farbige Zeilen,
    // Kopieren, Speichern, Loeschen, Schliessen.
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
    <Grid Grid.Row='0' Margin='0,0,0,6'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='330'/>
        <ColumnDefinition Width='*'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='$PROTOKOLLE$' VerticalAlignment='Center' Foreground='#4B5563' Margin='0,0,6,0'/>
      <ComboBox x:Name='CmbDateien' Grid.Column='1' Height='24' VerticalContentAlignment='Center'/>
      <TextBlock x:Name='LblPfad' Grid.Column='2' Margin='10,0,0,0' Foreground='#4B5563'
                 VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
    </Grid>
    <RichTextBox x:Name='TxtLog' Grid.Row='1' IsReadOnly='True' BorderBrush='#D8DDE4' BorderThickness='1'
                 Background='White' FontFamily='Consolas' FontSize='11' VerticalScrollBarVisibility='Auto'
                 HorizontalScrollBarVisibility='Auto' IsDocumentEnabled='False'/>
    <StackPanel Grid.Row='2' Orientation='Horizontal' HorizontalAlignment='Right' Margin='0,8,0,0'>
      <Button x:Name='BtnKopieren' Content='$KOPIEREN$' Style='{StaticResource Btn}' Margin='0,0,6,0'/>
      <Button x:Name='BtnSpeichern' Content='$SPEICHERN$' Style='{StaticResource Btn}' Margin='0,0,6,0'/>
      <Button x:Name='BtnLoeschen' Content='$LOESCHEN$' Style='{StaticResource Btn}' Margin='0,0,6,0'/>
      <Button x:Name='BtnSchliessen' Content='$SCHLIESSEN$' Style='{StaticResource Btn}'/>
    </StackPanel>
  </Grid>
</Window>";

        private readonly RichTextBox _text;
        private readonly TextBlock _pfad;
        private readonly ComboBox _auswahl;
        private readonly Button _btnLoeschen;
        private readonly List<ProtokollDatei> _dateien = new List<ProtokollDatei>();
        private string _angezeigt;
        private bool _zeigeAktiv;
        private bool _laedt;

        public ProtokollFenster()
        {
            string xaml = Xaml
                .Replace("$TITEL$", Texte.ProtokollTitel)
                .Replace("$BTNSTYLE$", XamlStil.Btn)
                .Replace("$FENSTERKOPF$", FensterStil.Kopf)
                .Replace("$PROTOKOLLE$", Texte.Protokolle)
                .Replace("$KOPIEREN$", Texte.Kopieren)
                .Replace("$SPEICHERN$", Texte.Speichern)
                .Replace("$LOESCHEN$", Texte.Loeschen)
                .Replace("$SCHLIESSEN$", Texte.Schliessen);

            Window w = (Window)XamlReader.Parse(xaml);
            Helfer.UebernehmeFenster(this, w);
            Icon = Helfer.Logo();

            _text = (RichTextBox)w.FindName("TxtLog");
            _pfad = (TextBlock)w.FindName("LblPfad");
            _auswahl = (ComboBox)w.FindName("CmbDateien");
            _btnLoeschen = (Button)w.FindName("BtnLoeschen");

            _text.Document.Blocks.Clear();
            _auswahl.SelectionChanged += delegate { AuswahlGeaendert(); };
            ((Button)w.FindName("BtnKopieren")).Click += delegate { Kopieren(); };
            ((Button)w.FindName("BtnSpeichern")).Click += delegate { Speichern(); };
            _btnLoeschen.Click += delegate { Loeschen(); };
            ((Button)w.FindName("BtnSchliessen")).Click += delegate { Close(); };

            FuelleListe();
        }

        // Auswahlliste neu aufbauen; die bisher angezeigte Datei bleibt ausgewaehlt.
        private void FuelleListe()
        {
            _laedt = true;
            string vorher = _angezeigt;
            _dateien.Clear();
            _dateien.AddRange(Protokoll.Historie());
            // Ohne beschreibbaren Ordner gibt es keine Datei - die Sitzung trotzdem anbieten.
            bool hatAktiv = false;
            foreach (ProtokollDatei x in _dateien) if (x.Aktiv) hatAktiv = true;
            if (!hatAktiv)
            {
                ProtokollDatei sitzung = new ProtokollDatei();
                sitzung.Pfad = Protokoll.Datei();
                sitzung.Zeit = DateTime.Now;
                sitzung.Teil = 1;
                sitzung.Aktiv = true;
                sitzung.Anzeige = Texte.ProtokollNurFenster;
                _dateien.Insert(0, sitzung);
            }
            _auswahl.Items.Clear();
            int ziel = -1;
            for (int i = 0; i < _dateien.Count; i++)
            {
                ProtokollDatei d = _dateien[i];
                _auswahl.Items.Add(d.Anzeige);
                if (vorher != null && string.Equals(d.Pfad, vorher, StringComparison.OrdinalIgnoreCase)) ziel = i;
            }
            if (ziel < 0)
            {
                for (int i = 0; i < _dateien.Count; i++)
                    if (_dateien[i].Aktiv) { ziel = i; break; }
            }
            if (ziel < 0 && _dateien.Count > 0) ziel = 0;
            _auswahl.SelectedIndex = ziel;
            _laedt = false;
            if (ziel >= 0) ZeigeDatei(_dateien[ziel]);
            else
            {
                _text.Document.Blocks.Clear();
                _pfad.Text = Texte.ProtokollLeer;
                _angezeigt = null;
                _zeigeAktiv = false;
                _btnLoeschen.IsEnabled = false;
            }
        }

        private void AuswahlGeaendert()
        {
            if (_laedt) return;
            int i = _auswahl.SelectedIndex;
            if (i < 0 || i >= _dateien.Count) return;
            ZeigeDatei(_dateien[i]);
        }

        private void ZeigeDatei(ProtokollDatei d)
        {
            _text.Document.Blocks.Clear();
            _angezeigt = d.Pfad;
            _zeigeAktiv = d.Aktiv;
            if (d.Aktiv)
            {
                foreach (ProtokollZeile z in Protokoll.Alle()) ZeileAnhaengen(z);
                _pfad.Text = (d.Pfad ?? Texte.ProtokollNurFenster) + Texte.ProtokollLive;
            }
            else
            {
                foreach (ProtokollZeile z in Protokoll.DateiLesen(d.Pfad)) ZeileAnhaengen(z);
                _pfad.Text = d.Pfad;
            }
            _btnLoeschen.IsEnabled = !d.Aktiv;
        }

        private void ZeileAnhaengen(ProtokollZeile z)
        {
            Run lauf = new Run(z.AlsZeile());
            lauf.Foreground = new SolidColorBrush(z.Farbe());
            Paragraph absatz = new Paragraph(lauf);
            absatz.Margin = new Thickness(0);
            absatz.LineHeight = 15;
            _text.Document.Blocks.Add(absatz);
            _text.ScrollToEnd();
        }

        // Live nur, wenn das gerade laufende Protokoll angezeigt wird.
        public void Anhaengen(ProtokollZeile z)
        {
            if (!_zeigeAktiv) return;
            string aktiv = Protokoll.Datei();
            if (!string.Equals(aktiv, _angezeigt, StringComparison.OrdinalIgnoreCase))
            {
                FuelleListe();   // Rotation: neue Sitzungsdatei ist jetzt aktiv
                return;
            }
            ZeileAnhaengen(z);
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
            d.Filter = "Protokoll (*.log)|*.log|Textdatei (*.txt)|*.txt";
            d.FileName = _angezeigt == null ? "mkv2mp4-protokoll.log" : Path.GetFileName(_angezeigt);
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

        // Manuelles Loeschen nur nach Bestaetigung und nie fuer das laufende Protokoll.
        private void Loeschen()
        {
            int i = _auswahl.SelectedIndex;
            if (i < 0 || i >= _dateien.Count) return;
            ProtokollDatei d = _dateien[i];
            if (d.Aktiv)
            {
                MessageBox.Show(this, Texte.ProtokollAktivSchutz, Texte.ProtokollTitel);
                return;
            }
            MeldungDialog frage = new MeldungDialog(Texte.ProtokollTitel,
                Texte.ProtokollLoeschenFrage(Path.GetFileName(d.Pfad)), 1);
            frage.Owner = this;
            frage.ShowDialog();
            if (!frage.Bestaetigt) return;

            try
            {
                File.Delete(d.Pfad);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Texte.ProtokollTitel);
                return;
            }
            _angezeigt = null;
            FuelleListe();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            string quelle = null, ziel = null;
            bool autostart = false;
            bool? ueberschreiben = null;
            bool alleSpuren = false;
            string dateienArg = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-autostart", StringComparison.OrdinalIgnoreCase)) autostart = true;
                else if (string.Equals(args[i], "-quelle", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) quelle = args[++i];
                else if (string.Equals(args[i], "-ziel", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) ziel = args[++i];
                else if (string.Equals(args[i], "-ueberschreiben", StringComparison.OrdinalIgnoreCase)) ueberschreiben = true;
                else if (string.Equals(args[i], "-behalten", StringComparison.OrdinalIgnoreCase)) ueberschreiben = false;
                else if (string.Equals(args[i], "-alle", StringComparison.OrdinalIgnoreCase)) alleSpuren = true;
                else if (string.Equals(args[i], "-dateien", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) dateienArg = args[++i];
                else if (string.Equals(args[i], "-sprache", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) Texte.Setze(args[++i]);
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
                dateien = dateienArg.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            app.Run(new MainWindow(quelle, ziel, autostart, ueberschreiben, alleSpuren, dateien));
                Protokoll.Beenden();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "mkv2mp4");
            }
        }
    }
}
