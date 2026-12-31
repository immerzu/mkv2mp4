// Deterministischer Testtreiber fuer die Haertungstests (Reflection, keine Desktop-Automation).
// Wird von tests/HardeningRegression.ps1 in %TEMP% kompiliert; testet die echte EXE als Assembly.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

internal static class HardeningHarness
{
    private static Assembly app;
    private static Type helfer;
    private static Type protokoll;
    private static Type stufeTyp;
    private static string ordner;
    private static int fehler;
    private static int unobserved;

    private static void Pruefe(string name, bool ok, string detail)
    {
        if (ok) Console.WriteLine("PASS " + name);
        else { fehler++; Console.WriteLine("FAIL " + name + " (" + detail + ")"); }
    }

    // Ruft eine statische Methode der geladenen App per Reflection auf. Oeffentliche Methoden
    // werden bevorzugt, damit gleichnamige private Helfer nicht getroffen werden.
    private static object Stat(string typName, string methode, params object[] args)
    {
        Type t = app.GetType(typName);
        if (t == null) throw new Exception("Typ fehlt: " + typName);
        foreach (bool nurOeffentlich in new bool[] { true, false })
        {
            BindingFlags flags = BindingFlags.Static | (nurOeffentlich ? BindingFlags.Public : BindingFlags.NonPublic);
            foreach (MethodInfo k in t.GetMethods(flags))
            {
                if (k.Name != methode) continue;
                ParameterInfo[] ps = k.GetParameters();
                if (ps.Length != args.Length) continue;
                bool passt = true;
                for (int i = 0; i < ps.Length; i++)
                {
                    if (args[i] == null) continue;
                    Type pt = ps[i].ParameterType;
                    if (pt.IsByRef) pt = pt.GetElementType();
                    if (!pt.IsInstanceOfType(args[i])) { passt = false; break; }
                }
                if (passt) return k.Invoke(null, args);
            }
        }
        throw new Exception("Methode fehlt: " + typName + "." + methode + "/" + args.Length);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("Aufruf: harness <exe> <szenario> <ordner> [extra]");
            return 2;
        }
        try
        {
            app = Assembly.LoadFrom(args[0]);
            helfer = app.GetType("Mkv2Mp4.Helfer");
            protokoll = app.GetType("Mkv2Mp4.Protokoll");
            stufeTyp = app.GetType("Mkv2Mp4.ProtokollStufe");
            if (helfer == null || protokoll == null || stufeTyp == null) throw new Exception("Typen nicht gefunden");
            ordner = args[2];
            string extra = args.Length > 3 ? args[3] : null;
            switch (args[1])
            {
                case "argumente_roundtrip": ArgumenteRoundtrip(extra); break;
                case "findtool_path": FindToolPath(extra); break;
                case "lastdir_gross": LastdirGross(); break;
                case "lastdir_normal": LastdirNormal(); break;
                case "protokoll_viele_zeilen": ProtokollVieleZeilen(); break;
                case "protokoll_rotation": ProtokollRotation(); break;
                case "run_timeout": RunTimeout(extra); break;
                case "diagnose_lang": DiagnoseLang(); break;
                case "programmordner_wurzel": ProgrammordnerWurzel(); break;
                default: throw new Exception("Unbekanntes Szenario: " + args[1]);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL Ausnahme: " + ex);
            return 1;
        }
        return fehler > 0 ? 1 : 0;
    }

    // Jedes Argument muss die echte Windows-Kommandozeile unveraendert erreichen
    // (Leerzeichen, Anfuehrungszeichen, Backslashes am Ende, Shell-Zeichen, Unicode, leer).
    private static void ArgumenteRoundtrip(string argdump)
    {
        string[] teile = new string[]
        {
            "normal", "mit leerzeichen", "C:\\Ordner mit Leerzeichen\\datei.mkv", "zitat\"innen",
            "ende\\", "ende\\\\", "sonder & ^ % ! ( ) ; , ' `", "äöü ß – 日本語 🎬", "a\"b\\c", ""
        };
        StringBuilder cmd = new StringBuilder();
        foreach (string t in teile)
        {
            cmd.Append((string)Stat("Mkv2Mp4.Helfer", "Q", t));
            cmd.Append(' ');
        }
        string aus = Path.Combine(ordner, "argdump.txt");
        Environment.SetEnvironmentVariable("ARGDUMP_OUT", aus);
        object[] a = new object[] { argdump, cmd.ToString(), 5000, null, null, null, default(CancellationToken) };
        int code = (int)Stat("Mkv2Mp4.Helfer", "Run", a);
        Pruefe("argumente_roundtrip_exit", code == 0, "Exitcode " + code + ", stderr: " + (a[4] ?? ""));
        string[] zeilen = File.Exists(aus) ? File.ReadAllLines(aus) : new string[0];
        Pruefe("argumente_roundtrip_anzahl", zeilen.Length == teile.Length, zeilen.Length + " statt " + teile.Length);
        for (int i = 0; i < teile.Length && i < zeilen.Length; i++)
        {
            string got = Encoding.UTF8.GetString(Convert.FromBase64String(zeilen[i]));
            Pruefe("argument_roundtrip_" + i, got == teile[i], "'" + got + "' statt '" + teile[i] + "'");
        }
    }

