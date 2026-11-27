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

namespace Mkv2Mp4
{
    internal enum JobStatus { Wartet, Aktiv, Fertig, Fehler, Vorhanden, Abgebrochen }

    internal sealed class Job : INotifyPropertyChanged
    {
        private int _prozent;
        private JobStatus _status = JobStatus.Wartet;
        private string _fehler;

        public string Name { get; set; }
        public string ZielName { get; set; }
        public string Quelle { get; set; }
        public string Ziel { get; set; }
        public long Groesse { get; set; }
        public double Dauer { get; set; }
        public int Slot { get; set; }
        public int Untertitel { get; set; }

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

        public string ProzentText
        {
            get { return _prozent + " %"; }
        }

        public string StatusText
        {
            get
            {
                switch (_status)
                {
                    case JobStatus.Aktiv: return "Aktiv " + Slot;
                    case JobStatus.Fertig: return Untertitel > 0 ? "Fertig (ohne UT)" : "Fertig";
                    case JobStatus.Fehler: return "Fehler";
                    case JobStatus.Vorhanden: return "Vorhanden";
                    case JobStatus.Abgebrochen: return "Abbruch";
                    default: return "Wartet";
                }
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
            double v = bytes;
            int i = 0;
            while (v >= 1024 && i < 4) { v /= 1024; i++; }
            if (i == 0) return bytes.ToString(CultureInfo.CurrentCulture) + " B";
            return v.ToString("N1", CultureInfo.CurrentCulture) + " " + e[i];
        }

        public static string Q(string s)
        {
            return "\"" + s.Replace("\"", "\\\"") + "\"";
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
        Title='MKV → MP4 Converter' Width='820' Height='380' MinWidth='760' MinHeight='340'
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
      <RowDefinition Height='*'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
      <RowDefinition Height='Auto'/>
    </Grid.RowDefinitions>

    <Grid Grid.Row='0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='56'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='128'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='Quelle:' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBox x:Name='TxtQuelle' Grid.Column='1' Height='24' VerticalContentAlignment='Center' Padding='4,0'/>
      <Button x:Name='BtnQuelle' Grid.Column='2' Content='Durchsuchen …' Style='{StaticResource Btn}' Margin='6,0,0,0'/>
    </Grid>

    <Grid Grid.Row='1' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='56'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='128'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='Ziel:' VerticalAlignment='Center' Foreground='#4B5563'/>
      <TextBox x:Name='TxtZiel' Grid.Column='1' Height='24' VerticalContentAlignment='Center' Padding='4,0'/>
      <Button x:Name='BtnZiel' Grid.Column='2' Content='Durchsuchen …' Style='{StaticResource Btn}' Margin='6,0,0,0'/>
    </Grid>

    <Grid Grid.Row='2' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='Auto'/>
      </Grid.ColumnDefinitions>
      <CheckBox x:Name='ChkUnter' Content='Unterordner' IsChecked='True' VerticalAlignment='Center'/>
      <TextBlock Grid.Column='1' Text='Parallele Prozesse:' Margin='14,0,6,0' VerticalAlignment='Center' Foreground='#4B5563'/>
      <ComboBox x:Name='CmbParallel' Grid.Column='2' Width='54' Height='24' SelectedIndex='2'>
        <ComboBoxItem Content='1'/><ComboBoxItem Content='2'/><ComboBoxItem Content='3'/>
      </ComboBox>
      <Button x:Name='BtnNeu' Grid.Column='4' Content='Neu einlesen' Style='{StaticResource Btn}' Margin='6,0,0,0'/>
    </Grid>

    <Grid Grid.Row='3' Margin='0,8,0,2'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='43*'/>
        <ColumnDefinition Width='57*'/>
      </Grid.ColumnDefinitions>
      <TextBlock x:Name='LblMkvKopf' Text='MKV – Quelldateien' FontWeight='Bold' Foreground='#1F2937'/>
      <TextBlock x:Name='LblMp4Kopf' Grid.Column='1' Text='MP4 – Zieldateien' FontWeight='Bold' Foreground='#1F2937'/>
    </Grid>

    <ListView x:Name='Liste' Grid.Row='4' BorderBrush='#D8DDE4' BorderThickness='1'
              Background='White' FontFamily='Segoe UI' FontSize='12' ScrollViewer.HorizontalScrollBarVisibility='Disabled'>
      <ListView.View>
        <GridView>
          <GridViewColumn Header='Dateiname' Width='190' DisplayMemberBinding='{Binding Name}'/>
          <GridViewColumn Header='Größe' Width='84'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding GroesseText}' TextAlignment='Right' Foreground='#4B5563'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
          <GridViewColumn Header='Dateiname' Width='175' DisplayMemberBinding='{Binding ZielName}'/>
          <GridViewColumn Header='Fortschritt' Width='200'>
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
          <GridViewColumn Header='Status' Width='115'>
            <GridViewColumn.CellTemplate>
              <DataTemplate><TextBlock Text='{Binding StatusText}' Foreground='{Binding StatusBrush}'/></DataTemplate>
            </GridViewColumn.CellTemplate>
          </GridViewColumn>
        </GridView>
      </ListView.View>
    </ListView>

    <Grid Grid.Row='5' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
      </Grid.ColumnDefinitions>
      <TextBlock x:Name='LblGesamt' Text='Gesamt: 0 Dateien / 0 B' Foreground='#1F2937' VerticalAlignment='Center'/>
      <TextBlock x:Name='LblFertig' Grid.Column='1' Text='Fertig: 0' Foreground='#2E9E43' Margin='14,0,0,0'/>
      <TextBlock x:Name='LblAktiv' Grid.Column='2' Text='Aktiv: 0/3' Foreground='#3B82F6' Margin='14,0,0,0'/>
      <TextBlock x:Name='LblWartend' Grid.Column='3' Text='Wartend: 0' Foreground='#4B5563' Margin='14,0,0,0'/>
      <TextBlock x:Name='LblFehler' Grid.Column='4' Text='Fehler: 0' Foreground='#DC2626' Margin='14,0,0,0' Visibility='Collapsed'/>
    </Grid>

    <Grid Grid.Row='6' Margin='0,6,0,0'>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width='52'/>
        <ColumnDefinition Width='*'/>
        <ColumnDefinition Width='48'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
        <ColumnDefinition Width='Auto'/>
      </Grid.ColumnDefinitions>
      <TextBlock Text='Gesamt:' VerticalAlignment='Center' Foreground='#4B5563'/>
      <ProgressBar x:Name='BarGesamt' Grid.Column='1' Height='12' VerticalAlignment='Center'
                   Foreground='#3B82F6' Background='#E5E7EB' BorderThickness='0'/>
      <TextBlock x:Name='LblProzent' Grid.Column='2' Text='0 %' TextAlignment='Right' VerticalAlignment='Center' Foreground='#4B5563'/>
      <Button x:Name='BtnStart' Grid.Column='3' Content='Start' Style='{StaticResource Btn}' Margin='8,0,0,0'/>
      <Button x:Name='BtnPause' Grid.Column='4' Content='Pause' Style='{StaticResource Btn}' Margin='4,0,0,0' IsEnabled='False'/>
      <Button x:Name='BtnAbbruch' Grid.Column='5' Content='Abbruch' Style='{StaticResource Btn}' Margin='4,0,0,0' IsEnabled='False'/>
    </Grid>

    <Border Grid.Row='7' Margin='0,6,0,0' Background='#EEF1F5' BorderBrush='#D8DDE4' BorderThickness='0,1,0,0' Padding='6,3'>
      <Grid>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width='*'/>
          <ColumnDefinition Width='Auto'/>
        </Grid.ColumnDefinitions>
        <TextBlock x:Name='StLinks' Text='Bereit.' Foreground='#4B5563'/>
        <TextBlock x:Name='StRechts' Grid.Column='1' Text='' Foreground='#4B5563'/>
      </Grid>
    </Border>
  </Grid>
</Window>";

        private readonly string _ffmpeg;
        private readonly string _ffprobe;

        private readonly ObservableCollection<Job> _jobs = new ObservableCollection<Job>();
        private readonly Queue<Job> _warteschlange = new Queue<Job>();
        private readonly bool[] _slots = new bool[3];
        private readonly List<Process> _prozesse = new List<Process>();
        private readonly object _prozessLock = new object();

        private TextBox _txtQuelle, _txtZiel;
        private CheckBox _chkUnter;
        private ComboBox _cmbParallel;
        private ListView _liste;
        private TextBlock _lblMkvKopf, _lblMp4Kopf, _lblGesamt, _lblFertig, _lblAktiv, _lblWartend, _lblFehler, _lblProzent;
        private ProgressBar _barGesamt;
        private Button _btnStart, _btnPause, _btnAbbruch, _btnQuelle, _btnZiel, _btnNeu;
        private TextBlock _stLinks, _stRechts;

        private volatile bool _abbrechen;
        private bool _pausiert;
        private bool _laeuft;
        private string _startQuelle, _startZiel;
        private bool _autostart;

        public MainWindow(string quelle, string ziel, bool autostart)
        {
            _startQuelle = quelle;
            _startZiel = ziel;
            _autostart = autostart;

            _ffmpeg = Helfer.FindTool("ffmpeg");
            _ffprobe = Helfer.FindTool("ffprobe");

            Window w = (Window)XamlReader.Parse(Xaml);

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
            _liste = (ListView)w.FindName("Liste");
            _lblMkvKopf = (TextBlock)w.FindName("LblMkvKopf");
            _lblMp4Kopf = (TextBlock)w.FindName("LblMp4Kopf");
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

            _liste.ItemsSource = _jobs;

            _btnQuelle.Click += delegate { OrdnerWaehlen(_txtQuelle); };
            _btnZiel.Click += delegate { OrdnerWaehlen(_txtZiel); };
            _btnNeu.Click += delegate { Einlesen(true); };
            _btnStart.Click += delegate { Starten(); };
            _btnPause.Click += delegate { PauseUmschalten(); };
            _btnAbbruch.Click += delegate { Abbrechen(); };
            Closing += OnClosing;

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
                d.Description = "Ordner wählen";
                d.ShowNewFolderButton = true;
                if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    ziel.Text = d.SelectedPath;
                    if (ziel == _txtQuelle)
                    {
                        if (string.IsNullOrEmpty(_txtZiel.Text.Trim()))
                            _txtZiel.Text = Path.Combine(d.SelectedPath, "MP4");
                        Einlesen(false);
                    }
                    else StatusPruefen();
                }
            }
        }

