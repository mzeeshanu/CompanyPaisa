using System.Text.Json;
using System.Text.Json.Nodes;

namespace CompanyPaisa.Agent.Setup;

/// <summary>The parts of Windows setup needs, so the order of its steps can be tested without them.</summary>
public interface IWorkerService
{
    /// <summary>The program the installed service runs, or null when there is none.</summary>
    string? InstalledProgram();
    /// <summary>An agent that isn't this service, however it was started.</summary>
    bool AnotherAgentRuns();
    void Create(string program, string settingsFile);
    void PointTo(string program, string settingsFile);
    /// <summary>Returns once it has kept running for a while.</summary>
    /// <exception cref="SetupException">It didn't start, or stopped again.</exception>
    void Start();
    void Stop();
    void Delete();
    /// <summary>Only administrators and the service may read the settings; the service may change what is in the data folder.</summary>
    void Protect(string settingsFolder, string dataFolder);
    /// <summary>The entry under Installed apps.</summary>
    void Register(string program, string version, string dataFolder);
    void Unregister();
}

/// <param name="Settings">Outside the program's folder, so an update replaces the program whole.</param>
public sealed record WorkerFolders(string Settings)
{
    public string SettingsFile => Path.Combine(Settings, ProtectedSettings.FileName);
}

/// <summary>
/// Installs, updates and removes the worker (CP-172). Each version has a folder of its own: an update only points the service
/// to the new one, and back again if it doesn't start, so a failed update never leaves the worker stopped (CP-162).
/// </summary>
public sealed class WorkerInstaller(IWorkerService service, IOldAgent oldAgent, ISetupChecks checks, ISecretProtector protector, WorkerFolders folders, Action<string> say)
{
    /// <param name="program">This version's program, already in its own folder.</param>
    /// <param name="instance">Blank, except to try an installer beside the real worker.</param>
    public async Task InstallAsync(SetupRequest request, string program, string version, string instance, CancellationToken ct)
    {
        var before = service.InstalledProgram();
        var present = ReadSettings();
        var options = request.Apply(present);
        // One worker is tried beside the real one, which it must leave alone.
        var old = instance.Length == 0 ? oldAgent.Program() : null;
        if (old is not null && !request.ReplacesOldAgent)
        {
            const string There = "The old CompanyPaisa agent, which starts when you sign in, is still on this PC, and there can be only one.";
            if (before is null) throw new SetupException(There + " Choose to remove it, then try again.");
            say("Note: " + There + " It can keep the worker from starting. Run setup again and choose to remove it.");
            old = null;
        }
        if (before is null && old is null && service.AnotherAgentRuns()) throw new SetupException(AnotherRuns);
        await checks.RunAsync(options, say, ct);
        // Of the folder it uses now, which may not be the new one.
        if (before is not null && BusyMarker.Beside(DbPath(present?.DataFolder ?? options.DataFolder)).IsBusy())
            throw new SetupException("The worker is running a job. Let it finish, or cancel it in the ops console, then try again.");

        if (old is not null && oldAgent.RunsJob())
            throw new SetupException("The old agent is running a job. Let it finish, or cancel it in the ops console, then try again.");

        // From here on, either all of it happens or it is put back.
        var oldSettings = File.Exists(folders.SettingsFile) ? await File.ReadAllBytesAsync(folders.SettingsFile, ct) : null;
        var stopped = false;
        try
        {
            if (old is not null)
            {
                say("Stopping the old agent…");
                oldAgent.SwitchOff();
                if (before is null && service.AnotherAgentRuns()) throw new SetupException(AnotherRuns);
            }
            if (before is not null)
            {
                say("Stopping the worker…");
                stopped = true;
                service.Stop();
            }
            Directory.CreateDirectory(folders.Settings);
            Directory.CreateDirectory(options.DataFolder);
            service.Protect(folders.Settings, options.DataFolder);
            WriteSettings(options, instance);
            if (before is null) service.Create(program, folders.SettingsFile);
            else service.PointTo(program, folders.SettingsFile);
            say("Starting the worker…");
            service.Start();
            service.Register(program, version, options.DataFolder);
        }
        catch (Exception ex)
        {
            say(before is null ? "It didn't work. Removing what was installed…" : "It didn't work. Putting the previous version back…");
            Undo(before, oldSettings, stopped, old is not null);
            if (ex is SetupException) throw;
            throw new SetupException($"The worker couldn't be installed: {ex.Message}", ex);
        }
        if (old is not null)
        {
            try { oldAgent.Remove(); say($"Removed the old agent. Its settings and run history are still in {Path.GetDirectoryName(Path.GetDirectoryName(old))}."); }
            catch (Exception ex) { say($"The old agent is switched off, but its startup task couldn't be removed: {ex.Message}"); }
        }
        RemoveOtherVersions(program, before);
        say(before is null ? $"Installed. \"{options.Name}\" shows up in the ops console within a minute." : $"Updated to {version}.");
    }

    private const string AnotherRuns = "Another CompanyPaisa agent is running on this PC, and there can be only one. Close it, then try again.";

    public void Uninstall(bool deleteData)
    {
        var data = ReadSettings()?.DataFolder;
        if (data is not null && BusyMarker.Beside(DbPath(data)).IsBusy())
            throw new SetupException("The worker is running a job. Let it finish, or cancel it in the ops console, then try again.");
        if (service.InstalledProgram() is not null)
        {
            service.Stop();
            service.Delete();
        }
        // The key goes: it is of no use to anyone without the worker.
        if (Directory.Exists(folders.Settings)) Directory.Delete(folders.Settings, recursive: true);
        service.Unregister();
        if (deleteData && data is not null) DeleteOwnData(data);
        say(data is null || deleteData ? "Removed." : $"Removed. The downloads and run history are still in {data}.");
        say("To make this PC's key useless too, cancel it in the ops console.");
    }