    // PATH mit Eintraegen in Anfuehrungszeichen und ungueltigen Zeichen darf die Suche
    // in spaeteren gueltigen Eintraegen nicht abbrechen.
    private static void FindToolPath(string toolDir)
    {
        Environment.SetEnvironmentVariable("PATH", "\"C:\\nicht\\vorhanden\";C:\\kaputt<zeichen>;" + toolDir);
        object r = Stat("Mkv2Mp4.Helfer", "FindTool", "ffprobe");
        string erwartet = Path.Combine(toolDir, "ffprobe.exe");
        Pruefe("findtool_findet_trotz_kaputter_PATH_eintraege",
            r != null && string.Equals((string)r, erwartet, StringComparison.OrdinalIgnoreCase),
            "Ergebnis: " + (r ?? "null"));
    }

    private static void LastdirGross()
    {
        File.WriteAllText(Path.Combine(ordner, "lastdir.txt"), new string('A', 1024 * 1024));
        object r = Stat("Mkv2Mp4.Helfer", "LetzterOrdner");
        Pruefe("lastdir_zu_gross_liefert_null", r == null,
            r == null ? "" : "Ergebnis hat " + ((string)r).Length + " Zeichen");
    }

    private static void LastdirNormal()
    {
        string wert = "C:\\Filme & Serien\\äöü 日本語";
        File.WriteAllText(Path.Combine(ordner, "lastdir.txt"), "  " + wert + "  ");
        object r = Stat("Mkv2Mp4.Helfer", "LetzterOrdner");
        Pruefe("lastdir_normal", r != null && (string)r == wert, "Ergebnis: " + (r ?? "null"));
    }

    // Mehr als 2000 Protokollzeilen vor dem Speichern: die Logdatei muss alle Zeilen enthalten;
    // der Fensterpuffer bleibt begrenzt, Folgedateien enthalten nur neue Zeilen.
    private static void ProtokollVieleZeilen()
    {
        object info = Enum.Parse(stufeTyp, "Info");
        Stat("Mkv2Mp4.Protokoll", "Starten");
        for (int i = 1; i <= 2500; i++) Stat("Mkv2Mp4.Protokoll", "Schreibe", info, "ZEILE " + i + " Inhalt");
        string pfad = Stat("Mkv2Mp4.Protokoll", "Speichern") as string;
        Pruefe("protokoll_datei_entsteht", pfad != null && File.Exists(pfad), "Pfad: " + (pfad ?? "null"));
        if (pfad == null) return;
        string inhalt = File.ReadAllText(pfad);
        int anzahl = Regex.Matches(inhalt, "ZEILE \\d+ Inhalt").Count;
        Pruefe("protokoll_anzahl_2500", anzahl == 2500, anzahl + " Zeilen in der Logdatei");
        Pruefe("protokoll_erste_zeile", inhalt.Contains("ZEILE 1 Inhalt"), "ZEILE 1 fehlt");
        Pruefe("protokoll_letzte_zeile", inhalt.Contains("ZEILE 2500 Inhalt"), "ZEILE 2500 fehlt");
        object p2 = Stat("Mkv2Mp4.Protokoll", "Speichern");
        Pruefe("protokoll_zweiter_aufruf_ohne_neue_zeilen_null", p2 == null, "zweite Datei: " + (p2 ?? "null"));
        Stat("Mkv2Mp4.Protokoll", "Schreibe", info, "ZEILE 2501 Inhalt");
        string pfad3 = Stat("Mkv2Mp4.Protokoll", "Speichern") as string;
        string inhalt3 = pfad3 != null && File.Exists(pfad3) ? File.ReadAllText(pfad3) : "";
        Pruefe("protokoll_folgedatei_nur_neue_zeilen",
            pfad3 != null && inhalt3.Contains("ZEILE 2501 Inhalt") && !inhalt3.Contains("ZEILE 1 Inhalt"),
            "Pfad: " + (pfad3 ?? "null"));
    }