        // ------------------------------------------------------------ Einlesen

        private void Einlesen(bool mitMeldung)
        {
            if (_laeuft) return;

            string quelle = _txtQuelle.Text.Trim();
            if (quelle.Length == 0 || !Directory.Exists(quelle))
            {
                _stLinks.Text = "Quellordner nicht erreichbar.";
                _stLinks.Foreground = Helfer.Rot;
                return;
            }

            string ziel = _txtZiel.Text.Trim();
            if (ziel.Length == 0)
            {
                ziel = Path.Combine(quelle, "MP4");
                _txtZiel.Text = ziel;
            }

            SearchOption opt = _chkUnter.IsChecked == true ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            List<string> dateien = new List<string>();
            try { dateien.AddRange(Directory.GetFiles(quelle, "*.mkv", opt)); }
            catch (Exception ex)
            {
                _stLinks.Text = "Fehler beim Einlesen: " + ex.Message;
                _stLinks.Foreground = Helfer.Rot;
                return;
            }
            dateien.Sort(StringComparer.OrdinalIgnoreCase);

            _jobs.Clear();
            _barGesamt.Value = 0;
            _lblProzent.Text = "0 %";
            _lblFehler.Visibility = Visibility.Collapsed;

            foreach (string f in dateien)
            {
                FileInfo fi;
                try { fi = new FileInfo(f); } catch { continue; }

                Job j = new Job();
                j.Quelle = f;
                j.Name = Path.GetFileName(f);
                j.Ziel = Path.ChangeExtension(Path.Combine(ziel, Relativ(quelle, f)), ".mp4");
                j.ZielName = Path.GetFileName(j.Ziel);
                j.Groesse = fi.Length;
                if (File.Exists(j.Ziel)) { j.Status = JobStatus.Vorhanden; j.Prozent = 100; }

                _jobs.Add(j);
            }

            _lblMkvKopf.Text = "MKV – Quelldateien (" + _jobs.Count + ")";
            StatistikAktualisieren();
            _stLinks.Text = _jobs.Count == 0 ? "Keine MKV-Dateien gefunden." : _jobs.Count + " MKV-Datei(en) eingelesen.";
            _stLinks.Foreground = _jobs.Count == 0 ? Helfer.Grau : Helfer.TextGrau;
            if (mitMeldung) StatusPruefen();
        }

