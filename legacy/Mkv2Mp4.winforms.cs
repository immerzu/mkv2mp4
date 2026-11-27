using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mkv2Mp4
{
    internal enum JobStatus { Wartet, Aktiv, Fertig, Fehler, Vorhanden, Abgebrochen }

    internal sealed class Job
    {
        public int Index;
        public string Quelle;
        public string Ziel;
        public string Name;
        public string ZielName;
        public long Groesse;
        public double Dauer;
        public int Prozent;
        public int Slot;
        public JobStatus Status = JobStatus.Wartet;
        public string Fehler;
    }

    internal static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string quelle = null, ziel = null;
            bool autostart = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-autostart", StringComparison.OrdinalIgnoreCase)) autostart = true;
                else if (string.Equals(args[i], "-quelle", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) quelle = args[++i];
                else if (string.Equals(args[i], "-ziel", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) ziel = args[++i];
            }
            Application.Run(new MainForm(quelle, ziel, autostart));
        }
    }

    internal sealed class MainForm : Form
    {
        // Designmasse gelten fuer 96 DPI; Skaliere() rechnet sie auf die echte DPI um.
        private int S(int v) { return v; }

        private readonly List<object[]> _design = new List<object[]>();

        // ---- Farben ----
        private static readonly Color Blau = Color.FromArgb(59, 130, 246);
        private static readonly Color Gruen = Color.FromArgb(46, 160, 67);
        private static readonly Color Grau = Color.FromArgb(156, 163, 175);
        private static readonly Color Rot = Color.FromArgb(220, 38, 38);
        private static readonly Color Zebra = Color.FromArgb(247, 249, 252);
        private static readonly Color TextGrau = Color.FromArgb(75, 85, 99);
        private static readonly Color Linie = Color.FromArgb(216, 221, 228);

        // ---- Controls ----
        private readonly TextBox _txtQuelle;
        private readonly TextBox _txtZiel;
        private readonly Button _btnQuelle;
        private readonly Button _btnZiel;
        private readonly CheckBox _chkUnterordner;
        private readonly ComboBox _cmbParallel;
        private readonly Button _btnNeu;
        private readonly Label _lblMkvKopf;
        private readonly Label _lblMp4Kopf;
        private readonly ListView _liste;
        private readonly Label _lblGesamt;
        private readonly Label _lblFertig;
        private readonly Label _lblAktiv;
        private readonly Label _lblWartend;
        private readonly Label _lblFehler;
        private readonly ProgressBar _barGesamt;
        private readonly Label _lblProzent;
        private readonly Button _btnStart;
        private readonly Button _btnPause;
        private readonly Button _btnAbbruch;
        private readonly StatusStrip _status;
        private readonly ToolStripStatusLabel _stLinks;
        private readonly ToolStripStatusLabel _stRechts;

        private readonly string _ffmpeg;
        private readonly string _ffprobe;

        private readonly List<Job> _jobs = new List<Job>();
        private readonly Queue<Job> _warteschlange = new Queue<Job>();
        private readonly bool[] _slots = new bool[3];
        private readonly List<Process> _prozesse = new List<Process>();
        private readonly object _prozessLock = new object();

        private volatile bool _abbrechen;
        private bool _pausiert;
        private bool _laeuft;

        public MainForm(string quelle, string ziel, bool autostart)
        {
            Text = "MKV → MP4 Converter";
            ClientSize = new Size(820, 360);
            MinimumSize = new Size(760, 340);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(250, 251, 253);

            _ffmpeg = FindTool("ffmpeg");
            _ffprobe = FindTool("ffprobe");

            Controls.Add(NeuesLabel("Quelle:", 8, 10, 52));

            _txtQuelle = new TextBox();
            _txtQuelle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_txtQuelle);
            Setze(_txtQuelle, 62, 7, 616, 23);

            _btnQuelle = NeuerKnopf("Durchsuchen …", 684, 6, 128, 26);
            _btnQuelle.Click += delegate { OrdnerWaehlen(_txtQuelle); };
            Controls.Add(_btnQuelle);

            Controls.Add(NeuesLabel("Ziel:", 8, 36, 52));

            _txtZiel = new TextBox();
            _txtZiel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_txtZiel);
            Setze(_txtZiel, 62, 33, 616, 23);

            _btnZiel = NeuerKnopf("Durchsuchen …", 684, 32, 128, 26);
            _btnZiel.Click += delegate { OrdnerWaehlen(_txtZiel); };
            Controls.Add(_btnZiel);

            _chkUnterordner = new CheckBox();
            _chkUnterordner.Text = "Unterordner";
            _chkUnterordner.AutoSize = true;
            _chkUnterordner.Checked = true;
            _chkUnterordner.ForeColor = TextGrau;
            Controls.Add(_chkUnterordner);
            Setze(_chkUnterordner, 62, 62, 90, 20);

            Controls.Add(NeuesLabel("Parallele Prozesse:", 160, 64, 110));

            _cmbParallel = new ComboBox();
            _cmbParallel.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbParallel.Items.AddRange(new object[] { "1", "2", "3" });
            _cmbParallel.SelectedIndex = 2;
            Controls.Add(_cmbParallel);
            Setze(_cmbParallel, 276, 61, 56, 23);

            _btnNeu = NeuerKnopf("Neu einlesen", 684, 58, 128, 26);
            _btnNeu.Click += delegate { Einlesen(true); };
            Controls.Add(_btnNeu);

            _lblMkvKopf = new Label();
            _lblMkvKopf.Text = "MKV – Quelldateien";
            _lblMkvKopf.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            _lblMkvKopf.ForeColor = Color.FromArgb(31, 41, 55);
            Controls.Add(_lblMkvKopf);
            Setze(_lblMkvKopf, 8, 90, 340, 18);

            _lblMp4Kopf = new Label();
            _lblMp4Kopf.Text = "MP4 – Zieldateien";
            _lblMp4Kopf.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            _lblMp4Kopf.ForeColor = Color.FromArgb(31, 41, 55);
            _lblMp4Kopf.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_lblMp4Kopf);
            Setze(_lblMp4Kopf, 360, 90, 452, 18);

            _liste = new ListView();
            _liste.View = View.Details;
            _liste.FullRowSelect = true;
            _liste.HideSelection = false;
            _liste.MultiSelect = false;
            _liste.GridLines = false;
            _liste.BorderStyle = BorderStyle.FixedSingle;
            _liste.BackColor = Color.White;
            _liste.ShowItemToolTips = true;
            _liste.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _liste.OwnerDraw = true;
            _liste.DrawColumnHeader += KopfZeichnen;
            _liste.DrawItem += ZeileZeichnen;
            _liste.DrawSubItem += ZelleZeichnen;
            _liste.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _liste.Columns.Add("Dateiname", 190);
            _liste.Columns.Add("Größe", 84);
            _liste.Columns.Add("Dateiname", 190);
            _liste.Columns.Add("Fortschritt", 240);
            _liste.Columns.Add("Status", 90);

            ImageList il = new ImageList();
            il.ImageSize = new Size(1, 24);
            _liste.SmallImageList = il;
            Controls.Add(_liste);
            Setze(_liste, 8, 108, 804, 162);

            _lblGesamt = new Label();
            _lblGesamt.Text = "Gesamt: 0 Dateien / 0 B";
            _lblGesamt.ForeColor = Color.FromArgb(31, 41, 55);
            _lblGesamt.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(_lblGesamt);
            Setze(_lblGesamt, 8, 276, 264, 18);

            _lblFertig = StatistikLabel("Fertig: 0", 280, Gruen);
            _lblAktiv = StatistikLabel("Aktiv: 0/3", 390, Blau);
            _lblWartend = StatistikLabel("Wartend: 0", 500, TextGrau);
            _lblFehler = StatistikLabel("Fehler: 0", 620, Rot);
            _lblFehler.Visible = false;

            Controls.Add(NeuesLabel("Gesamt:", 8, 300, 52));

            _barGesamt = new ProgressBar();
            _barGesamt.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_barGesamt);
            Setze(_barGesamt, 62, 302, 464, 14);

            _lblProzent = new Label();
            _lblProzent.Text = "0 %";
            _lblProzent.TextAlign = ContentAlignment.MiddleRight;
            _lblProzent.ForeColor = TextGrau;
            _lblProzent.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(_lblProzent);
            Setze(_lblProzent, 532, 300, 48, 18);

            _btnStart = NeuerKnopf("Start", 586, 296, 72, 28);
            _btnStart.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnStart.Click += delegate { Starten(); };
            Controls.Add(_btnStart);

            _btnPause = NeuerKnopf("Pause", 662, 296, 72, 28);
            _btnPause.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnPause.Enabled = false;
            _btnPause.Click += delegate { PauseUmschalten(); };
            Controls.Add(_btnPause);

            _btnAbbruch = NeuerKnopf("Abbruch", 738, 296, 74, 28);
            _btnAbbruch.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnAbbruch.Enabled = false;
            _btnAbbruch.Click += delegate { Abbrechen(); };
            Controls.Add(_btnAbbruch);

            _status = new StatusStrip();
            _status.SizingGrip = false;
            _stLinks = new ToolStripStatusLabel("Bereit.");
            _stLinks.Spring = true;
            _stLinks.TextAlign = ContentAlignment.MiddleLeft;
            _stRechts = new ToolStripStatusLabel("");
            _status.Items.Add(_stLinks);
            _status.Items.Add(_stRechts);
            Controls.Add(_status);

            if (!string.IsNullOrEmpty(quelle)) _txtQuelle.Text = quelle;
            if (!string.IsNullOrEmpty(ziel)) _txtZiel.Text = ziel;

            Resize += delegate { LayoutAnpassen(); };
            FormClosing += OnFormClosing;

            if (autostart)
            {
                Shown += delegate
                {
                    Einlesen(false);
                    if (_jobs.Count > 0) Starten();
                    BeginInvoke(new Action(delegate { _liste.SelectedItems.Clear(); }));
                };
            }

            LayoutAnpassen();
        }

        // ------------------------------------------------------------ Layout

        private void Setze(Control c, int x, int y, int w, int h)
        {
            c.Location = new Point(x, y);
            c.Size = new Size(w, h);
        }

        // ------------------------------------------------------------ Aufbau

        private Label NeuesLabel(string text, int x, int y, int breite)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.ForeColor = Color.FromArgb(55, 65, 81);
            Setze(l, x, y, breite, 18);
            return l;
        }

        private Label StatistikLabel(string text, int x, Color farbe)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = farbe;
            l.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(l);
            Setze(l, x, 276, 104, 18);
            return l;
        }

        private Button NeuerKnopf(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Linie;
            b.FlatAppearance.BorderSize = 1;
            b.BackColor = Color.White;
            b.ForeColor = Color.FromArgb(31, 41, 55);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 243, 248);
            b.Cursor = Cursors.Hand;
            Controls.Add(b);
            Setze(b, x, y, w, h);
            return b;
        }

        private void LayoutAnpassen()
        {
            if (_liste == null || _liste.Columns.Count < 5) return;
            int breite = _liste.ClientSize.Width;
            if (breite < S(400)) return;

            int links = (int)(breite * 0.43);
            int groesse = S(76);
            _lblMp4Kopf.Location = new Point(S(8) + links, S(90));

            int rest = breite - links - groesse;
            int mp4Name = (int)(rest * 0.40);
            int fortschritt = (int)(rest * 0.42);
            int statusB = rest - mp4Name - fortschritt;

            _liste.Columns[0].Width = links - groesse - 4;
            _liste.Columns[1].Width = groesse;
            _liste.Columns[2].Width = mp4Name;
            _liste.Columns[3].Width = fortschritt;
            _liste.Columns[4].Width = statusB;
        }

        // ------------------------------------------------------------ Hilfen

        private static string FindTool(string name)
        {
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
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

        private static string Q(string s)
        {
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }

        private static int Run(string exe, string args, out string stdout, out string stderr)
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

        private static string Groesse(long bytes)
        {
            string[] e = new string[] { "B", "KB", "MB", "GB", "TB" };
            double v = bytes;
            int i = 0;
            while (v >= 1024 && i < 4) { v /= 1024; i++; }
            if (i == 0) return bytes.ToString(CultureInfo.CurrentCulture) + " B";
            return v.ToString("N1", CultureInfo.CurrentCulture) + " " + e[i];
        }

        private static string StatusText(Job j)
        {
            switch (j.Status)
            {
                case JobStatus.Aktiv: return "Aktiv " + j.Slot;
                case JobStatus.Fertig: return "Fertig";
                case JobStatus.Fehler: return "Fehler";
                case JobStatus.Vorhanden: return "Vorhanden";
                case JobStatus.Abgebrochen: return "Abbruch";
                default: return "Wartet";
            }
        }

        private static Color StatusFarbe(Job j)
        {
            switch (j.Status)
            {
                case JobStatus.Aktiv: return Blau;
                case JobStatus.Fertig: return Gruen;
                case JobStatus.Fehler: return Rot;
                case JobStatus.Vorhanden: return Grau;
                case JobStatus.Abgebrochen: return Grau;
                default: return Grau;
            }
        }

        private void OrdnerWaehlen(TextBox ziel)
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "Ordner wählen";
                d.ShowNewFolderButton = true;
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    ziel.Text = d.SelectedPath;
                    if (ziel == _txtQuelle)
                    {
                        if (string.IsNullOrEmpty(_txtZiel.Text.Trim()))
                            _txtZiel.Text = Path.Combine(d.SelectedPath, "MP4");
                        Einlesen(false);
                    }
                    else
                    {
                        StatusPruefen();
                    }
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
                _stLinks.ForeColor = Rot;
                return;
            }

            string ziel = _txtZiel.Text.Trim();
            if (ziel.Length == 0)
            {
                ziel = Path.Combine(quelle, "MP4");
                _txtZiel.Text = ziel;
            }

            SearchOption opt = _chkUnterordner.Checked ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            List<string> dateien = new List<string>();
            try { dateien.AddRange(Directory.GetFiles(quelle, "*.mkv", opt)); }
            catch (Exception ex)
            {
                _stLinks.Text = "Fehler beim Einlesen: " + ex.Message;
                _stLinks.ForeColor = Rot;
                return;
            }
            dateien.Sort(StringComparer.OrdinalIgnoreCase);

            _jobs.Clear();
            _liste.Items.Clear();
            _barGesamt.Value = 0;
            _lblProzent.Text = "0 %";
            _lblFehler.Visible = false;

            int i = 0;
            foreach (string f in dateien)
            {
                FileInfo fi;
                try { fi = new FileInfo(f); } catch { continue; }

                Job j = new Job();
                j.Index = i;
                j.Quelle = f;
                j.Name = Path.GetFileName(f);
                j.Ziel = Path.ChangeExtension(Path.Combine(ziel, Relativ(quelle, f)), ".mp4");
                j.ZielName = Path.GetFileName(j.Ziel);
                j.Groesse = fi.Length;

                if (File.Exists(j.Ziel)) { j.Status = JobStatus.Vorhanden; j.Prozent = 100; }

                ListViewItem it = new ListViewItem(j.Name);
                it.SubItems.Add(Groesse(j.Groesse));
                it.SubItems.Add(j.ZielName);
                it.SubItems.Add("");
                it.SubItems.Add(StatusText(j));
                it.Tag = j;
                it.ToolTipText = f;
                _liste.Items.Add(it);

                _jobs.Add(j);
                i++;
            }

            _lblMkvKopf.Text = "MKV – Quelldateien (" + _jobs.Count + ")";
            _liste.SelectedItems.Clear();
            StatistikAktualisieren();
            _stLinks.Text = _jobs.Count == 0 ? "Keine MKV-Dateien gefunden." : _jobs.Count + " MKV-Datei(en) eingelesen.";
            _stLinks.ForeColor = _jobs.Count == 0 ? Grau : TextGrau;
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
            int fertig = 0, aktiv = 0, wartend = 0, fehler = 0;
            long summe = 0;
            int prozentSumme = 0;

            foreach (Job j in _jobs)
            {
                summe += j.Groesse;
                prozentSumme += j.Prozent;
                switch (j.Status)
                {
                    case JobStatus.Fertig: fertig++; break;
                    case JobStatus.Aktiv: aktiv++; break;
                    case JobStatus.Wartet: wartend++; break;
                    case JobStatus.Fehler: fehler++; break;
                }
            }

            _lblGesamt.Text = "Gesamt: " + _jobs.Count + " Dateien / " + Groesse(summe);
            _lblFertig.Text = "Fertig: " + fertig;
            _lblAktiv.Text = "Aktiv: " + aktiv + "/" + ParallelAnzahl();
            _lblWartend.Text = "Wartend: " + wartend;
            _lblFehler.Text = "Fehler: " + fehler;
            _lblFehler.Visible = fehler > 0;

            int p = _jobs.Count == 0 ? 0 : (int)Math.Round((double)prozentSumme / _jobs.Count);
            if (p < 0) p = 0;
            if (p > 100) p = 100;
            _barGesamt.Value = p;
            _lblProzent.Text = p + " %";
        }

        private int ParallelAnzahl()
        {
            try { return int.Parse(_cmbParallel.Text, CultureInfo.InvariantCulture); }
            catch { return 3; }
        }

        // ------------------------------------------------------------ Lauf

        private void Starten()
        {
            if (_laeuft || _jobs.Count == 0) return;
            if (_ffmpeg == null || _ffprobe == null)
            {
                _stLinks.Text = "ffmpeg/ffprobe nicht gefunden.";
                _stLinks.ForeColor = Rot;
                return;
            }

            try { Directory.CreateDirectory(_txtZiel.Text.Trim()); }
            catch (Exception ex)
            {
                _stLinks.Text = "Zielordner nicht erreichbar: " + ex.Message;
                _stLinks.ForeColor = Rot;
                return;
            }

            _warteschlange.Clear();
            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Wartet)
                {
                    j.Prozent = 0;
                    j.Fehler = null;
                    _warteschlange.Enqueue(j);
                }
            }
            if (_warteschlange.Count == 0)
            {
                _stLinks.Text = "Nichts zu tun – alle Dateien sind fertig oder vorhanden.";
                _stLinks.ForeColor = Grau;
                return;
            }

            _laeuft = true;
            _abbrechen = false;
            _pausiert = false;
            _btnStart.Enabled = false;
            _btnPause.Enabled = true;
            _btnAbbruch.Enabled = true;
            _btnPause.Text = "Pause";
            _stRechts.Text = "Konvertierung läuft";
            _stRechts.ForeColor = TextGrau;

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
            ZeileAktualisieren(job);
            StatistikAktualisieren();

            Job aktuell = job;
            Task.Run(delegate { Arbeite(aktuell); });
        }

        private void Arbeite(Job j)
        {
            try
            {
                string grund = PruefeKompatibel(j.Quelle);
                if (grund != null) throw new InvalidOperationException(grund);

                if (!DauerErmitteln(j.Quelle, out j.Dauer)) j.Dauer = 0;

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
                Invoke(new Action(delegate
                {
                    if (j.Slot >= 1 && j.Slot <= 3) _slots[j.Slot - 1] = false;
                    j.Slot = 0;
                    ZeileAktualisieren(j);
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
                + " -i " + Q(j.Quelle)
                + " -map 0:v:0 -map 0:a -c copy -map_metadata 0 -movflags +faststart -y " + Q(j.Ziel);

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
                                j.Prozent = pz;
                                int idx = j.Index;
                                BeginInvoke(new Action(delegate
                                {
                                    if (idx < _liste.Items.Count) _liste.RedrawItems(idx, idx, false);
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

        private string PruefeKompatibel(string datei)
        {
            string stdout, stderr;
            int code = Run(_ffprobe, "-v error -show_entries stream=codec_type,codec_name -of csv=p=0 " + Q(datei),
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
            }
            if (!hatVideo) return "keine Videospur";
            return null;
        }

        private bool DauerErmitteln(string datei, out double dauer)
        {
            dauer = 0;
            string stdout, stderr;
            int code = Run(_ffprobe, "-v error -show_entries format=duration -of default=nw=1 " + Q(datei),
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
            int code = Run(_ffprobe,
                "-v error -select_streams v:0 -count_packets -show_entries stream=nb_read_packets -show_entries format=duration -of default=nw=1 " + Q(datei),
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
            _btnPause.Text = _pausiert ? "Fortsetzen" : "Pause";
            _stRechts.Text = _pausiert ? "Pausiert – laufende Dateien werden beendet" : "Konvertierung läuft";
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
                {
                    j.Status = JobStatus.Abgebrochen;
                    ZeileAktualisieren(j);
                }
            }
            _warteschlange.Clear();
            _laeuft = false;
            _btnStart.Enabled = true;
            _btnPause.Enabled = false;
            _btnAbbruch.Enabled = false;
            _stRechts.Text = "Abgebrochen";
            _stRechts.ForeColor = Rot;
            StatistikAktualisieren();
        }

        private void Abschluss()
        {
            _laeuft = false;
            _btnStart.Enabled = true;
            _btnPause.Enabled = false;
            _btnAbbruch.Enabled = false;
            _btnPause.Text = "Pause";

            int fehler = 0, fertig = 0;
            foreach (Job j in _jobs)
            {
                if (j.Status == JobStatus.Fehler) fehler++;
                if (j.Status == JobStatus.Fertig) fertig++;
            }
            _stRechts.Text = fehler > 0 ? "Fertig mit " + fehler + " Fehler(n)" : "Konvertierung abgeschlossen";
            _stRechts.ForeColor = fehler > 0 ? Rot : Gruen;
            _stLinks.Text = "Fertig: " + fertig + " von " + _jobs.Count + " Datei(en).";
            _stLinks.ForeColor = fehler > 0 ? Rot : TextGrau;
            StatistikAktualisieren();
        }

        private void StatusPruefen()
        {
            string ziel = _txtZiel.Text.Trim();
            bool da = ziel.Length > 0 && Directory.Exists(ziel);
            _stLinks.Text = da ? "Zielordner verbunden: " + ziel : "Zielordner nicht erreichbar: " + ziel;
            _stLinks.ForeColor = da ? TextGrau : Rot;
            _stRechts.Text = _laeuft ? "Konvertierung läuft" : "Bereit";
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_laeuft)
            {
                e.Cancel = true;
                Abbrechen();
            }
        }

        // ------------------------------------------------------------ Zeichnen

        private void ZeileAktualisieren(Job j)
        {
            if (j.Index < 0 || j.Index >= _liste.Items.Count) return;
            ListViewItem it = _liste.Items[j.Index];
            it.SubItems[4].Text = StatusText(j);
            it.ToolTipText = j.Quelle;
            _liste.RedrawItems(j.Index, j.Index, false);
        }

        private void KopfZeichnen(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            e.DrawDefault = true;
        }

        private void ZeileZeichnen(object sender, DrawListViewItemEventArgs e)
        {
            Color bg;
            if ((e.State & ListViewItemStates.Selected) != 0) bg = Color.FromArgb(226, 238, 255);
            else bg = (e.ItemIndex % 2 == 0) ? Color.White : Zebra;

            using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
            using (Pen p = new Pen(Color.FromArgb(238, 241, 245)))
                e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            int grenze = _liste.Columns[0].Width + _liste.Columns[1].Width;
            using (Pen p = new Pen(Linie))
                e.Graphics.DrawLine(p, grenze, e.Bounds.Top, grenze, e.Bounds.Bottom);
        }

        private void ZelleZeichnen(object sender, DrawListViewSubItemEventArgs e)
        {
            Job j = e.Item.Tag as Job;
            if (j == null) { e.DrawDefault = true; return; }

            Font font = _liste.Font;

            if (e.ColumnIndex == 0 || e.ColumnIndex == 2)
            {
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, font,
                    Erweitert(e.Bounds, S(4)), Color.FromArgb(31, 41, 55),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            else if (e.ColumnIndex == 1)
            {
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, font,
                    Erweitert(e.Bounds, S(4)), TextGrau,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
            }
            else if (e.ColumnIndex == 3)
            {
                Rectangle r = e.Bounds;
                int prozentBreite = S(52);
                int hoehe = S(10);
                Rectangle track = new Rectangle(r.X + S(4), r.Y + (r.Height - hoehe) / 2,
                    Math.Max(S(10), r.Width - prozentBreite - S(10)), hoehe);

                using (SolidBrush b = new SolidBrush(Color.FromArgb(229, 231, 235)))
                    e.Graphics.FillRectangle(b, track);

                int w = (int)(track.Width * (j.Prozent / 100.0));
                if (j.Prozent >= 100) w = track.Width;
                if (w > 0)
                {
                    Color c;
                    if (j.Status == JobStatus.Fehler) c = Rot;
                    else if (j.Status == JobStatus.Fertig || j.Status == JobStatus.Vorhanden) c = Gruen;
                    else if (j.Status == JobStatus.Wartet || j.Status == JobStatus.Abgebrochen) c = Grau;
                    else c = Blau;
                    using (SolidBrush b = new SolidBrush(c))
                        e.Graphics.FillRectangle(b, new Rectangle(track.X, track.Y, w, track.Height));
                }

                TextRenderer.DrawText(e.Graphics, j.Prozent + " %", font,
                    new Rectangle(track.Right + S(6), r.Y, prozentBreite, r.Height), TextGrau,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            }
            else
            {
                TextRenderer.DrawText(e.Graphics, StatusText(j), font,
                    Erweitert(e.Bounds, S(4)), StatusFarbe(j),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private Rectangle Erweitert(Rectangle r, int rand)
        {
            return new Rectangle(r.X + rand, r.Y, Math.Max(0, r.Width - 2 * rand), r.Height);
        }
    }
}
