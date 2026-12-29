using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent.Tests;

public sealed class ImporterJobsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("importer-jobs").FullName;
    private readonly string _data, _shipped;
    private readonly List<string> _log = [], _runs = [];
    private readonly Published _published = new();
    private readonly NoFiles _files = new();
    private int _exitCode;

    public ImporterJobsTests()
    {
        _data = Path.Combine(_folder, "work");
        _shipped = Path.Combine(_folder, "shipped");
        Ship("curated/financial-corrections.csv", "by hand");
        Ship("reference/company-sites.csv", "sites");
        foreach (var list in JobFiles.FoundByJobs.Skip(2).Prepend(JobFiles.FoundByJobs[0])) Ship(list, "found");
        Directory.CreateDirectory(Mine("cache/edgar"));
        File.WriteAllText(Mine("cache/edgar/C1.json"), "{}");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void Ship(string path, string text)
    {
        var file = Path.Combine(_shipped, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    private string Mine(string path) => Path.Combine(_data, "data", path);

    /// <summary>The server: hands out its text, and takes a new one only if nobody else changed it.</summary>
    private sealed class Published : IPublishedData
    {
        public string Text = "published";
        public int Revision = 1;
        public Action<Published>? BeforePublish;

        public async Task<string> DownloadAsync(string database, Action<string> log, CancellationToken ct = default)
        {
            await File.WriteAllTextAsync(database, Text, ct);
            return $"r{Revision}";
        }

        public async Task<PublishResult> PublishAsync(string database, string basedOn, string job, Action<string> log, CancellationToken ct = default)
        {
            BeforePublish?.Invoke(this);
            if (basedOn != $"r{Revision}") throw new BatchRefusedException(RefusalCode.StaleRevision, "The data moved on.");
            var text = await File.ReadAllTextAsync(database, ct);
            var changes = text == Text ? 0 : 1;
            (Text, Revision) = (text, Revision + changes);
            return new PublishResult($"r{Revision}", changes, new Dictionary<string, TableCounts>());
        }

        public Task<PublishResult> PublishAsync(string database, string job, Action<string> log, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static readonly DateTimeOffset Due = new(2026, 12, 29, 4, 30, 0, TimeSpan.Zero);
    private readonly Turns _turns = new();

    private sealed class Turns : IJobTurns
    {
        public readonly List<(string Group, string Job, DateTimeOffset? Due)> Asked = [];
        public string? DoneElsewhere;

        public Task<string> RunAsync(string group, string job, DateTimeOffset? due, Func<CancellationToken, Task<string>> work, Action<string> log, CancellationToken ct = default)
        {
            Asked.Add((group, job, due));
            return DoneElsewhere is null ? work(ct) : Task.FromResult(DoneElsewhere);
        }
    }

    [Fact]
    public async Task Every_job_takes_its_turn_and_one_done_elsewhere_touches_nothing()
    {
        await Run("daily-sec-feed");
        await Run("validate-data");
        Assert.Equal([("sec", "daily-sec-feed", Due), ("sec", "validate-data", Due)], _turns.Asked);
        var (runs, fetched) = (_runs.Count, _files.Fetched.Count);
        _turns.DoneElsewhere = "Nothing to do.";
        Assert.Equal("Nothing to do.", await Run("daily-sec-feed"));
        Assert.Equal((runs, fetched), (_runs.Count, _files.Fetched.Count));
    }

    [Fact]
    public void After_days_off_the_run_that_is_due_is_the_last_one()
    {
        var nightly = CronSchedule.Parse("30 4 * * 2-6");
        DateTimeOffset At(int day, int hour) => new(2026, 12, day, hour, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 26, 4, 30, 0, TimeSpan.Zero), nightly.GetLatestDue(At(22, 5), At(28, 12)));
        Assert.Null(nightly.GetLatestDue(At(26, 5), At(28, 12)));
    }

    private Task<string> Run(string id, string contact = "CompanyPaisa test@example.invalid", params (string, string)[] options)
    {
        var importer = new ImporterJobs(_published, _files, new ImporterSettings("importer.exe", _shipped, contact, "reader"), async (command, folder, log, ct, environment) =>
        {
            Assert.Equal((_data, _data, contact), (folder, environment!["COMPANYPAISA_DATA_ROOT"], environment["Importer__Sec__UserAgent"]));
            if (command.FileName == Path.Combine("reader", "python", "python.exe"))
            {
                Assert.Equal(Path.Combine("reader", "extract.py"), command.Arguments[^1]);
                _runs.Add("annual reports");
                return _exitCode;
            }
            Assert.Equal("importer.exe", command.FileName);
            _runs.Add(string.Join(' ', command.Arguments));
            if (!command.Arguments.Contains("--validate")) await File.AppendAllTextAsync(Mine("companypaisa.db"), "+new", ct);
            return _exitCode;
        });
        var catalog = new JobCatalog(WorkerJobs.Create(importer, _turns));
        Assert.True(catalog.TryGet(id, out var job));
        Assert.True(catalog.TryValidateOptions(job, options.ToDictionary(o => o.Item1, o => o.Item2), out var valid, out _));
        return job.BuiltInAction!(new JobContext(_data, valid, _log.Add, Due), CancellationToken.None);
    }

    [Fact]
    public async Task An_update_starts_from_the_published_data_and_publishes_what_changed()
    {
        Assert.Contains("Published 1 changes (revision r2)", await Run("daily-sec-feed"));
        Assert.Equal("published+new", _published.Text);
        Assert.Equal(["--daily-sec --days 3"], _runs);
        // The lists people keep come with the worker, so the server never gets a say in them.
        Assert.Contains("company-sites.csv", _files.Fetched);
        Assert.Contains("annual-reports", _files.Fetched);
        Assert.DoesNotContain("financial-corrections.csv", _files.Fetched);
        Assert.Equal(_files.Fetched, _files.Saved.Single().Names);
    }

    [Fact]
    public async Task Steps_that_dont_check_their_own_result_are_checked_before_publishing()
    {
        await Run("import-salaries", options: ("source", "postings"));
        await Run("import-market", options: [("market", "uk"), ("refreshLists", "true")]);
        await Run("enrich-companies");
        Assert.Equal(["--postings", "--validate --strict", "--market uk --refresh-lists", "--validate --strict", "--enrich", "--validate --strict"], _runs);
    }

    [Fact]
    public async Task The_monthly_refresh_reads_the_annual_reports_between_two_SEC_imports_and_checks_at_the_end()
    {
        Assert.Contains("nothing was published", await Run("full-refresh-pipeline", options: ("noPush", "true")));
        Assert.Empty(_files.Saved);
        _runs.Clear();
        Assert.Contains("Published 1 changes", await Run("full-refresh-pipeline"));
        Assert.Equal(["--market sec --market uk --market eu --market anz --refresh-lists", "annual reports", "--market sec", "--joining-dates", "--enrich",
            "--salaries", "--postings", "--validate --strict"], _runs);
        Assert.Contains("annual-reports", _files.Saved.Single().Names);
    }

    [Fact]
    public async Task Reading_the_annual_reports_keeps_them_on_the_server_even_where_there_were_none()
    {
        File.Delete(Mine("cache/edgar/C1.json"));
        Assert.Contains("No figures changed", await Run("edgar-annual-reports"));
        Assert.Equal(["annual reports"], _runs);
        Assert.Contains("annual-reports", _files.Saved.Single().Names);
    }

    [Fact]
    public async Task A_failed_step_publishes_nothing()
    {
        _exitCode = 1;
        Assert.Contains("Nothing was published", (await Assert.ThrowsAsync<InvalidOperationException>(() => Run("import-salaries"))).Message);
        Assert.Single(_runs);   // the steps after it don't run
        Assert.Equal(["job-ads"], _files.Saved.Single().Names);   // ads that were seen can't be seen again
        Assert.Equal("published", _published.Text);
    }

    [Fact]
    public async Task A_trial_and_a_check_publish_nothing()
    {
        Assert.Contains("nothing was published", await Run("daily-sec-feed", options: ("dryRun", "true")));
        Assert.Empty(_files.Saved);
        Assert.Contains("nothing was published", await Run("validate-data"));
        Assert.Contains("validation-report.md", _files.Saved.Single().Names);
        Assert.DoesNotContain("company-sites.csv", _files.Saved.Single().Names);
        Assert.Equal(["--daily-sec --days 3 --dry-run", "--validate --strict"], _runs);
        Assert.Equal("published", _published.Text);
    }

    [Fact]
    public async Task When_another_PC_published_meanwhile_it_starts_again_from_that_once()
    {
        _published.BeforePublish = p => { p.BeforePublish = null; (p.Text, p.Revision) = ("theirs", 7); };
        Assert.Contains("revision r8", await Run("daily-sec-feed"));
        Assert.Equal("theirs+new", _published.Text);
        Assert.Equal(2, _runs.Count);

        _published.BeforePublish = p => p.Revision++;   // every time
        await Assert.ThrowsAsync<BatchRefusedException>(() => Run("daily-sec-feed"));
        Assert.Equal(4, _runs.Count);
    }

    [Fact]
    public async Task Lists_kept_by_hand_come_with_the_worker_and_the_others_stay_as_the_jobs_left_them()
    {
        await Run("validate-data");
        Assert.Equal("sites", File.ReadAllText(Mine("reference/company-sites.csv")));
        File.WriteAllText(Mine("reference/company-sites.csv"), "sites and more");
        Ship("reference/company-sites.csv", "newer sites");
        Ship("curated/financial-corrections.csv", "by hand, corrected");

        await Run("validate-data");
        Assert.Equal("sites and more", File.ReadAllText(Mine("reference/company-sites.csv")));
        Assert.Equal("by hand, corrected", File.ReadAllText(Mine("curated/financial-corrections.csv")));
    }

    [Fact]
    public async Task SEC_figures_arent_published_without_what_the_annual_reports_said()
    {
        File.Delete(Mine("cache/edgar/C1.json"));
        foreach (var id in new[] { "daily-sec-feed", "import-market" })
            Assert.Contains("edgar", (await Assert.ThrowsAsync<InvalidOperationException>(() => Run(id))).Message);
        Assert.Empty(_runs);
        await Run("daily-sec-feed", options: ("dryRun", "true"));
        await Run("import-market", options: ("market", "uk"));   // doesn't use them

        _files.OnFetch = () => File.WriteAllText(Mine("cache/edgar/C1.json"), "{}");   // the server has them
        await Run("daily-sec-feed");
    }

    [Fact]
    public async Task Lists_only_jobs_write_dont_have_to_come_with_the_worker()
    {
        foreach (var list in JobFiles.FoundByJobs) File.Delete(Path.Combine(_shipped, list));
        // Nowhere: publishing without them would take the companies' websites and positions off the site.
        Assert.Contains("company-sites.csv", (await Assert.ThrowsAsync<InvalidOperationException>(() => Run("daily-sec-feed"))).Message);
        Assert.Empty(_runs);

        _files.OnFetch = () =>   // the server has them
        {
            Directory.CreateDirectory(Mine("reference"));
            foreach (var list in JobFiles.FoundByJobs) File.WriteAllText(Mine(list), "found");
        };
        await Run("daily-sec-feed");
        foreach (var list in JobFiles.FoundByJobs) Assert.Contains(Path.GetFileName(list), _files.Fetched);
    }

    [Fact]
    public async Task New_postcodes_are_reported_because_the_site_has_its_own_copy()
    {
        Ship("reference/eu-postcodes.csv", "old");
        await Run("daily-sec-feed");
        Assert.DoesNotContain(_log, l => l.Contains("eu-postcodes"));
        File.WriteAllText(Mine("reference/eu-postcodes.csv"), "old and new");
        await Run("daily-sec-feed");
        Assert.Contains(_log, l => l.Contains("eu-postcodes.csv differs"));
    }

    [Fact]
    public async Task Nothing_runs_without_a_contact_for_the_SEC()
    {
        Assert.Contains("SecUserAgent", (await Assert.ThrowsAsync<InvalidOperationException>(() => Run("daily-sec-feed", contact: ""))).Message);
        Assert.Empty(_runs);
    }

    [Fact]
    public void The_console_sees_the_same_jobs_as_with_the_repository()
    {
        var repository = RepositoryJobs.Create(new SendDataJob(_published, _files));
        var worker = WorkerJobs.Create(new ImporterJobs(_published, _files, new ImporterSettings("", "", "", "")), _turns);
        foreach (var job in worker)
        {
            var same = repository.Single(j => j.Id == job.Id);
            Assert.Equal((same.Name, same.DefaultSchedule), (job.Name, job.DefaultSchedule));
            Assert.Equal(same.AllowedOptions.Select(o => (o.Name, o.DefaultValue, string.Join(',', o.AllowedValues))), job.AllowedOptions.Select(o => (o.Name, o.DefaultValue, string.Join(',', o.AllowedValues))));
        }
        // send-data only copies main's database to the server, which the worker does itself.
        Assert.Equal(["send-data"], repository.Select(j => j.Id).Except(worker.Select(j => j.Id)).Order());
    }
}
