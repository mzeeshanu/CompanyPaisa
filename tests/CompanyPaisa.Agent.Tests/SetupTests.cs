using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using CompanyPaisa.Agent.Setup;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Configuration;

namespace CompanyPaisa.Agent.Tests;

/// <summary>Installing, updating and removing the worker, without Windows' own parts (CP-172).</summary>
public sealed class SetupTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("worker-setup").FullName;
    private readonly List<string> _said = [];
    private readonly Service _service = new();
    private readonly Old _old = new();
    private readonly Checks _checks = new();
    private readonly WorkerFolders _folders;

    public SetupTests() => _folders = new(Path.Combine(_folder, "settings"));
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Data => Path.Combine(_folder, "data-folder");
    private static readonly string Code = new ConnectionCode("https://console.test", "new-pc", "the-key", "cf-id", "cf-secret").Encode();
    private SetupRequest First => new(Code, ContactEmail: "someone@example.com", DataFolder: Data, Name: "New PC");
    private WorkerInstaller Installer => new(_service, _old, _checks, new Reversed(), _folders, _said.Add);

    private string Version(string name)
    {
        var program = Path.Combine(_folder, "versions", name, "CompanyPaisa.Agent.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(program)!);
        File.WriteAllText(program, "");
        return program;
    }

    private Task InstallAsync(string version, SetupRequest? request = null) => Installer.InstallAsync(request ?? First, Version(version), version, "", CancellationToken.None);

    private AgentOptions Saved()
    {
        var options = new AgentOptions();
        new ConfigurationBuilder().AddJsonFile(_folders.SettingsFile).Build().GetSection(AgentOptions.SectionName).Bind(options);
        return options;
    }

    private sealed class Reversed : ISecretProtector
    {
        public string Protect(string secret) => string.Concat(secret.Reverse());
        public string Unprotect(string text) => text == "broken" ? throw new CryptographicException() : string.Concat(text.Reverse());
    }

    private sealed class Checks : ISetupChecks
    {
        public string? Refuse;
        public Task RunAsync(AgentOptions options, Action<string> say, CancellationToken ct) => Refuse is null ? Task.CompletedTask : throw new SetupException(Refuse);
    }

    /// <summary>The agent that starts when somebody signs in.</summary>
    private sealed class Old : IOldAgent
    {
        public readonly List<string> Steps = [];
        public string? Path;
        public bool Job;
        public string? Program() => Path;
        public bool RunsJob() => Job;
        public void SwitchOff() => Steps.Add("off");
        public void PutBack() => Steps.Add("back");
        public void Remove() { Path = null; Steps.Add("remove"); }
    }

    private sealed class Service : IWorkerService
    {
        public readonly List<string> Steps = [];
        public string? Program;
        public bool Running, Other;
        /// <summary>Versions that don't start.</summary>
        public string? Broken;
        public bool CantCreate;
        public string? Listed;

        public string? InstalledProgram() => Program;
        public bool AnotherAgentRuns() => Other;
        public void Create(string program, string settingsFile)
        {
            if (CantCreate) throw new IOException("no");
            (Program, _) = (program, Steps.Append("create"));
            Steps.Add("create");
        }
        public void PointTo(string program, string settingsFile) { Program = program; Steps.Add("point"); }
        public void Start()
        {
            Steps.Add("start");
            if (Broken is not null && Program!.Contains(Broken)) throw new SetupException("It didn't start.");
            Running = true;
        }
        public void Stop() { Running = false; Steps.Add("stop"); }
        public void Delete() { Program = null; Steps.Add("delete"); }
        public void Protect(string settingsFolder, string dataFolder)
        {
            // Before anything secret is in it.
            if (Program is null) Assert.Empty(Directory.GetFiles(settingsFolder));
            Steps.Add("protect");
        }
        public void Register(string program, string version, string dataFolder) => Listed = version;
        public void Unregister() => Listed = null;
    }

    [Fact]
    public async Task A_new_PC_gets_the_service_its_settings_and_encrypted_keys()
    {
        await InstallAsync("1");

        Assert.True(_service.Running);
        Assert.Equal(["protect", "create", "start"], _service.Steps);
        Assert.Equal("1", _service.Listed);
        var text = File.ReadAllText(_folders.SettingsFile);
        Assert.DoesNotContain("the-key", text);
        Assert.DoesNotContain("cf-secret", text);
        var saved = Saved();
        Assert.Equal(("new-pc", "New PC", "https://console.test", "cf-id"), (saved.AgentId, saved.Name, saved.ControlPlaneUrl, saved.CfAccessClientId));
        Assert.Equal(("CompanyPaisa someone@example.com", Data, Path.Combine(Data, "agent.db")), (saved.SecUserAgent, saved.DataFolder, saved.DbPath));
        Assert.Equal(("the-key", "cf-secret"), (Installer.ReadSettings()!.SigningKey, Installer.ReadSettings()!.CfAccessClientSecret));
        Assert.DoesNotContain(_said, line => line.Contains("the-key") || line.Contains("cf-secret"));
    }

    [Fact]
    public async Task An_update_needs_no_answers_and_keeps_the_settings()
    {
        await InstallAsync("1");
        // Somebody's own setting, added by hand.
        File.WriteAllText(_folders.SettingsFile, File.ReadAllText(_folders.SettingsFile).Replace("\"AgentId\"", "\"HeartbeatIntervalSeconds\": 45, \"AgentId\""));
        _service.Steps.Clear();
        await InstallAsync("2", new SetupRequest());

        Assert.Equal(["stop", "protect", "point", "start"], _service.Steps);
        Assert.Contains("2", _service.Program);
        var saved = Installer.ReadSettings()!;
        Assert.Equal(("new-pc", "the-key", "cf-secret", Data), (saved.AgentId, saved.SigningKey, saved.CfAccessClientSecret, saved.DataFolder));
        Assert.Equal(45, Saved().HeartbeatIntervalSeconds);
    }

    [Fact]
    public async Task An_update_that_does_not_start_goes_back_to_the_running_version()
    {
        await InstallAsync("1");
        var (settings, program) = (File.ReadAllText(_folders.SettingsFile), _service.Program);
        _service.Broken = "bad";

        var refused = await Assert.ThrowsAsync<SetupException>(() => InstallAsync("bad", new SetupRequest(Name: "Other name")));
        Assert.Contains("didn't start", refused.Message);
        Assert.True(_service.Running);
        Assert.Equal((program, "1"), (_service.Program, _service.Listed));
        Assert.Equal(settings, File.ReadAllText(_folders.SettingsFile));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_first_install_that_fails_leaves_nothing_behind(bool atCreate)
    {
        if (atCreate) _service.CantCreate = true; else _service.Broken = "1";
        await Assert.ThrowsAsync<SetupException>(() => InstallAsync("1"));
        Assert.Null(_service.Program);
        Assert.Null(_service.Listed);
        Assert.False(Directory.Exists(_folders.Settings));
    }

    [Fact]
    public async Task Nothing_changes_when_a_check_fails()
    {
        await InstallAsync("1");
        _service.Steps.Clear();
        _checks.Refuse = "The server refuses this PC.";
        await Assert.ThrowsAsync<SetupException>(() => InstallAsync("2"));
        Assert.Empty(_service.Steps);
        Assert.True(_service.Running);
    }

    [Fact]
    public async Task A_running_job_is_never_cut_off()
    {
        await InstallAsync("1");
        _service.Steps.Clear();
        using (BusyMarker.Beside(Path.Combine(Data, "agent.db")).Job())
        {
            Assert.Contains("running a job", (await Assert.ThrowsAsync<SetupException>(() => InstallAsync("2"))).Message);
            // Also when the update would move it to another folder.
            await Assert.ThrowsAsync<SetupException>(() => InstallAsync("2", new SetupRequest(DataFolder: Path.Combine(_folder, "elsewhere"))));
            Assert.Throws<SetupException>(() => Installer.Uninstall(deleteData: false));
        }
        Assert.Empty(_service.Steps);
        await InstallAsync("2");
        Assert.True(_service.Running);
    }

    [Fact]
    public async Task Another_agent_on_the_PC_is_left_alone()
    {
        _service.Other = true;
        Assert.Contains("only one", (await Assert.ThrowsAsync<SetupException>(() => InstallAsync("1"))).Message);
        Assert.Empty(_service.Steps);
    }

    [Fact]
    public async Task The_old_agent_goes_only_when_asked_and_only_once_the_worker_runs()
    {
        _old.Path = @"C:\somewhere\agent\CompanyPaisa.Agent.exe";   // installed, not running
        Assert.Contains("Choose to remove it", (await Assert.ThrowsAsync<SetupException>(() => InstallAsync("1"))).Message);
        Assert.Empty(_old.Steps);
        Assert.Empty(_service.Steps);

        await InstallAsync("1", First with { ReplaceOldAgent = "true" });
        Assert.True(_service.Running);
        Assert.Equal(["off", "remove"], _old.Steps);
    }

    [Fact]
    public async Task The_old_agent_is_put_back_when_the_worker_does_not_start()
    {
        _old.Path = @"C:\somewhere\agent\CompanyPaisa.Agent.exe";
        _service.Broken = "1";
        await Assert.ThrowsAsync<SetupException>(() => InstallAsync("1", First with { ReplaceOldAgent = "true" }));
        Assert.Equal(["off", "back"], _old.Steps);
        Assert.Null(_service.Program);
    }

    [Fact]
    public async Task The_old_agent_is_not_stopped_during_a_job_or_when_a_check_fails()
    {
        (_old.Path, _old.Job) = (@"C:\somewhere\agent\CompanyPaisa.Agent.exe", true);
        var replace = First with { ReplaceOldAgent = "true" };
        Assert.Contains("running a job", (await Assert.ThrowsAsync<SetupException>(() => InstallAsync("1", replace))).Message);
        (_old.Job, _checks.Refuse) = (false, "no");
        await Assert.ThrowsAsync<SetupException>(() => InstallAsync("1", replace));
        Assert.Empty(_old.Steps);
    }

    [Fact]
    public async Task An_update_goes_on_beside_an_old_agent_but_says_so()
    {
        await InstallAsync("1");
        _old.Path = @"C:\somewhere\agent\CompanyPaisa.Agent.exe";
        await InstallAsync("2", new SetupRequest());
        Assert.Contains(_said, line => line.Contains("old CompanyPaisa agent"));
        Assert.Empty(_old.Steps);
        await InstallAsync("3", new SetupRequest(ReplaceOldAgent: "True"));
        Assert.Equal(["off", "remove"], _old.Steps);
    }

    [Fact]
    public async Task A_trial_beside_the_real_agent_leaves_it_alone()
    {
        _old.Path = @"C:\somewhere\agent\CompanyPaisa.Agent.exe";
        await Installer.InstallAsync(First with { ReplaceOldAgent = "true" }, Version("1"), "1", "Trial", CancellationToken.None);
        Assert.Empty(_old.Steps);
    }

    [Fact]
    public async Task This_version_and_the_one_before_it_are_kept()
    {
        var unrelated = Directory.CreateDirectory(Path.Combine(_folder, "versions", "notes")).FullName;
        foreach (var version in new[] { "1", "2", "3" }) await InstallAsync(version);
        Assert.Equal(["2", "3", "notes"], Directory.GetDirectories(Path.Combine(_folder, "versions")).Select(Path.GetFileName).Order());
        Assert.True(Directory.Exists(unrelated));
    }

    [Fact]
    public async Task Removing_it_takes_the_key_and_keeps_the_data_unless_asked()
    {
        await InstallAsync("1");
        Directory.CreateDirectory(Path.Combine(Data, "data"));
        File.WriteAllText(Path.Combine(Data, "agent.db"), "");
        Installer.Uninstall(deleteData: false);
        Assert.False(Directory.Exists(_folders.Settings));
        Assert.Equal(((string?)null, (string?)null), (_service.Program, _service.Listed));
        Assert.True(File.Exists(Path.Combine(Data, "agent.db")));

        await InstallAsync("2");
        File.WriteAllText(Path.Combine(Data, "somebody's own.txt"), "");
        Installer.Uninstall(deleteData: true);
        Assert.Equal(["somebody's own.txt"], Directory.GetFileSystemEntries(Data).Select(Path.GetFileName));
    }

    [Fact]
    public async Task A_folder_the_worker_never_used_is_not_emptied()
    {
        await InstallAsync("1");
        Directory.CreateDirectory(Path.Combine(Data, "data"));   // no agent.db: not the worker's
        Installer.Uninstall(deleteData: true);
        Assert.True(Directory.Exists(Path.Combine(Data, "data")));
    }

    [Theory]
    [InlineData(null, "someone@example.com", "x", "connection code is missing")]
    [InlineData("nonsense", "someone@example.com", "x", "isn't a connection code")]
    [InlineData("code", "", "x", "contact email is missing")]
    [InlineData("code", "not an email", "x", "isn't an email address")]
    [InlineData("code", "someone@example.com", "", "data folder is missing")]
    public void A_missing_or_wrong_answer_is_named(string? code, string email, string folder, string expected) =>
        Assert.Contains(expected, Assert.Throws<SetupException>(() => new SetupRequest(code == "code" ? Code : code, ContactEmail: email, DataFolder: folder).Apply(null)).Message);

    [Fact]
    public void Answers_that_are_not_JSON_are_refused_without_repeating_them() =>
        Assert.DoesNotContain("secret", Assert.Throws<SetupException>(() => SetupRequest.Read("{ connectionCode: secret")).Message);

    [Fact]
    public void A_code_without_a_Cloudflare_token_takes_it_from_the_other_answers()
    {
        var bare = new ConnectionCode("https://console.test/", "pc", "key").Encode();
        var options = new SetupRequest(bare, "id ", " secret", "someone@example.com", Data).Apply(null);
        Assert.Equal(("https://console.test", "id", "secret", Environment.MachineName), (options.ControlPlaneUrl, options.CfAccessClientId, options.CfAccessClientSecret, options.Name));
    }

    // ---------- The checks ----------

    private sealed class Answers(HttpStatusCode status, string body = "{}") : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") });
    }

    private Task CheckAsync(HttpStatusCode status = HttpStatusCode.OK, long free = 100L << 30, string? folder = null, string? synced = null, string? body = null) =>
        new SetupChecks(new Answers(status, body ?? JsonSerializer.Serialize(new { revision = "7-abc" })), _ => free, synced is null ? [] : [synced])
            .RunAsync(new SetupRequest(Code, ContactEmail: "someone@example.com", DataFolder: folder ?? Data).Apply(null), _said.Add, CancellationToken.None);

    [Fact]
    public async Task Good_answers_pass_and_say_what_was_found()
    {
        await CheckAsync();
        Assert.Contains(_said, line => line.Contains("revision 7-abc"));
        Assert.False(Directory.Exists(Data));   // only tried
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "refuses this PC")]
    [InlineData(HttpStatusCode.Redirect, "Cloudflare")]
    [InlineData(HttpStatusCode.NotFound, "switched off")]
    public async Task A_server_that_says_no_is_explained(HttpStatusCode status, string expected) =>
        Assert.Contains(expected, (await Assert.ThrowsAsync<SetupException>(() => CheckAsync(status))).Message);

    [Fact]
    public async Task A_small_disk_is_refused_and_a_tight_one_is_mentioned()
    {
        Assert.Contains("needs at least", (await Assert.ThrowsAsync<SetupException>(() => CheckAsync(free: 3L << 30))).Message);
        await CheckAsync(free: 20L << 30);
        Assert.Contains(_said, line => line.StartsWith("Note:"));
    }

    [Fact]
    public async Task A_folder_in_OneDrive_is_refused_but_not_one_beside_it()
    {
        var synced = Path.Combine(_folder, "OneDrive");
        Assert.Contains("OneDrive", (await Assert.ThrowsAsync<SetupException>(() => CheckAsync(folder: Path.Combine(synced, "cp"), synced: synced))).Message);
        await CheckAsync(folder: Path.Combine(_folder, "OneDrive-not"), synced: synced);
    }

    [Fact]
    public async Task A_folder_that_is_not_a_full_path_is_refused() =>
        Assert.Contains("full path", (await Assert.ThrowsAsync<SetupException>(() => CheckAsync(folder: "somewhere"))).Message);

    // ---------- The marker ----------

    [Fact]
    public void The_marker_lasts_until_the_last_job_ends_and_a_leftover_does_not_count()
    {
        var path = Path.Combine(_folder, BusyMarker.FileName);
        var marker = new BusyMarker(path);
        var (first, second) = (marker.Job(), marker.Job());
        first.Dispose();
        first.Dispose();
        Assert.True(new BusyMarker(path).IsBusy());
        second.Dispose();
        Assert.False(new BusyMarker(path).IsBusy());

        File.WriteAllText(path, "");   // the PC lost power
        Assert.False(new BusyMarker(path).IsBusy());
        using (marker.Job()) Assert.True(new BusyMarker(path).IsBusy());
    }

    [Fact]
    public void The_service_account_is_the_one_Windows_makes()
    {
        // TrustedInstaller's id is documented and the same on every PC.
        if (OperatingSystem.IsWindows())
            Assert.Equal("S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464", WindowsWorkerService.AccountOf("TrustedInstaller").Value);
    }
}
