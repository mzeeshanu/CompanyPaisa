using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace CompanyPaisa.Setup;

/// <summary>
/// CompanyPaisaSetup.exe                                     asks, then installs, updates or removes
/// CompanyPaisaSetup.exe /quiet [/settings answers.json]     without a window; an update needs no answers
/// CompanyPaisaSetup.exe /uninstall [/quiet] [/deletedata]
/// Common: /log file (what happened, never the answers), /instance name (beside the real worker, to try a setup).
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool Has(string name) => Array.Exists(args, a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
        string? Value(string name)
        {
            var at = Array.FindIndex(args, a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        var instance = Value("/instance") ?? "";
        if (!Array.TrueForAll(instance.ToCharArray(), c => c < 128 && char.IsLetterOrDigit(c))) return 2;
        var log = Value("/log");
        void Log(string line) { if (log is not null) File.AppendAllText(log, $"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}"); }

        if (Has("/uninstall") && RunFromCopy(args) is { } code) return code;
        var worker = new Worker(instance);
        if (!Has("/quiet"))
        {
            using var window = new SetupWindow(worker, Has("/uninstall"), Log);
            Application.Run(window);
            if (!window.WantsRemoval) return window.Done ? 0 : 1;
            if (RunFromCopy([.. args, "/uninstall"]) is { } copied) return copied;
            using var removal = new SetupWindow(worker, true, Log);
            Application.Run(removal);
            return removal.Done ? 0 : 1;
        }

        try
        {
            if (Has("/uninstall")) return worker.Uninstall(Has("/deletedata"), Log);
            var answers = Value("/settings") is { } file
                ? new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(File.ReadAllText(file))
                : new Dictionary<string, string>();
            return worker.Install(answers, Log);
        }
        catch (Exception ex)
        {
            Log(ex.Message);
            return 1;
        }
    }

    /// <summary>Uninstalling removes the folder this program is in, so a copy elsewhere does it. Null in that copy.</summary>
    private static int? RunFromCopy(string[] args)
    {
        var me = Assembly.GetExecutingAssembly().Location;
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + Path.DirectorySeparatorChar;
        if (!me.StartsWith(programs, StringComparison.OrdinalIgnoreCase)) return null;
        var folder = Path.Combine(Path.GetTempPath(), "CompanyPaisaSetup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, Path.GetFileName(me));
        File.Copy(me, copy);
        using var process = Process.Start(new ProcessStartInfo(copy, string.Join(" ", Array.ConvertAll(args, a => "\"" + a + "\""))) { UseShellExecute = false, WorkingDirectory = folder });
        // Its caller waits only when there's no window to look at; the copy can't end before this program is out of the way.
        return 0;
    }
}