        private static string Relativ(string basis, string pfad)
        {
            if (pfad.StartsWith(basis, StringComparison.OrdinalIgnoreCase))
                return pfad.Substring(basis.Length).TrimStart('\\', '/');
            return Path.GetFileName(pfad);
        }

        private void StatistikAktualisieren()
        {
            int fertig = 0, aktiv = 0, wartend = 0, fehler = 0, vorhanden = 0;
            long summe = 0;
            int prozentSumme = 0;

            foreach (Job j in _jobs)
            {
                summe += j.Groesse;
                prozentSumme += j.Prozent;
                switch (j.Status)
                {
                    case JobStatus.Fertig: fertig++; vorhanden++; break;
                    case JobStatus.Aktiv: aktiv++; break;
                    case JobStatus.Wartet: wartend++; break;
                    case JobStatus.Fehler: fehler++; break;
                    case JobStatus.Vorhanden: vorhanden++; break;
                }
            }

            _lblMp4Kopf.Text = "MP4 – Zieldateien (" + vorhanden + ")";
            _lblGesamt.Text = "Gesamt: " + _jobs.Count + " Dateien / " + Helfer.Groesse(summe);
            _lblFertig.Text = "Fertig: " + fertig;
            _lblAktiv.Text = "Aktiv: " + aktiv + "/" + ParallelAnzahl();
            _lblWartend.Text = "Wartend: " + wartend;
            _lblFehler.Text = "Fehler: " + fehler;
            _lblFehler.Visibility = fehler > 0 ? Visibility.Visible : Visibility.Collapsed;

            int p = _jobs.Count == 0 ? 0 : (int)Math.Round((double)prozentSumme / _jobs.Count);
            if (p < 0) p = 0;
            if (p > 100) p = 100;
            _barGesamt.Value = p;
            _lblProzent.Text = p + " %";
        }

