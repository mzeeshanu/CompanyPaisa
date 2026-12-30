using System.Diagnostics;
using System.Runtime.Versioning;
using CompanyPaisa.Agent.Setup;

namespace CompanyPaisa.Agent.Tests;

/// <summary>With a startup task of its own in Windows, never the real one.</summary>
[SupportedOSPlatform("windows")]
public sealed class OldAgentTests : IDisposable
{
    private readonly string _task = "CompanyPaisaTest-" + Guid.NewGuid().ToString("N");
    private readonly string _folder = Directory.CreateTempSubdirectory("old-agent").FullName;

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows()) return;
        Schtasks("/end", "/tn", _task);
        Schtasks("/delete", "/f", "/tn", _task);
        for (var i = 0; i < 20; i++)
            try { Directory.Delete(_folder, recursive: true); return; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Thread.Sleep(250); }
    }

    private static int Schtasks(params string[] arguments)
    {
        var start = new ProcessStartInfo("schtasks.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode;
    }

    private static bool Until(Func<bool> so)
    {
        for (var i = 0; i < 60; i++) { if (so()) return true; Thread.Sleep(250); }
        return false;
    }

    [Fact]
    public void One_that_is_not_there_is_not_found()
    {
        if (!OperatingSystem.IsWindows()) return;
        var agent = new SignInTaskAgent(_task);
        Assert.Null(agent.Program());
        Assert.False(agent.RunsJob());
    }

    [Fact]
    public void It_is_found_stopped_put_back_and_removed()
    {
        if (!OperatingSystem.IsWindows()) return;
        // A program under a name of its own that keeps running, and has started another: like an agent with a job.
        var program = Path.Combine(_folder, $"agent-{Guid.NewGuid():N}.exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), program);
        if (Schtasks("/create", "/tn", _task, "/sc", "once", "/st", "00:00", "/tr", $"\"{program}\" /c ping -n 40 127.0.0.1") != 0) return;   // nobody is signed in here
        var name = Path.GetFileNameWithoutExtension(program);
        bool Runs() { var all = Process.GetProcessesByName(name); foreach (var p in all) p.Dispose(); return all.Length > 0; }

        var agent = new SignInTaskAgent(_task);
        Assert.Equal(program, agent.Program(), ignoreCase: true);
        Assert.False(agent.RunsJob());
        Schtasks("/run", "/tn", _task);
        Assert.True(Until(agent.RunsJob));

        agent.SwitchOff();
        Assert.False(Runs());
        Assert.NotNull(agent.Program());
        agent.PutBack();
        Assert.True(Until(Runs));
        agent.SwitchOff();
        agent.Remove();
        Assert.Null(agent.Program());
    }
}