    public AgentOptions? ReadSettings()
    {
        if (!File.Exists(folders.SettingsFile)) return null;
        try
        {
            var agent = JsonNode.Parse(File.ReadAllText(folders.SettingsFile))?[AgentOptions.SectionName] ?? throw new JsonException("No Agent section.");
            var options = agent.Deserialize<AgentOptions>()!;
            options.SigningKey = Plain(options.SigningKey);
            options.CfAccessClientSecret = Plain(options.CfAccessClientSecret);
            return options;
        }
        catch (Exception ex) when (ex is JsonException or UnauthorizedAccessException or IOException)
        {
            throw new SetupException($"The present settings can't be read ({folders.SettingsFile}): {ex.Message}", ex);
        }
    }

    // A key that can't be read any more (the file came from another PC) counts as missing, so setup asks for a new code.
    private string Plain(string value)
    {
        if (!value.StartsWith(ProtectedSettings.Prefix, StringComparison.Ordinal)) return value;
        try { return protector.Unprotect(value[ProtectedSettings.Prefix.Length..]); }
        catch (System.Security.Cryptography.CryptographicException) { return ""; }
    }

    private void WriteSettings(AgentOptions options, string instance)
    {
        // What somebody added to the file by hand stays.
        var root = File.Exists(folders.SettingsFile) ? JsonNode.Parse(File.ReadAllText(folders.SettingsFile))!.AsObject() : new JsonObject();
        if (root[AgentOptions.SectionName] is not JsonObject agent) root[AgentOptions.SectionName] = agent = new JsonObject();
        agent[nameof(AgentOptions.AgentId)] = options.AgentId;
        agent[nameof(AgentOptions.Name)] = options.Name;
        agent[nameof(AgentOptions.ControlPlaneUrl)] = options.ControlPlaneUrl;
        agent[nameof(AgentOptions.SigningKey)] = Secret(options.SigningKey);
        agent[nameof(AgentOptions.CfAccessClientId)] = options.CfAccessClientId;
        agent[nameof(AgentOptions.CfAccessClientSecret)] = Secret(options.CfAccessClientSecret);
        agent[nameof(AgentOptions.SecUserAgent)] = options.SecUserAgent;
        agent[nameof(AgentOptions.DataFolder)] = Path.GetFullPath(options.DataFolder);
        // A service's own profile folder is hidden away; beside the data it can be found, and goes with it.
        agent[nameof(AgentOptions.DbPath)] = DbPath(options.DataFolder);
        agent[nameof(AgentOptions.IngestionFolder)] = Path.Combine(Path.GetFullPath(options.DataFolder), "ingestion");
        if (instance.Length > 0) agent[nameof(AgentOptions.Instance)] = instance;

        var temp = folders.SettingsFile + ".new";
        File.WriteAllText(temp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, folders.SettingsFile, overwrite: true);

        string Secret(string value) => value.Length == 0 ? "" : ProtectedSettings.Prefix + protector.Protect(value);
    }

    private void Undo(string? before, byte[]? oldSettings, bool stopped, bool oldAgentStopped)
    {
        // Every step is tried, whatever happened to the one before it.
        if (oldSettings is not null) Try("put the settings back", () => File.WriteAllBytes(folders.SettingsFile, oldSettings));
        if (before is null)
        {
            if (service.InstalledProgram() is not null)
            {
                Try("stop the worker", service.Stop);
                Try("remove the service", service.Delete);
            }
            if (oldSettings is null) Try("remove the settings", () => { if (Directory.Exists(folders.Settings)) Directory.Delete(folders.Settings, recursive: true); });
            Try("remove the entry under Installed apps", service.Unregister);
        }
        else if (stopped)
        {
            Try("stop the new version", service.Stop);
            Try("go back to the previous version", () => service.PointTo(before, folders.SettingsFile));
            Try("start the previous version", () => { service.Start(); say("The previous version is running again."); });
        }
        if (oldAgentStopped) Try("start the old agent again", () => { oldAgent.PutBack(); say("The old agent is back as it was."); });

        void Try(string what, Action step)
        {
            try { step(); }
            catch (Exception ex) { say($"Couldn't {what}: {ex.Message}"); }
        }
    }

    /// <summary>Keeps this version and the one before it.</summary>
    private void RemoveOtherVersions(string program, string? before)
    {
        var current = Path.GetDirectoryName(Path.GetFullPath(program))!;
        var previous = before is null ? null : Path.GetDirectoryName(Path.GetFullPath(before));
        foreach (var folder in Directory.EnumerateDirectories(Path.GetDirectoryName(current)!))
        {
            if (Same(folder, current) || Same(folder, previous) || !File.Exists(Path.Combine(folder, Path.GetFileName(program)))) continue;
            try { Directory.Delete(folder, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { say($"An old version couldn't be removed ({folder}): {ex.Message}"); }
        }

        static bool Same(string a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Only what the worker made there: somebody may have picked a folder with other things in it.</summary>
    private static void DeleteOwnData(string folder)
    {
        if (!File.Exists(DbPath(folder))) return;
        foreach (var own in new[] { "data", "ingestion" })
            if (Directory.Exists(Path.Combine(folder, own))) Directory.Delete(Path.Combine(folder, own), recursive: true);
        foreach (var file in Directory.Exists(folder) ? Directory.GetFiles(folder, "agent.db*") : []) File.Delete(file);
        if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
    }

    private static string DbPath(string dataFolder) => Path.Combine(Path.GetFullPath(dataFolder), "agent.db");
}