        private int ParallelAnzahl()
        {
            int n = _cmbParallel.SelectedIndex + 1;
            if (n < 1) n = 1;
            if (n > 3) n = 3;
            return n;
        }

        // ------------------------------------------------------------ Lauf

        private void Starten()
        {
            if (_laeuft || _jobs.Count == 0) return;
            if (_ffmpeg == null || _ffprobe == null)
            {
                _stLinks.Text = "ffmpeg/ffprobe nicht gefunden.";
                _stLinks.Foreground = Helfer.Rot;
                return;
            }

            try { Directory.CreateDirectory(_txtZiel.Text.Trim()); }
            catch (Exception ex)
            {
                _stLinks.Text = "Zielordner nicht erreichbar: " + ex.Message;
                _stLinks.Foreground = Helfer.Rot;
                return;
            }

            _warteschlange.Clear();
            foreach (Job j in _jobs)
            {
                // Alles, was weder fertig noch vorhanden ist: erneut versuchen (z. B. nach Abbruch/Fehler).
                if (j.Status == JobStatus.Fertig || j.Status == JobStatus.Vorhanden) continue;
                j.Status = JobStatus.Wartet;
                j.Prozent = 0;
                j.Fehler = null;
                j.Untertitel = 0;
                Aufraeumen(j);
                _warteschlange.Enqueue(j);
            }
            if (_warteschlange.Count == 0)
            {
                _stLinks.Text = "Nichts zu tun – alle Dateien sind fertig oder vorhanden.";
                _stLinks.Foreground = Helfer.Grau;
                return;
            }

            _laeuft = true;
            _abbrechen = false;
            _pausiert = false;
            _btnStart.IsEnabled = false;
            _btnPause.IsEnabled = true;
            _btnAbbruch.IsEnabled = true;
            _btnPause.Content = "Pause";
            _stRechts.Text = "Konvertierung läuft";
            _stRechts.Foreground = Helfer.TextGrau;

            for (int s = 0; s < 3; s++) _slots[s] = false;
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
            for (int s = 0; s < 3; s++) if (!_slots[s]) { slot = s; break; }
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
                int untertitel;
                string grund = PruefeKompatibel(j.Quelle, out untertitel);
                if (grund != null) throw new InvalidOperationException(grund);
                j.Untertitel = untertitel;

                double dauer;
                if (!DauerErmitteln(j.Quelle, out dauer)) dauer = 0;
                j.Dauer = dauer;

                string ordner = Path.GetDirectoryName(j.Ziel);
                if (!string.IsNullOrEmpty(ordner) && !Directory.Exists(ordner)) Directory.CreateDirectory(ordner);

                int code = StarteFfmpeg(j);
                if (_abbrechen) { Aufraeumen(j); return; }
                if (code != 0 || !File.Exists(j.Ziel))
                    throw new InvalidOperationException("ffmpeg endete mit Code " + code);

                string pruef = PruefePakete(j.Quelle, j.Ziel);
                if (pruef != null) throw new InvalidOperationException(pruef);

                j.Prozent = 100;
                j.Status = JobStatus.Fertig;
            }
            catch (Exception ex)
            {
                if (!_abbrechen) { j.Status = JobStatus.Fehler; j.Fehler = ex.Message; }
                Aufraeumen(j);
            }
            finally
            {
                Dispatcher.Invoke(new Action(delegate
                {
                    if (j.Slot >= 1 && j.Slot <= 3) _slots[j.Slot - 1] = false;
                    j.Slot = 0;
                    j.StatusAuffrischen();
                    if (j.Status == JobStatus.Fertig && j.Untertitel > 0)
                    {
                        _stLinks.Text = j.Name + ": " + j.Untertitel + " Untertitelspur(en) nicht übernommen.";
                        _stLinks.Foreground = Helfer.TextGrau;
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

        private int StarteFfmpeg(Job j)
        {
            string args = "-nostdin -hide_banner -loglevel error -stats_period 0.5 -progress pipe:1 -nostats"
                + " -i " + Helfer.Q(j.Quelle)
                + " -map 0:v:0 -map 0:a -c copy -map_metadata 0 -movflags +faststart -y " + Helfer.Q(j.Ziel);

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
                            if (pz > 99) pz = 99;
                            if (pz < 0) pz = 0;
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

        private string PruefeKompatibel(string datei, out int untertitel)
        {
            untertitel = 0;
            string stdout, stderr;
            int code = Helfer.Run(_ffprobe, "-v error -show_entries stream=codec_type,codec_name -of csv=p=0 " + Helfer.Q(datei),
                out stdout, out stderr);
            if (code != 0) return "ffprobe konnte die Datei nicht lesen";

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

                if (typ == "video" && !hatVideo)
                {
                    hatVideo = true;
                    if (Array.IndexOf(videoOk, codec) < 0)
                        return "Videocodec '" + codec + "' passt nicht in MP4";
                }
                else if (typ == "audio")
                {
                    if (Array.IndexOf(audioOk, codec) < 0)
                        return "Tonspur-Codec '" + codec + "' passt nicht in MP4";
                }
                else if (typ == "subtitle")
                {
                    untertitel++;
                }
            }
            if (!hatVideo) return "keine Videospur";
            return null;
        }

        private bool DauerErmitteln(string datei, out double dauer)
        {
            dauer = 0;
            string stdout, stderr;
            int code = Helfer.Run(_ffprobe, "-v error -show_entries format=duration -of default=nw=1 " + Helfer.Q(datei),
                out stdout, out stderr);
            if (code != 0) return false;
            foreach (string roh in stdout.Split('\n'))
            {
                string line = roh.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                if (line.Substring(0, eq) == "duration")
                    double.TryParse(line.Substring(eq + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out dauer);
            }
            return dauer > 0;
        }

        private string PruefePakete(string quelle, string ziel)
        {
            long p1, p2; double d1, d2;
            if (!Pakete(quelle, out p1, out d1)) return "Prüfung der Quelle nicht möglich";
            if (!Pakete(ziel, out p2, out d2)) return "Prüfung der Zieldatei nicht möglich";
            if (p1 != p2) return "Videopakete weichen ab: " + p1 + " → " + p2;
            if (Math.Abs(d1 - d2) > 0.5) return "Dauer weicht ab: " + d1 + " → " + d2;
            return null;
        }

        private bool Pakete(string datei, out long pakete, out double dauer)
        {
            pakete = 0; dauer = 0;
            string stdout, stderr;
            int code = Helfer.Run(_ffprobe,
                "-v error -select_streams v:0 -count_packets -show_entries stream=nb_read_packets -show_entries format=duration -of default=nw=1 " + Helfer.Q(datei),
                out stdout, out stderr);
            if (code != 0) return false;
            foreach (string roh in stdout.Split('\n'))
            {
                string line = roh.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq);
                string v = line.Substring(eq + 1);
                if (k == "nb_read_packets") long.TryParse(v, out pakete);
                else if (k == "duration") double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out dauer);
            }
            return pakete > 0;
        }

        // ------------------------------------------------------------ Steuerung

        private void PauseUmschalten()
        {
            if (!_laeuft) return;
            _pausiert = !_pausiert;
            _btnPause.Content = _pausiert ? "Fortsetzen" : "Pause";
            _stRechts.Text = _pausiert ? "Pausiert – laufende Dateien laufen zu Ende" : "Konvertierung läuft";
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
            _stRechts.Text = "Abbruch läuft...";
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
            _btnStart.IsEnabled = true;
            _btnPause.IsEnabled = false;
            _btnAbbruch.IsEnabled = false;
            _stRechts.Text = "Abgebrochen";
            _stRechts.Foreground = Helfer.Rot;
            StatistikAktualisieren();
        }

        private void Abschluss()
        {
            _laeuft = false;
            _btnStart.IsEnabled = true;
            _btnPause.IsEnabled = false;
            _btnAbbruch.IsEnabled = false;
            _btnPause.Content = "Pause";

            int fehler = 0, fertig = 0, ut = 0;
            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Fehler) fehler++;
                if (j.Status == JobStatus.Fertig)
                {
                    fertig++;
                    if (j.Untertitel > 0) ut++;
                }
            }
            _stRechts.Text = fehler > 0 ? "Fertig mit " + fehler + " Fehler(n)" : "Konvertierung abgeschlossen";
            _stRechts.Foreground = fehler > 0 ? Helfer.Rot : Helfer.Gruen;
            _stLinks.Text = "Fertig: " + fertig + " von " + _jobs.Count + " Datei(en)."
                + (ut > 0 ? " " + ut + " Datei(en) ohne Untertitelspur(en)." : "");
            _stLinks.Foreground = fehler > 0 ? Helfer.Rot : Helfer.TextGrau;
            StatistikAktualisieren();
        }

        private void StatusPruefen()
        {
            string ziel = _txtZiel.Text.Trim();
            bool da = ziel.Length > 0 && Directory.Exists(ziel);
            _stLinks.Text = da ? "Zielordner verbunden: " + ziel : "Zielordner nicht erreichbar: " + ziel;
            _stLinks.Foreground = da ? Helfer.TextGrau : Helfer.Rot;
            _stRechts.Text = _laeuft ? "Konvertierung läuft" : "Bereit";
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
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-autostart", StringComparison.OrdinalIgnoreCase)) autostart = true;
                else if (string.Equals(args[i], "-quelle", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) quelle = args[++i];
                else if (string.Equals(args[i], "-ziel", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) ziel = args[++i];
            }

            try
            {
                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);

                Application app = new Application();
                app.Run(new MainWindow(quelle, ziel, autostart));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "mkv2mp4");
            }
        }
    }
}