    // Aufbewahrung: hoechstens 20 eigene Logdateien, neueste bleibt, fremde Dateien bleiben.
    private static void ProtokollRotation()
    {
        string logOrdner = Path.Combine(ordner, "log");
        Directory.CreateDirectory(logOrdner);
        DateTime basis = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int i = 1; i <= 25; i++)
        {
            string p = Path.Combine(logOrdner, "mkv2mp4_2020-01-01_00-00-" + i.ToString("00") + ".log");
            File.WriteAllText(p, "alt " + i);
            File.SetLastWriteTimeUtc(p, basis.AddMinutes(i));
        }
        string fremd = Path.Combine(logOrdner, "fremd.log");
        File.WriteAllText(fremd, "fremd");
        File.SetLastWriteTimeUtc(fremd, basis);
        object info = Enum.Parse(stufeTyp, "Info");
        Stat("Mkv2Mp4.Protokoll", "Starten");
        Stat("Mkv2Mp4.Protokoll", "Schreibe", info, "neu");
        string neu = Stat("Mkv2Mp4.Protokoll", "Speichern") as string;
        int anzahl = Directory.GetFiles(logOrdner, "mkv2mp4_*.log").Length;
        Pruefe("rotation_max_20", anzahl <= 20, anzahl + " Logdateien");
        Pruefe("rotation_neue_bleibt", neu != null && File.Exists(neu), "neu: " + (neu ?? "null"));
        Pruefe("rotation_fremde_bleibt", File.Exists(fremd), "fremd.log");
        Pruefe("rotation_aelteste_geloescht",
            !File.Exists(Path.Combine(logOrdner, "mkv2mp4_2020-01-01_00-00-01.log")), "aelteste noch da");
    }

    // Zeitlimit: Prozess endet, Meldung stimmt, und die Lesetasks hinterlassen keine
    // unbeobachteten Ausnahmen (sonst Ressourcenleck/Prozessabbruch bei strenger Laufzeit).
    private static void RunTimeout(string endlos)
    {
        TaskScheduler.UnobservedTaskException += delegate(object s, UnobservedTaskExceptionEventArgs e)
        {
            Interlocked.Increment(ref unobserved);
            e.SetObserved();
        };
        Stopwatch sw = Stopwatch.StartNew();
        object[] a = new object[] { endlos, "", 300, null, null, null, default(CancellationToken) };
        int code = (int)Stat("Mkv2Mp4.Helfer", "Run", a);
        sw.Stop();
        Pruefe("timeout_exitcode_-1", code == -1, "Exitcode " + code);
        Pruefe("timeout_meldung", a[4] is string && ((string)a[4]).Contains("Zeitlimit"), "stderr: " + (a[4] ?? ""));
        Pruefe("timeout_dauer_begrenzt", sw.ElapsedMilliseconds < 8000, sw.ElapsedMilliseconds + " ms");
        for (int i = 0; i < 4; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); Thread.Sleep(120); }
        GC.Collect();
        Pruefe("timeout_keine_unbeobachtete_task_ausnahme", Volatile.Read(ref unobserved) == 0,
            "unobserved=" + unobserved);
    }

    private static void DiagnoseLang()
    {
        Stat("Mkv2Mp4.Protokoll", "Starten");
        object p = Stat("Mkv2Mp4.Protokoll", "SpeichereFfmpegAusgabe", new string('a', 300) + ".mkv", "diagnose-zeile");
        Pruefe("diagnose_langer_name", p != null && File.Exists((string)p), "Ergebnis: " + (p ?? "null"));
    }

    private static void ProgrammordnerWurzel()
    {
        object a = Stat("Mkv2Mp4.Helfer", "ProgrammOrdnerAus", "C:\\");
        object b = Stat("Mkv2Mp4.Helfer", "ProgrammOrdnerAus", "C:\\ordner\\");
        object c = Stat("Mkv2Mp4.Helfer", "ProgrammOrdnerAus", "\\\\server\\share\\");
        Pruefe("programmordner_laufwerkswurzel", a != null && (string)a == "C:\\", "Ergebnis: '" + (a ?? "null") + "'");
        Pruefe("programmordner_ordner", b != null && (string)b == "C:\\ordner", "Ergebnis: '" + (b ?? "null") + "'");
        Pruefe("programmordner_unc", c != null && (string)c == "\\\\server\\share", "Ergebnis: '" + (c ?? "null") + "'");
    }
}
