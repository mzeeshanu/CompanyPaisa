using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace CompanyPaisa.Agent.Setup;

/// <summary>
/// The agent of tools/install-agent.ps1, which starts when somebody signs in. The worker takes its place: a PC has one
/// (CP-146), and one that is only stopped would start again at the next sign-in and keep the worker from starting.
/// </summary>
public interface IOldAgent
{
    /// <summary>The program it runs, or null when it isn't installed. Also found when it is stopped.</summary>
    string? Program();
    bool RunsJob();
    /// <summary>Stops it and keeps it from starting again, in a way <see cref="PutBack"/> undoes.</summary>
    void SwitchOff();
    void PutBack();
    /// <summary>Only what starts it: its settings and run history stay.</summary>
    void Remove();
}

[SupportedOSPlatform("windows")]
public sealed class SignInTaskAgent(string taskName = SignInTaskAgent.Name) : IOldAgent
{
    public const string Name = "CompanyPaisaAgent";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private bool _ran;

    public string? Program() => Task() is { } task ? ((string)task.Definition.Actions.Item(1).Path).Trim('"') : null;   // Windows keeps quotes when given them

    // Asked of Windows, as this agent can be older than the job-running file. A job is a program the agent started.
    public bool RunsJob()
    {
        var mine = Processes().Select(p => { using (p) return p.Id; }).ToHashSet();
        if (mine.Count == 0) return false;
        return Running().Any(p => mine.Contains(p.Parent) && !string.Equals(p.Name, "conhost.exe", StringComparison.OrdinalIgnoreCase));
    }

    public void SwitchOff()
    {
        var task = Task();
        if (task is null) return;
        var processes = Processes();
        _ran = processes.Count > 0;
        task.Enabled = false;   // first, or Windows starts it again
        task.Stop(0);
        foreach (var process in processes)
            using (process)
                if (!process.WaitForExit(Patience)) throw new SetupException("The old agent didn't stop.");
    }

    public void PutBack()
    {
        if (Task() is not { } task) return;
        task.Enabled = true;
        if (_ran) task.Run(null);
    }

    public void Remove() => Folder().DeleteTask(taskName, 0);

    private List<Process> Processes()
    {
        var program = Program();
        var found = new List<Process>();
        if (program is null) return found;
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(program)))
        {
            string? path = null;
            try { path = process.MainModule?.FileName; }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { }   // it just ended
            if (string.Equals(path, program, StringComparison.OrdinalIgnoreCase)) found.Add(process);
            else process.Dispose();
        }
        return found;
    }

    private dynamic? Task()
    {
        try { return Folder().GetTask(taskName); }
        catch (FileNotFoundException) { return null; }
    }

    private static dynamic Folder()
    {
        dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)!)!;
        scheduler.Connect();
        return scheduler.GetFolder("\\");
    }

    // ---------- .NET doesn't tell which program started another ----------

    private static List<(int Parent, string Name)> Running()
    {
        const uint Processes = 2;
        using var snapshot = CreateToolhelp32Snapshot(Processes, 0);
        if (snapshot.IsInvalid) throw new Win32Exception();   // rather than take it that no job runs
        var found = new List<(int, string)>();
        var entry = new ProcessEntry { Size = Marshal.SizeOf<ProcessEntry>() };
        for (var more = Process32First(snapshot, ref entry); more; more = Process32Next(snapshot, ref entry)) found.Add((entry.Parent, entry.Name));
        return found;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public int Size, Usage, Id;
        public nint Heap;
        public int Module, Threads, Parent, Priority, Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeFileHandle CreateToolhelp32Snapshot(uint what, uint process);
    [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32First(SafeFileHandle snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32Next(SafeFileHandle snapshot, ref ProcessEntry entry);
}
