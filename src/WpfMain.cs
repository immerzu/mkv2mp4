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
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Mkv2Mp4
{
    internal enum JobStatus { Wartet, Aktiv, Fertig, Fehler, Vorhanden, Abgebrochen }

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
        public static string Laeuft { get { return W("Konvertierung läuft", "Conversion running"); } }
        public static string Pruefung(string name) { return W("Prüfung: ", "Verifying: ") + name; }
        public static string Pausiert { get { return W("Pausiert – laufende Dateien laufen zu Ende", "Paused – running files finish first"); } }
        public static string AbgebrochenKurz { get { return W("Abgebrochen", "Cancelled"); } }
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
        public static string Verworfen(int untertitel, int video)
        {
            string s = "";
            if (untertitel > 0) s += De ? untertitel + " Untertitelspur(en) nicht übernommen."
                                       : untertitel + " subtitle track(s) not copied.";
            if (video > 0) s += (s.Length > 0 ? " " : "") + (De ? video + " weitere Videospur(en) nicht übernommen."
                                                                : video + " extra video track(s) not copied.");
            return s;
        }

        public static string Verbunden(string pfad) { return W("Zielordner verbunden: ", "Target folder connected: ") + pfad; }

        // Status einer Datei
        public static string Status(JobStatus s, int slot, int untertitel, int video)
        {
            switch (s)
            {
                case JobStatus.Aktiv: return W("Aktiv ", "Active ") + slot;
                case JobStatus.Fertig:
                    if (untertitel > 0) return W("Fertig (ohne UT)", "Done (no subs)");
                    if (video > 0) return W("Fertig (1. Video)", "Done (1st video)");
                    return W("Fertig", "Done");
                case JobStatus.Fehler: return W("Fehler", "Error");
                case JobStatus.Vorhanden: return W("Vorhanden", "Present");
                case JobStatus.Abgebrochen: return W("Abbruch", "Cancelled");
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
        public static string DauerWeicht(double a, double b) { return W("Dauer weicht ab: ", "duration differs: ") + a + " → " + b; }
    }

    internal sealed class Job : INotifyPropertyChanged
    {
        private int _prozent;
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
                    case JobStatus.Aktiv: return Helfer.Blau;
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
                    case JobStatus.Aktiv: return Helfer.Blau;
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

        public static int Run(string exe, string args, out string stdout, out string stderr)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process p = Process.Start(psi))
            {
                Task<string> o = p.StandardOutput.ReadToEndAsync();
                Task<string> e = p.StandardError.ReadToEndAsync();
                p.WaitForExit();
                stdout = o.Result;
                stderr = e.Result;
                return p.ExitCode;
            }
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
  <Style x:Key='Btn' TargetType='Button'>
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
  </Style>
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
      <Image x:Name='LogoBild' Grid.Column='2' Width='36' Height='36' VerticalAlignment='Center' HorizontalAlignment='Right'/>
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
      <Button x:Name='BtnNeu' Grid.Column='4' Content='$NEU$' Style='{StaticResource Btn}' Margin='6,0,0,0'/>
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
                               Foreground='{Binding BalkenBrush}' Background='#E5E7EB' BorderThickness='0' VerticalAlignment='Center'/>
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
        private readonly object _prozessLock = new object();

        private TextBox _txtQuelle, _txtZiel;
        private CheckBox _chkUnter;
        private ComboBox _cmbParallel;
        private ListView _liste;
        private TextBlock _lblMkvKopf, _lblMp4Kopf, _lblZaehler, _lblGesamt, _lblFertig, _lblAktiv, _lblWartend, _lblFehler, _lblProzent;
        private ProgressBar _barGesamt;
        private Button _btnStart, _btnPause, _btnAbbruch, _btnQuelle, _btnZiel, _btnNeu;
        private TextBlock _stLinks, _stRechts;

        private volatile bool _abbrechen;
        private bool _pausiert;
        private bool _laeuft;
        private string _startQuelle, _startZiel;
        private bool _autostart;
        private bool? _ueberschreiben;

        // Gesamtzahlen bleiben erhalten, auch wenn fertige Dateien aus der Liste verschwinden.
        private int _anzahlGesamt, _anzahlFertig, _anzahlMitUt, _anzahlMitVideo;
        private long _bytesGesamt;

        // Logo aus der eingebetteten Ressource (build.ps1: /resource:src\logo.png,Mkv2Mp4.logo.png)
        private static ImageSource LogoLaden()
        {
            using (Stream s = typeof(MainWindow).Assembly.GetManifestResourceStream("Mkv2Mp4.logo.png"))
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

        private static string XamlBauen()
        {
            return Xaml
                .Replace("$TITEL$", Texte.Titel)
                .Replace("$APPTITEL$", Texte.Titel)
                .Replace("$QUELLE$", Texte.Quelle)
                .Replace("$ZIEL$", Texte.Ziel)
                .Replace("$DURCH$", Texte.Durchsuchen)
                .Replace("$UNTER$", Texte.Unterordner)
                .Replace("$PARALLEL$", Texte.Parallel)
                .Replace("$NEU$", Texte.NeuEinlesen)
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

        public MainWindow(string quelle, string ziel, bool autostart, bool? ueberschreiben)
        {
            _startQuelle = quelle;
            _startZiel = ziel;
            _autostart = autostart;
            _ueberschreiben = ueberschreiben;

            _ffmpeg = Helfer.FindTool("ffmpeg");
            _ffprobe = Helfer.FindTool("ffprobe");

            Window w = (Window)XamlReader.Parse(XamlBauen());

            // Inhalte des geparsten Fensters übernehmen
            Content = w.Content;
            Title = w.Title;
            Width = w.Width;
            Height = w.Height;
            MinWidth = w.MinWidth;
            MinHeight = w.MinHeight;
            WindowStartupLocation = w.WindowStartupLocation;
            FontFamily = w.FontFamily;
            FontSize = w.FontSize;
            Background = w.Background;
            UseLayoutRounding = w.UseLayoutRounding;
            SnapsToDevicePixels = w.SnapsToDevicePixels;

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
            _stLinks = (TextBlock)w.FindName("StLinks");
            _stRechts = (TextBlock)w.FindName("StRechts");

            Image logo = (Image)w.FindName("LogoBild");
            if (logo != null) logo.Source = LogoLaden();

            _liste.ItemsSource = _jobs;

            _btnQuelle.Click += delegate { OrdnerWaehlen(_txtQuelle); };
            _btnZiel.Click += delegate { OrdnerWaehlen(_txtZiel); };
            _btnNeu.Click += delegate { Einlesen(true); };
            _btnStart.Click += delegate { Starten(); };
            _btnPause.Click += delegate { PauseUmschalten(); };
            _btnAbbruch.Click += delegate { Abbrechen(); };
            Closing += OnClosing;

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
                    if (ziel == _txtQuelle) Einlesen(false);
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
            Einlesen(false);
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

            int uebersprungen;
            List<string> dateien;
            try { dateien = SucheMkv(quelle, _chkUnter.IsChecked == true, out uebersprungen); }
            catch (Exception ex)
            {
                SetzeStatus(Texte.EinleseFehler(ex.Message), Helfer.Rot);
                return;
            }

            _jobs.Clear();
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
                FileInfo fi;
                try { fi = new FileInfo(f); } catch { continue; }

                Job j = new Job();
                j.Quelle = f;
                j.Name = Path.GetFileName(f);
                j.Ziel = ziel.Length == 0
                    ? Path.ChangeExtension(f, ".mp4")
                    : Path.Combine(ziel, Path.GetFileNameWithoutExtension(f) + ".mp4");
                j.ZielName = Path.GetFileName(j.Ziel);
                j.Groesse = fi.Length;
                if (File.Exists(j.Ziel)) { j.Status = JobStatus.Vorhanden; j.Prozent = 0; }

                _jobs.Add(j);
                _bytesGesamt += j.Groesse;
            }
            _anzahlGesamt = _jobs.Count;

            _lblMkvKopf.Text = Texte.MitAnzahl(Texte.MkvKopf, _anzahlGesamt);
            StatistikAktualisieren();
            string status = _anzahlGesamt == 0 ? Texte.KeineMkv : Texte.Eingelesen(_anzahlGesamt);
            if (uebersprungen > 0) status += Texte.OrdnerUebersprungen(uebersprungen);
            SetzeStatus(status, _anzahlGesamt == 0 ? Helfer.Grau : Helfer.TextGrau);
            if (mitMeldung) StatusPruefen();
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
                    MessageBoxResult antwort = MessageBox.Show(
                        Texte.UeberschreibenFrage(vorhanden.Count), Texte.Titel,
                        MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (antwort == MessageBoxResult.Cancel) return;
                    entscheidung = antwort == MessageBoxResult.Yes;
                }
                ueberschreiben = entscheidung.Value;
            }

            _warteschlange.Clear();
            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Fertig) continue;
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
                j.WeitereVideo = 0;
                j.Untertitel = 0;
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
            _abbrechen = false;
            _pausiert = false;
            Knoepfe(LaufZustand.Laeuft);
            _stRechts.Text = Texte.Laeuft;
            _stRechts.Foreground = Helfer.TextGrau;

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
            try
            {
                int untertitel, weitereVideo;
                string grund = PruefeKompatibel(j.Quelle, out untertitel, out weitereVideo);
                if (grund != null) throw new InvalidOperationException(grund);
                j.Untertitel = untertitel;
                j.WeitereVideo = weitereVideo;

                double dauer;
                if (!DauerErmitteln(j.Quelle, out dauer)) dauer = 0;
                j.Dauer = dauer;

                string ordner = Path.GetDirectoryName(j.Ziel);
                if (!string.IsNullOrEmpty(ordner) && !Directory.Exists(ordner)) Directory.CreateDirectory(ordner);

                int code = StarteFfmpeg(j);
                if (_abbrechen) { Aufraeumen(j); return; }
                if (code != 0 || !File.Exists(j.Ziel))
                    throw new InvalidOperationException(Texte.FfmpegCode(code));

                // Remux ist fertig: Anzeige auf 100 %, waehrend die Pruefung noch laeuft.
                j.Prozent = 100;
                Dispatcher.Invoke(new Action(delegate { SetzeStatus(Texte.Pruefung(j.Name), Helfer.TextGrau); }));

                string pruef = PruefePakete(j.Quelle, j.Ziel);
                if (pruef != null) throw new InvalidOperationException(pruef);

                j.Hinweis = Texte.Verworfen(untertitel, weitereVideo);
                j.Status = JobStatus.Fertig;
            }
            catch (Exception ex)
            {
                if (!_abbrechen) { j.Status = JobStatus.Fehler; j.Fehler = ex.Message; j.Hinweis = ex.Message; }
                Aufraeumen(j);
            }
            finally
            {
                Dispatcher.Invoke(new Action(delegate
                {
                    if (j.Slot >= 1 && j.Slot <= MaxSlots) _slots[j.Slot - 1] = false;
                    j.Slot = 0;
                    j.StatusAuffrischen();
                    if (j.Status == JobStatus.Fertig)
                    {
                        if (j.Hinweis != null && j.Hinweis.Length > 0)
                            SetzeStatus(j.Name + ": " + j.Hinweis, Helfer.TextGrau);
                        _anzahlFertig++;
                        if (j.Untertitel > 0) _anzahlMitUt++;
                        if (j.WeitereVideo > 0) _anzahlMitVideo++;
                        _jobs.Remove(j);
                    }
                    StatistikAktualisieren();
                    if (!_abbrechen && !_pausiert) StarteNaechsten();
                }));
            }
        }

        private void Aufraeumen(Job j)
        {
            try { if (File.Exists(j.Ziel)) File.Delete(j.Ziel); } catch { }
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

        private int StarteFfmpeg(Job j)
        {
            string movflags = IstNetzwerkpfad(j.Ziel) ? "" : " -movflags +faststart";
            string args = "-nostdin -hide_banner -loglevel error -stats_period 0.5 -progress pipe:1 -nostats"
                + " -i " + Helfer.Q(j.Quelle)
                + " -map 0:v:0 -map 0:a -c copy -map_metadata 0" + movflags + " -y " + Helfer.Q(j.Ziel);

            ProcessStartInfo psi = new ProcessStartInfo(_ffmpeg, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            Process p = Process.Start(psi);
            lock (_prozessLock) { _prozesse.Add(p); }

            Task<string> fehlerTask = p.StandardError.ReadToEndAsync();
            string line;
            while ((line = p.StandardOutput.ReadLine()) != null)
            {
                if (_abbrechen) { try { p.Kill(); } catch { } break; }
                if (line.StartsWith("out_time_"))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0)
                    {
                        double us;
                        if (double.TryParse(line.Substring(eq + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out us))
                        {
                            int pz = 0;
                            if (j.Dauer > 0.1) pz = (int)Math.Round(us / (j.Dauer * 1000000.0) * 100.0);
                            pz = Helfer.Klemme(pz, 99);
                            if (pz != j.Prozent)
                            {
                                Job zeile = j;
                                int wert = pz;
                                Dispatcher.Invoke(new Action(delegate
                                {
                                    zeile.Prozent = wert;
                                    StatistikAktualisieren();
                                }));
                            }
                        }
                    }
                }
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

        private string PruefeKompatibel(string datei, out int untertitel, out int weitereVideo)
        {
            untertitel = 0;
            weitereVideo = 0;
            string stdout;
            if (!Probe("-show_entries stream=codec_type,codec_name -of csv=p=0 " + Helfer.Q(datei), out stdout))
                return Texte.ProbeFehlt;

            string[] videoOk = new string[] { "h264", "hevc", "mpeg4", "av1", "vp9" };
            string[] audioOk = new string[] { "aac", "ac3", "eac3", "mp3", "alac", "opus", "flac" };
            string[] typen = new string[] { "video", "audio", "subtitle", "data", "attachment" };

            bool hatVideo = false;
            foreach (string roh in stdout.Split('\n'))
            {
                string line = roh.Trim();
                if (line.Length == 0) continue;
                string[] t = line.Split(',');
                if (t.Length < 2) continue;

                string a = t[0].Trim();
                string b = t[1].Trim();
                string typ, codec;
                if (Array.IndexOf(typen, a) >= 0) { typ = a; codec = b; }
                else { typ = b; codec = a; }

                if (typ == "video")
                {
                    if (!hatVideo)
                    {
                        hatVideo = true;
                        if (Array.IndexOf(videoOk, codec) < 0)
                            return Texte.VideoPasstNicht(codec);
                    }
                    else
                    {
                        weitereVideo++;
                    }
                }
                else if (typ == "audio")
                {
                    if (Array.IndexOf(audioOk, codec) < 0)
                        return Texte.TonPasstNicht(codec);
                }
                else if (typ == "subtitle")
                {
                    untertitel++;
                }
            }
            if (!hatVideo) return Texte.KeinVideo;
            return null;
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

        private string PruefePakete(string quelle, string ziel)
        {
            long p1, p2; double d1, d2;
            if (!Pakete(quelle, out p1, out d1)) return Texte.QuellePruefung;
            if (!Pakete(ziel, out p2, out d2)) return Texte.ZielPruefung;
            if (p1 != p2) return Texte.PaketeWeichen(p1, p2);
            if (Math.Abs(d1 - d2) > 0.5) return Texte.DauerWeicht(d1, d2);
            return null;
        }

        private bool Pakete(string datei, out long pakete, out double dauer)
        {
            pakete = 0; dauer = 0;
            string stdout;
            if (!Probe("-select_streams v:0 -count_packets -show_entries stream=nb_read_packets -show_entries format=duration -of default=nw=1 " + Helfer.Q(datei), out stdout))
                return false;
            Dictionary<string, string> werte = Helfer.Werte(stdout);
            string v;
            if (werte.TryGetValue("nb_read_packets", out v)) long.TryParse(v, out pakete);
            if (werte.TryGetValue("duration", out v))
                double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out dauer);
            return pakete > 0;
        }

        // ------------------------------------------------------------ Steuerung

        private void PauseUmschalten()
        {
            if (!_laeuft) return;
            _pausiert = !_pausiert;
            Knoepfe(_pausiert ? LaufZustand.Pausiert : LaufZustand.Laeuft);
            _stRechts.Text = _pausiert ? Texte.Pausiert : Texte.Laeuft;
            if (!_pausiert)
            {
                int frei = ParallelAnzahl() - AktiveAnzahl();
                for (int k = 0; k < frei; k++) StarteNaechsten();
            }
        }

        private int AktiveAnzahl()
        {
            int n = 0;
            foreach (Job j in _jobs) if (j.Status == JobStatus.Aktiv) n++;
            return n;
        }

        private void Abbrechen()
        {
            if (!_laeuft) return;
            _abbrechen = true;
            _stRechts.Text = Texte.AbbruchLaeuft;
            lock (_prozessLock)
            {
                foreach (Process p in _prozesse) { try { p.Kill(); } catch { } }
            }
            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Aktiv || j.Status == JobStatus.Wartet)
                    j.Status = JobStatus.Abgebrochen;
            }
            _warteschlange.Clear();
            _laeuft = false;
            Knoepfe(LaufZustand.Bereit);
            _stRechts.Text = Texte.AbgebrochenKurz;
            _stRechts.Foreground = Helfer.Rot;
            StatistikAktualisieren();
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
            if (_laeuft)
            {
                e.Cancel = true;
                Abbrechen();
            }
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
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-autostart", StringComparison.OrdinalIgnoreCase)) autostart = true;
                else if (string.Equals(args[i], "-quelle", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) quelle = args[++i];
                else if (string.Equals(args[i], "-ziel", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) ziel = args[++i];
                else if (string.Equals(args[i], "-ueberschreiben", StringComparison.OrdinalIgnoreCase)) ueberschreiben = true;
                else if (string.Equals(args[i], "-behalten", StringComparison.OrdinalIgnoreCase)) ueberschreiben = false;
                else if (string.Equals(args[i], "-sprache", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) Texte.Setze(args[++i]);
            }

            try
            {
                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);

                Application app = new Application();
                app.Run(new MainWindow(quelle, ziel, autostart, ueberschreiben));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "mkv2mp4");
            }
        }
    }
}
