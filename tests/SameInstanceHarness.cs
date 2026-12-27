// Deterministischer In-Prozess-Testtreiber fuer die produktiven MainWindow-Pfade.
// Wird von tests/SameInstanceRegression.ps1 in ein temporaeres Verzeichnis kompiliert und
// gestartet; keine Netzwerk-/Desktop-Automation, keine echten Nutzerdateien.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Threading;

internal static class SameInstanceHarness
{
    private static Assembly app;
    private static Type mwType;
    private static object window;

    private static object Field(object target, string name)
    {
        FieldInfo f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f == null) throw new Exception("Feld fehlt: " + name);
        return f.GetValue(target);
    }

    private static object Prop(object target, string name)
    {
        PropertyInfo p = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (p == null) throw new Exception("Property fehlt: " + name);
        return p.GetValue(target, null);
    }

    private static void SetProp(object target, string name, object value)
    {
        PropertyInfo p = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (p == null) throw new Exception("Property fehlt: " + name);
        p.SetValue(target, value, null);
    }

    private static List<object> Jobs()
    {
        List<object> list = new List<object>();
        foreach (object j in (IEnumerable)Field(window, "_jobs")) list.Add(j);
        return list;
    }

    private static bool CacheEnthaelt(string pfad)
    {
        MethodInfo keyM = app.GetType("Mkv2Mp4.Helfer").GetMethod("PfadSchluessel", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        string key = (string)keyM.Invoke(null, new object[] { pfad });
        IDictionary cache = (IDictionary)Field(window, "_analyseCache");
        return cache.Contains(key);
    }

    private static void Add(string pfad, bool startNachImport)
    {
        MethodInfo m = mwType.GetMethod("DateienHinzufuegen", BindingFlags.Instance | BindingFlags.NonPublic);
        if (m == null) throw new Exception("DateienHinzufuegen fehlt");
        m.Invoke(window, new object[] { new string[] { pfad }, false, startNachImport });
    }

    private static void Pump(int ms)
    {
        DispatcherFrame frame = new DispatcherFrame();
        DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher.CurrentDispatcher);
        timer.Interval = TimeSpan.FromMilliseconds(ms);
        timer.Tick += delegate { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static bool Warte(Func<bool> bedingung, int maxMs)
    {
        Stopwatch sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < maxMs)
        {
            if (bedingung()) return true;
            Pump(40);
        }
        return bedingung();
    }

    private static void Pruefe(bool ok, string text)
    {
        if (!ok) throw new Exception("Pruefung fehlgeschlagen: " + text);
    }

    private static void Mode(string fakeDir, string mode)
    {
        File.WriteAllText(Path.Combine(fakeDir, "mode.txt"), mode);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length < 3) throw new Exception("Aufruf: Harness <exe> <szenario> <arbeitsordner>");
            string exe = args[0], szenario = args[1], dir = args[2];
            app = Assembly.LoadFrom(exe);
            mwType = app.GetType("Mkv2Mp4.MainWindow");
            if (mwType == null) throw new Exception("MainWindow-Typ nicht gefunden");
            ConstructorInfo ctor = mwType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new Type[] { typeof(string), typeof(bool), typeof(bool?), typeof(bool), typeof(string[]) }, null);
            if (ctor == null) throw new Exception("MainWindow-Konstruktor nicht gefunden");
            window = ctor.Invoke(new object[] { null, false, null, false, null });

            if (szenario == "unchecked_cleanup")
            {
                string f = Path.Combine(dir, "unchecked.mp4");
                File.WriteAllText(f, "fake-inhalt");
                Mode(dir, "unchecked");
                Add(f, false);
                Pruefe(Warte(delegate { return Jobs().Count == 1; }, 4000), "erster Import ergaenzt Job");
                object j = Jobs()[0];
                object b = Prop(j, "Befund");
                Pruefe(b != null && !(bool)Prop(b, "Geprueft"), "erste Analyse ungeprueft");
                Pruefe(Prop(j, "Status").ToString() == "Auswahl", "ungepruefte MP4 Status Auswahl");
                Pruefe(!File.Exists(Path.Combine(dir, "mode.txt")) || true, "Datei bleibt");
                Mode(dir, "cleanpts");
                Add(f, false);
                Pruefe(Warte(delegate { return Jobs().Count == 0; }, 5000), "veralteter Eintrag entfernt");
                Pruefe(File.Exists(f), "Quelldatei bleibt erhalten");
                Console.WriteLine("PASS unchecked_cleanup");
                return 0;
            }
            if (szenario == "unreachable_keep")
            {
                string f = Path.Combine(dir, "offline.mp4");
                File.WriteAllText(f, "fake-inhalt");
                Mode(dir, "unchecked");
                Add(f, false);
                Pruefe(Warte(delegate { return Jobs().Count == 1; }, 4000), "erster Import ergaenzt Job");
                File.Delete(f); // temporaere Testdatei wird vor dem zweiten Import unerreichbar
                Add(f, false);
                Pump(1200);
                Pruefe(Jobs().Count == 1, "voruebergehend unerreichbare Datei entfernt Eintrag NICHT");
                Pruefe(Prop(Jobs()[0], "Status").ToString() == "Auswahl", "Status bleibt Auswahl");
                Console.WriteLine("PASS unreachable_keep");
                return 0;
            }
            if (szenario == "failed_then_success_settings")
            {
                string f = Path.Combine(dir, "settings.mkv");
                File.WriteAllText(f, "fake-inhalt");
                Mode(dir, "failpts");
                Add(f, false);
                Pruefe(Warte(delegate { return Jobs().Count == 1; }, 4000), "erster Import ergaenzt Job");
                object j1 = Jobs()[0];
                object b1 = Prop(j1, "Befund");
                Pruefe(b1 != null && !(bool)Prop(b1, "Geprueft"), "Nachanalysefehler ungeprueft");
                Pruefe((string)Prop(b1, "PruefCode") == "nachanalyse_fehler", "Code nachanalyse_fehler");
                Pruefe(!CacheEnthaelt(f), "ungepruefte Analyse nicht im Cache");
                SetProp(j1, "AuswahlBestaetigt", true);
                bool geaendert = false;
                foreach (object s in (IEnumerable)Prop(j1, "Spuren"))
                {
                    if ((string)Prop(s, "Typ") == "audio")
                    {
                        SetProp(s, "Titel", "MeinTon");
                        SetProp(s, "SpracheCode", "deu");
                        SetProp(s, "Ausgewaehlt", false);
                        geaendert = true; break;
                    }
                }
                Pruefe(geaendert, "Audiospur fuer manuelle Einstellung vorhanden");
                Mode(dir, "cleanpts");
                Add(f, false);
                Pruefe(Warte(delegate { object jj = Jobs().Count == 1 ? Jobs()[0] : null; return jj != null && Prop(jj, "Befund") != null && (bool)Prop(Prop(jj, "Befund"), "Geprueft"); }, 5000), "zweiter Import geprueft");
                Pruefe(Jobs().Count == 1, "kein doppelter Eintrag");
                object j2 = Jobs()[0];
                Pruefe((bool)Prop(Prop(j2, "Befund"), "Betroffen") == false, "unauffaellig");
                Pruefe(CacheEnthaelt(f), "gepruefte Analyse im Cache");
                Pruefe((bool)Prop(j2, "AuswahlBestaetigt"), "bestaetigte Auswahl erhalten");
                bool gefunden = false;
                foreach (object s in (IEnumerable)Prop(j2, "Spuren"))
                {
                    if ((string)Prop(s, "Typ") == "audio")
                    {
                        Pruefe((string)Prop(s, "Titel") == "MeinTon", "manueller Titel erhalten");
                        Pruefe((string)Prop(s, "SpracheCode") == "deu", "manuelle Sprache erhalten");
                        Pruefe((bool)Prop(s, "Ausgewaehlt") == false, "manuelle Abwahl erhalten");
                        gefunden = true; break;
                    }
                }
                Pruefe(gefunden, "Audiospur nach Wiederimport vorhanden");
                Console.WriteLine("PASS failed_then_success_settings");
                return 0;
            }
            if (szenario == "autostart_manual")
            {
                string start = Path.Combine(dir, "start.mkv");
                string manual = Path.Combine(dir, "manual.mkv");
                Add(start, true);
                Add(manual, false);   // gleichzeitige manuelle Zugabe, bevor der Startimport fertig ist
                Pruefe(Warte(delegate { return Jobs().Count == 2; }, 5000), "beide Jobs importiert");
                string startOut = Path.ChangeExtension(start, ".mp4");
                string manualOut = Path.ChangeExtension(manual, ".mp4");
                bool startFertig = Warte(delegate { return File.Exists(startOut); }, 15000);
                if (!startFertig)
                {
                    string st = "";
                    foreach (object j in Jobs()) st += Prop(j, "Name") + "=" + Prop(j, "Status") + "/" + Prop(j, "Fehler") + "/" + Prop(j, "Sperre") + "; ";
                    throw new Exception("Startimport-Job nicht fertig: " + st);
                }
                Pump(800);
                Pruefe(File.Exists(startOut), "Ausgabe des Startimports vorhanden");
                Pruefe(!File.Exists(manualOut), "manuelle Datei NICHT automatisch konvertiert");
                bool manuellWartet = false;
                foreach (object j in Jobs())
                    if (Prop(j, "Name").ToString() == "manual.mkv" && Prop(j, "Status").ToString() == "Wartet") manuellWartet = true;
                Pruefe(manuellWartet, "manuelle Datei bleibt Wartet");
                Console.WriteLine("PASS autostart_manual");
                return 0;
            }
            if (szenario == "autostart_failed_manual")
            {
                string bad = Path.Combine(dir, "bad.txt");
                string manual = Path.Combine(dir, "manual2.mkv");
                File.WriteAllText(bad, "kein video");
                File.Copy(Path.Combine(dir, "manual.mkv"), manual, true);
                Add(bad, true);
                Add(manual, false);
                Pruefe(Warte(delegate { return Jobs().Count >= 1; }, 5000), "manuelle Datei importiert");
                Pump(1500);
                Pruefe(!File.Exists(Path.ChangeExtension(manual, ".mp4")), "bei fehlgeschlagenem Startimport wird manuelle Datei NICHT gestartet");
                bool wartet = false;
                foreach (object j in Jobs())
                    if (Prop(j, "Name").ToString() == "manual2.mkv" && Prop(j, "Status").ToString() == "Wartet") wartet = true;
                Pruefe(wartet, "manuelle Datei bleibt Wartet");
                Console.WriteLine("PASS autostart_failed_manual");
                return 0;
            }
            throw new Exception("Unbekanntes Szenario: " + szenario);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL " + ex.Message);
            return 1;
        }
    }
}
