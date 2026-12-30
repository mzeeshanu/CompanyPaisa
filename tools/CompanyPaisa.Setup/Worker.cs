using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace CompanyPaisa.Setup;

/// <summary>Unpacks the version this setup holds and runs its own "setup" command, which does the real work.</summary>
internal sealed class Worker
{
    private const string Program = "CompanyPaisa.Agent.exe";
    private readonly string _name, _instance, _root;

    public Worker(string instance)
    {
        _instance = instance;
        _name = instance.Length == 0 ? "CompanyPaisaWorker" : "CompanyPaisaWorker-" + instance;
        _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "CompanyPaisa", _name);
    }

    public static string Version => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
    public static bool HasPayload => Array.IndexOf(Assembly.GetExecutingAssembly().GetManifestResourceNames(), "payload.zip") >= 0;

    public string? InstalledVersion => Installed("DisplayVersion");
    public string? DataFolder => Installed("DataFolder");

    /// <summary>Whether the agent of tools/install-agent.ps1 is on this PC, running or not.</summary>
    public bool OldAgent()
    {
        if (_instance.Length > 0) return false;
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), "/query /tn CompanyPaisaAgent")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0;
    }

    private string? Installed(string value)
    {
        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = machine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + _name);
        return key?.GetValue(value) as string;
    }

    public int Install(IDictionary<string, string> answers, Action<string> say)
    {
        // A folder of its own for each time: an installed version is never written over.
        var folder = Path.Combine(_root, Version + "-" + DateTime.Now.ToString("yyyyMMddHHmmss"));
        var installed = false;
        try
        {
            say("Unpacking version " + Version + "…");
            Unpack(folder);
            var code = Run(Path.Combine(folder, Program), "setup install", new JavaScriptSerializer().Serialize(answers), say);
            installed = code == 0;
            return code;
        }
        finally
        {
            if (!installed) Remove(folder, say);
        }
    }

    public int Uninstall(bool deleteData, Action<string> say)
    {
        var program = InstalledProgram();
        if (program is null) { say("The worker isn't installed."); return 1; }
        var code = Run(program, "setup uninstall" + (deleteData ? " --delete-data" : ""), "", say);
        if (code == 0) Remove(_root, say);
        return code;
    }

    private string? InstalledProgram()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + _name);
        var parts = (key?.GetValue("ImagePath") as string)?.Split('"');
        if (parts is { Length: > 1 } && File.Exists(parts[1])) return parts[1];
        // The service is gone but the entry isn't: the version it names can still tidy up.
        var icon = Installed("DisplayIcon");
        return icon is not null && File.Exists(icon) ? icon : null;
    }

    private static void Unpack(string folder)
    {
        using var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")
            ?? throw new InvalidOperationException("This setup holds no version to install. Download the whole one from the ops console.");
        using var zip = new ZipArchive(payload, ZipArchiveMode.Read);
        zip.ExtractToDirectory(folder);
    }

    private static void Remove(string folder, Action<string> say)
    {
        // Windows can take a moment to let go of a program that just ended.
        for (var attempt = 1; Directory.Exists(folder); attempt++)
        {
            try { Directory.Delete(folder, true); return; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                if (attempt == 10) { say("Couldn't remove " + folder + ": " + ex.Message); return; }
                Thread.Sleep(500);
            }
        }
    }

    private int Run(string program, string command, string input, Action<string> say)
    {
        if (_instance.Length > 0) command += " --instance " + _instance;
        var start = new ProcessStartInfo(program, command)
        {
            WorkingDirectory = Path.GetDirectoryName(program), UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) say(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) say(e.Data!); };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        var bytes = Encoding.UTF8.GetBytes(input);   // the writer it offers would use the console's encoding
        process.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
        process.StandardInput.Close();
        process.WaitForExit();
        return process.ExitCode;
    }
}
