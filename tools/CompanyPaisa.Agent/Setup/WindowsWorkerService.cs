using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using Microsoft.Win32;

namespace CompanyPaisa.Agent.Setup;

/// <summary>
/// The worker as a Windows service, under an account of its own that Windows makes from the service's name
/// (NT SERVICE\CompanyPaisaWorker): no password, no administrator rights, and no access to anybody's files but the folders
/// it is given. Everything here needs administrator rights.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsWorkerService(string instance = "") : IWorkerService
{
    public const string BaseName = "CompanyPaisaWorker";
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(10), Patience = TimeSpan.FromSeconds(60);

    private readonly string _name = instance.Length == 0 ? BaseName : $"{BaseName}-{instance}";
    private readonly string _title = instance.Length == 0 ? "CompanyPaisa Worker" : $"CompanyPaisa Worker ({instance})";

    private string ServiceKey => $@"SYSTEM\CurrentControlSet\Services\{_name}";
    private string InstalledAppKey => $@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{_name}";

    public WorkerFolders Folders => new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "CompanyPaisa", _name));

    public string? InstalledProgram()
    {
        using var key = Registry.LocalMachine.OpenSubKey(ServiceKey);
        return key?.GetValue("ImagePath") is string path ? path.Split('"') is [_, var program, ..] ? program : path.Split(' ')[0] : null;
    }

    public bool AnotherAgentRuns()
    {
        var name = SingleAgent.NameFor(instance);
        try
        {
            if (!Mutex.TryOpenExisting(name, out var claim)) return false;
            claim.Dispose();
            return true;
        }
        catch (UnauthorizedAccessException) { return true; }
    }

    public void Create(string program, string settingsFile)
    {
        Sc("create", _name, "binPath=", CommandLine(program, settingsFile), "obj=", $@"NT SERVICE\{_name}", "start=", "delayed-auto", "DisplayName=", _title);
        Sc("description", _name, "Gathers CompanyPaisa's data on its schedule and sends it to the site. Outbound connections only.");
        // Again after a minute, however often; also when it stops with an error code instead of crashing.
        Sc("failure", _name, "reset=", "86400", "actions=", "restart/60000/restart/60000/restart/60000");
        Sc("failureflag", _name, "1");
        if (!EventLog.SourceExists(ProgramName)) EventLog.CreateEventSource(ProgramName, "Application");
    }

    public void PointTo(string program, string settingsFile) => Sc("config", _name, "binPath=", CommandLine(program, settingsFile));

    public void Start()
    {
        using var service = new ServiceController(_name);
        try
        {
            if (service.Status is not (ServiceControllerStatus.Running or ServiceControllerStatus.StartPending)) service.Start();
            service.WaitForStatus(ServiceControllerStatus.Running, Patience);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ServiceProcess.TimeoutException)
        {
            throw new SetupException($"The worker didn't start: {ex.InnerException?.Message ?? ex.Message} Windows' Event Viewer (Application, source {ProgramName}) says more.", ex);
        }
        // One that can't read its settings, say, stops within seconds.
        for (var until = DateTime.UtcNow + Settle; DateTime.UtcNow < until; Thread.Sleep(500))
        {
            service.Refresh();
            if (service.Status != ServiceControllerStatus.Running)
                throw new SetupException($"The worker started and stopped again. Windows' Event Viewer (Application, source {ProgramName}) says why.");
        }
    }

    public void Stop()
    {
        using var service = new ServiceController(_name);
        try
        {
            if (service.Status is not (ServiceControllerStatus.Stopped or ServiceControllerStatus.StopPending)) service.Stop();
            service.WaitForStatus(ServiceControllerStatus.Stopped, Patience);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ServiceProcess.TimeoutException)
        {
            throw new SetupException($"The worker didn't stop: {ex.InnerException?.Message ?? ex.Message}", ex);
        }
    }

    public void Delete() => Sc("delete", _name);

    public void Protect(string settingsFolder, string dataFolder)
    {
        var account = AccountOf(_name);
        const InheritanceFlags All = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

        // The keys are encrypted for this PC, not for one account, so who may read the file matters.
        var settings = new DirectorySecurity();
        settings.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var (who, rights) in new[]
        {
            (new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl),
            (new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl),
            (account, FileSystemRights.ReadAndExecute)
        })
            settings.AddAccessRule(new FileSystemAccessRule(who, rights, All, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(settingsFolder).SetAccessControl(settings);

        var folder = new DirectoryInfo(dataFolder);
        var data = folder.GetAccessControl();
        data.AddAccessRule(new FileSystemAccessRule(account, FileSystemRights.Modify, All, PropagationFlags.None, AccessControlType.Allow));
        folder.SetAccessControl(data);
    }

    public void Register(string program, string version, string dataFolder)
    {
        // The setup program that comes with each version, without a version inside it: small, and enough to uninstall.
        var setup = Path.Combine(Path.GetDirectoryName(program)!, "setup", "CompanyPaisaSetup.exe");
        var which = instance.Length == 0 ? "" : $" /instance {instance}";
        using var key = Registry.LocalMachine.CreateSubKey(InstalledAppKey);
        key.SetValue("DisplayName", _title);
        key.SetValue("DisplayVersion", version);
        key.SetValue("Publisher", "CompanyPaisa");
        key.SetValue("DisplayIcon", program);
        key.SetValue("InstallLocation", Path.GetDirectoryName(Path.GetDirectoryName(program))!);
        key.SetValue("UninstallString", $"\"{setup}\" /uninstall{which}");
        key.SetValue("QuietUninstallString", $"\"{setup}\" /uninstall /quiet{which}");
        key.SetValue("DataFolder", Path.GetFullPath(dataFolder));
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    public void Unregister() => Registry.LocalMachine.DeleteSubKeyTree(InstalledAppKey, throwOnMissingSubKey: false);

    /// <summary>Windows derives a service account's id from its name, so it is known before the service exists.</summary>
    public static SecurityIdentifier AccountOf(string serviceName)
    {
        var hash = SHA1.HashData(Encoding.Unicode.GetBytes(serviceName.ToUpperInvariant()));
        return new SecurityIdentifier("S-1-5-80-" + string.Join('-', Enumerable.Range(0, 5).Select(i => BitConverter.ToUInt32(hash, i * 4))));
    }

    private const string ProgramName = "CompanyPaisa.Agent";

    private static string CommandLine(string program, string settingsFile) => $"\"{program}\" --settings \"{settingsFile}\"";

    private static void Sc(params string[] arguments)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe"))
        {
            RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new SetupException($"Windows couldn't {arguments[0]} the service: {output}");
    }
}
