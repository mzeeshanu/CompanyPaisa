using System.Security.Cryptography;
using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Services;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Infrastructure.Services;
using CompanyPaisa.Ingestion.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Ingestion.Tests;

/// <summary>What ADR 0003 promises: the same data twice changes nothing, a batch is saved whole or not at all, nothing is lost by accident.</summary>
public sealed class IngestionTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 5, 0, 0, TimeSpan.Zero);
    private readonly string _folder = Directory.CreateTempSubdirectory("ingestion").FullName;
    private readonly string _seed, _live;
    private readonly IngestionOptions _options;
    private readonly SqliteBatchJournal _journal;
    private readonly SqliteDataSetIngestor _ingestor;
    private SqliteDataSetHistory _history = null!;   // of the newest site made

    // The same starting data for every test, written once.
    private static readonly Lazy<byte[]> Seed = new(() =>
    {
        var folder = Directory.CreateTempSubdirectory("ingestion-seed").FullName;
        var path = Path.Combine(folder, "seed.db");
        Publish(path, Companies(40));
        SqliteDataStore.ReplaceJobSalaries(path, [Salary("C1", "Engineer", 100_000), Salary("C1", "Engineer", 110_000), Salary("C2", "Nurse", 80_000)],
            new JobSalarySource(new(2026, 1, 1), new(2026, 9, 30), "test"));
        var bytes = File.ReadAllBytes(path);
        Directory.Delete(folder, recursive: true);
        return bytes;
    });

    public IngestionTests()
    {
        _seed = Path.Combine(_folder, "seed.db");
        _live = Path.Combine(_folder, "site", "live.db");
        File.WriteAllBytes(_seed, Seed.Value);
        _options = new IngestionOptions { Enabled = true, DatabasePath = _live, SeedPath = _seed, RevisionsKept = 2 };
        _journal = new SqliteBatchJournal(Options.Create(_options), new Paths());
        _ingestor = NewIngestor();
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task A_batch_makes_the_published_data_the_same_as_the_workers()
    {
        var (before, after) = await Work(db =>
        {
            Run(db, "UPDATE financials SET revenue = 999 WHERE company_id = 'C1'");
            Run(db, "INSERT INTO filings (url) VALUES ('~sec/1/new')");
            Run(db, "INSERT INTO financials (company_id, market, period_type, fiscal_year, revenue, net_income, eps, filing_id) SELECT 'C1', 'sec', 'Annual', 2026, 5, 1, 1.25, max(id) FROM filings");
            Run(db, "DELETE FROM executive_compensation WHERE company_id = 'C3'");
            Run(db, "DELETE FROM job_salaries WHERE company_id = 'C1' AND median = 110000");
        });
        var result = await Send(Batch(before, after));

        Assert.True(result.Changed);
        Assert.StartsWith("1-", result.Revision);
        Assert.Equal(new TableCounts(1, 1, 0, 0), result.Tables["financials"]);
        Assert.Equal(1, result.Tables["executive_compensation"].Removed);
        Assert.Equal(0, BatchFormatCount(_live, after));   // nothing left to send
        var site = SqliteDataStore.Read(_live, Now);
        Assert.Equal("https://www.sec.gov/Archives/edgar/data/1/new", site.Financials.Single(f => f.FiscalYear == 2026).SourceFiling);
        Assert.Equal(1.25m, site.Financials.Single(f => f.FiscalYear == 2026).Eps);
        Assert.Single(site.JobSalaries, j => j.CompanyId == "C1");
    }

    [Fact]
    public async Task Without_any_database_it_says_so_and_makes_none()
    {
        File.Delete(_seed);
        var error = await Assert.ThrowsAsync<FileNotFoundException>(() => _ingestor.CurrentRevisionAsync());
        Assert.Contains("volume", error.Message);
        Assert.False(File.Exists(_live));

        File.WriteAllBytes(_seed, Seed.Value);   // put back: no restart needed
        Assert.StartsWith("0-", (await _ingestor.CurrentRevisionAsync()));
        File.Delete(_seed);                      // only the first start needs it
        Assert.StartsWith("0-", (await NewIngestor().CurrentRevisionAsync()));
    }

    [Fact]
    public async Task The_same_batch_twice_is_applied_once()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE financials SET revenue = 999 WHERE company_id = 'C1'"));
        var batch = Batch(before, after);
        var first = await Send(batch);
        var bytes = Hash(_live);
        var again = await Send(batch);

        Assert.True(again.Repeated);
        Assert.Equal((first.Revision, first.AppliedAt), (again.Revision, again.AppliedAt));
        Assert.Equal(first.Tables, again.Tables);
        Assert.Equal(bytes, Hash(_live));
        // Still true after a restart: the record is in the data set itself.
        var restarted = NewIngestor();
        Assert.True((await restarted.ApplyAsync(batch)).Repeated);
    }

    [Fact]
    public async Task The_same_facts_in_a_new_batch_change_nothing()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE financials SET revenue = 999 WHERE company_id = 'C1'"));
        var first = await Send(Batch(before, after));
        var bytes = Hash(_live);
        // Every row again, whatever changed: as a worker that lost its place might send.
        var all = Write(first.Revision, Everything(after));
        var result = await Send(all);

        Assert.False(result.Changed);
        Assert.Equal(first.Revision, result.Revision);
        Assert.All(result.Tables.Values, t => Assert.Equal((0, 0, 0), (t.Added, t.Changed, t.Removed)));
        Assert.Equal(40, result.Tables["companies"].Unchanged);
        Assert.Equal(bytes, Hash(_live));
    }

    [Fact]
    public async Task An_id_used_for_other_content_is_refused()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE financials SET revenue = 999 WHERE company_id = 'C1'"));
        var batch = Batch(before, after);
        await Send(batch);
        await Refused(RefusalCode.BatchIdReused, Write("x", []) with { BatchId = batch.BatchId });
    }

    [Fact]
    public async Task A_batch_built_on_an_older_revision_is_refused()
    {
        var one = await Work(db => Run(db, "UPDATE financials SET revenue = 1 WHERE company_id = 'C1'"));
        var two = await Work(db => Run(db, "UPDATE financials SET revenue = 2 WHERE company_id = 'C1'"));
        await Send(Batch(one.Before, one.After));
        await Refused(RefusalCode.StaleRevision, Batch(two.Before, two.After));
    }

    [Fact]
    public async Task Of_two_batches_at_once_one_is_applied()
    {
        var one = await Work(db => Run(db, "UPDATE financials SET revenue = 1 WHERE company_id = 'C1'"));
        var two = await Work(db => Run(db, "UPDATE financials SET revenue = 2 WHERE company_id = 'C1'"));
        var sent = await Task.WhenAll(new[] { Batch(one.Before, one.After), Batch(two.Before, two.After) }.Select(async b =>
        {
            try { return (await _ingestor.ApplyAsync(b)).Changed ? "applied" : ""; }
            catch (BatchRefusedException ex) { return ex.Code.ToString(); }
        }));
        Assert.Equal(["StaleRevision", "applied"], sent.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_batch_that_fails_half_way_leaves_no_trace()
    {
        var revision = await _ingestor.CurrentRevisionAsync();
        var bytes = Hash(_live);
        IReadOnlyList<string> person = ["person_id", "market", "name", "sec_cik"];
        var good = new PutRow("people", ["new-person", "sec", "New Person", null]);
        // A name missing: the database itself refuses it.
        await Refused(RefusalCode.ChecksFailed, Write(revision, [good, new PutRow("people", ["other", "sec", null, null])], new() { ["people"] = person }));
        // Pay for a company that isn't there: only the site's rules notice.
        await Refused(RefusalCode.ChecksFailed, Write(revision, [good, new PutRow("financials", ["GHOST", "sec", "Annual", 2025, null, 5, 1])],
            new() { ["people"] = person, ["financials"] = ["company_id", "market", "period_type", "fiscal_year", "fiscal_quarter", "revenue", "net_income"] }));
        // Text where an amount belongs: the site couldn't load it.
        await Refused(RefusalCode.ChecksFailed, Write(revision, [new PutRow("financials", ["C1", "sec", "Annual", 2025, null, "lots", 1])],
            new() { ["financials"] = ["company_id", "market", "period_type", "fiscal_year", "fiscal_quarter", "revenue", "net_income"] }));

        Assert.Equal(bytes, Hash(_live));
        Assert.Equal(["live.db", "live.db.journal"], Directory.GetFileSystemEntries(Path.GetDirectoryName(_live)!).Select(Path.GetFileName).Order());
        Assert.All(_journal.Recent(10), a => Assert.Equal("ChecksFailed", a.Outcome));
    }

    [Fact]
    public async Task A_batch_cut_short_or_damaged_is_refused()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE financials SET revenue = 999"));
        var batch = Batch(before, after);
        var whole = await File.ReadAllBytesAsync(batch.Path);
        foreach (var bytes in new[] { whole[..(whole.Length / 2)], [], "not a batch"u8.ToArray() })
        {
            await File.WriteAllBytesAsync(batch.Path, bytes);
            await Refused(RefusalCode.Malformed, batch);
        }
        await Refused(RefusalCode.Malformed, Write(await _ingestor.CurrentRevisionAsync(), [new PutRow("sqlite_master", ["x"])], new() { ["sqlite_master"] = ["name"] }));
        await Refused(RefusalCode.Malformed, Write(await _ingestor.CurrentRevisionAsync(), [], new() { ["people"] = ["person_id", "market", "name = 'x' --"] }));
    }

    [Fact]
    public async Task Losing_many_rows_needs_an_ok_for_that_batch()
    {
        var (before, after) = await Work(db =>
        {
            foreach (var table in new[] { "financials", "executive_compensation", "job_salaries", "locations", "companies" })
                Run(db, $"DELETE FROM {table} WHERE CAST(substr(company_id, 2) AS INTEGER) > 10");
        });
        var batch = Batch(before, after);
        await Refused(RefusalCode.TooManyRemovals, batch);
        Assert.Equal(40, SqliteDataStore.Read(_live, Now).Companies.Count);

        Assert.False(_journal.AllowRemovals(Guid.NewGuid().ToString("D"), "zee", Now));
        Assert.True(_journal.AllowRemovals(batch.BatchId, "zee", Now));
        // The OK is for what was asked, not for anything else under the same id.
        await Refused(RefusalCode.TooManyRemovals, Write(await _ingestor.CurrentRevisionAsync(),
            Enumerable.Range(1, 30).Select(i => (Change)new DeleteRow("companies", [$"C{i}"])), new() { ["companies"] = ["company_id"] }) with { BatchId = batch.BatchId });
        await Send(batch);
        Assert.Equal(10, SqliteDataStore.Read(_live, Now).Companies.Count);
    }

    [Fact]
    public async Task A_list_of_the_last_months_may_move_on_but_not_shrink()
    {
        static void Hires(SqliteConnection db, int from, int count) => Run(db, $"""
            WITH RECURSIVE n(i) AS (SELECT {from} UNION ALL SELECT i + 1 FROM n WHERE i < {from + count - 1})
            INSERT INTO new_executives (company_id, market, name, title, announced_on, package)
            SELECT 'C1', 'sec', 'Person ' || i, 'CEO', '2026-01-01', '[]' FROM n
            """);
        var (before, after) = await Work(db => Hires(db, 1, 100));
        await Send(Batch(before, after));

        (before, after) = await Work(db => { Run(db, "DELETE FROM new_executives WHERE rowid IN (SELECT rowid FROM new_executives LIMIT 60)"); Hires(db, 101, 50); });
        Assert.Equal((50, 60), ((await Send(Batch(before, after))).Tables["new_executives"] is var c ? (c.Added, c.Removed) : default));

        (before, after) = await Work(db => { Run(db, "DELETE FROM new_executives WHERE rowid IN (SELECT rowid FROM new_executives LIMIT 60)"); Hires(db, 201, 10); });
        await Refused(RefusalCode.TooManyRemovals, Batch(before, after));
    }

    [Fact]
    public async Task Changed_rows_keep_their_place()
    {
        var order = StoredOrder(_seed);
        // The importer writes a whole market again, in another order.
        var (before, after) = await Work(_ => { }, path => Publish(path, Enumerable.Reverse(Companies(40)).Select(c => c with { Name = c.Name + " Inc" }).ToList()));
        await Send(Batch(before, after));
        var now = SqliteDataStore.Read(_live, Now).Companies;
        Assert.Equal(order, StoredOrder(_live));
        Assert.All(now, c => Assert.EndsWith(" Inc", c.Name));
    }

    private static List<string> StoredOrder(string path)
    {
        using var db = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT company_id FROM companies ORDER BY rowid";
        using var r = cmd.ExecuteReader();
        var ids = new List<string>();
        while (r.Read()) ids.Add(r.GetString(0));
        return ids;
    }

    [Fact]
    public async Task Earlier_revisions_are_kept_and_a_snapshot_is_the_current_one()
    {
        for (var i = 1; i <= 4; i++)
        {
            var (before, after) = await Work(db => Run(db, $"UPDATE financials SET revenue = {i}"));
            await Send(Batch(before, after));
        }
        Assert.Equal(["2", "3"], Directory.GetFiles(_live + ".revisions").Select(f => Path.GetFileName(f).Split('-')[0]).Order());
        var (revision, stream) = await _ingestor.SnapshotAsync();
        await using (stream) Assert.True(stream.Length > 0);
        Assert.StartsWith("4-", revision);
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(_live)!, "*.snapshot"));
    }

    [Fact]
    public async Task Going_back_shows_the_older_data_under_a_new_number_and_can_be_undone()
    {
        var signal = new DataChangeSignal();
        var (ingestor, site) = NewSite([], signal);
        async Task<BatchResult> Rename(string name)
        {
            var (before, after) = await Work(db => Run(db, $"UPDATE companies SET name = '{name}' WHERE company_id = 'C1'"));
            return await ingestor.ApplyAsync(Batch(before, after));
        }
        async Task<string> Shown() => (await site.GetCompanyAsync("C1"))!.Name;
        var good = (await Rename("Good")).Revision;
        var (oldBefore, oldAfter) = await Work(db => Run(db, "UPDATE financials SET revenue = 7"));
        var bad = (await Rename("Bad")).Revision;

        var list = await _history.ListAsync();
        Assert.Equal([bad, good, list[2].Revision], list.Select(r => r.Revision));
        Assert.Equal([true, false, false], list.Select(r => r.Current));
        Assert.Equal(("test-job", 40L), (list[1].Job, list[1].Companies));
        Assert.Null(list[2].PublishedAt);

        var third = await _history.GoBackAsync(good, bad);
        Assert.StartsWith("3-", third);
        Assert.Equal("Good", await Shown());
        Assert.Equal("Good", SqliteDataStore.Read(_live, Now).Companies.Single(c => c.CompanyId == "C1").Name);
        list = await _history.ListAsync();
        Assert.Equal([third, bad, good], list.Select(r => r.Revision));
        Assert.Equal($"Went back to {good}", list[0].Job);
        Assert.Equal("wentBack", _journal.Recent(1)[0].Outcome);

        // Work that started before is refused, from the good data too; new work builds on what is shown now.
        await Assert.ThrowsAsync<BatchRefusedException>(() => ingestor.ApplyAsync(Batch(oldBefore, oldAfter)));
        Assert.StartsWith("4-", (await Rename("Next")).Revision);
        Assert.StartsWith("5-", await _history.GoBackAsync(third!, await ingestor.CurrentRevisionAsync()));
        Assert.Equal("Good", await Shown());
    }

    [Fact]
    public async Task Going_back_is_refused_when_the_data_moved_on_or_the_revision_is_gone()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE financials SET revenue = 1"));
        var first = await _ingestor.CurrentRevisionAsync();
        await Send(Batch(before, after));
        var bytes = Hash(_live);

        Assert.Equal(RefusalCode.StaleRevision, (await Assert.ThrowsAsync<BatchRefusedException>(() => _history.GoBackAsync(first, first))).Code);
        var now = await _ingestor.CurrentRevisionAsync();
        foreach (var unknown in new[] { "9-aaaaaaaa", "", "..", "../live", now }) Assert.Null(await _history.GoBackAsync(unknown, now));

        // From a newer version of the site, after going back to an older one of those.
        using (var db = Connect(Path.Combine(_live + ".revisions", first + ".db"))) Run(db, $"PRAGMA user_version = {SqliteDataStore.SchemaVersion + 1}");
        Assert.Equal(RefusalCode.UnsupportedSchema, (await Assert.ThrowsAsync<BatchRefusedException>(() => _history.GoBackAsync(first, now))).Code);
        Assert.Equal(bytes, Hash(_live));
        Assert.False(File.Exists(_live + ".incoming"));
    }

    [Fact]
    public async Task Going_back_to_data_the_site_cant_show_changes_nothing()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE financials SET revenue = 1"));
        var first = await _ingestor.CurrentRevisionAsync();
        await Send(Batch(before, after));
        var bytes = Hash(_live);
        NewSite([new BrokenReader()]);
        Assert.Equal(RefusalCode.ChecksFailed, (await Assert.ThrowsAsync<BatchRefusedException>(async () => await _history.GoBackAsync(first, await _ingestor.CurrentRevisionAsync()))).Code);
        Assert.Equal(bytes, Hash(_live));
    }

    [Fact]
    public async Task A_kept_revision_from_before_the_newest_layout_is_upgraded_and_half_written_ones_are_cleared()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE financials SET revenue = 1"));
        var first = await _ingestor.CurrentRevisionAsync();
        await Send(Batch(before, after));
        using (var db = Connect(Path.Combine(_live + ".revisions", first + ".db")))
            Run(db, "ALTER TABLE executive_compensation DROP COLUMN options_exercised; ALTER TABLE executive_compensation DROP COLUMN stock_vested; PRAGMA user_version = 7");
        var half = Path.Combine(_live + ".revisions", "7-half.db.incoming");
        File.WriteAllText(half, "half");

        var restarted = NewIngestor();
        Assert.Equal(2, (await _history.ListAsync()).Count);
        Assert.False(File.Exists(half));
        Assert.NotNull(await _history.GoBackAsync(first, await restarted.CurrentRevisionAsync()));
        Assert.True(DataSetState.HasCurrentLayout(_live));
        Assert.All(SqliteDataStore.Read(_live, Now).Financials, f => Assert.Equal(1_000, f.Revenue));
    }

    [Fact]
    public async Task Too_much_unpacked_data_is_refused()
    {
        var batch = Write(await _ingestor.CurrentRevisionAsync(),
            Enumerable.Range(0, 30_000).Select(i => (Change)new PutRow("people", [$"p{i}", "sec", new string('x', 80), null])), new() { ["people"] = ["person_id", "market", "name", "sec_cik"] });
        _options.MaxUnpackedMegabytes = 1;
        await Refused(RefusalCode.TooLarge, batch);
    }

    /// <summary>CP-198, CP-199: the site's file gets the new columns when the new version starts, and a worker without them leaves them alone.</summary>
    [Fact]
    public async Task A_file_from_before_the_newest_columns_is_upgraded_and_takes_batches_from_both_layouts()
    {
        const string back = "ALTER TABLE executive_compensation DROP COLUMN options_exercised; ALTER TABLE executive_compensation DROP COLUMN stock_vested; PRAGMA user_version = 7";
        using (var db = Connect(_seed)) Run(db, back);
        await _ingestor.CurrentRevisionAsync();   // the first request after the new version starts

        var (before, after) = await Work(db => Run(db, "UPDATE executive_compensation SET options_exercised = 300, stock_vested = 0 WHERE company_id = 'C1'"));
        Assert.True((await Send(Batch(before, after))).Changed);

        var (oldBefore, oldAfter) = await Work(db => Run(db, "UPDATE executive_compensation SET title = 'CEO' WHERE company_id = 'C1'"));
        foreach (var file in new[] { oldBefore, oldAfter }) using (var db = Connect(file)) Run(db, back);
        Assert.True((await Send(Batch(oldBefore, oldAfter))).Changed);

        var pay = SqliteDataStore.Read(_live, Now).Pay.Single(p => p.CompanyId == "C1");
        Assert.Equal((300m, 0m), (pay.OptionsExercised, pay.StockVested));
        Assert.Null(SqliteDataStore.Read(_live, Now).Pay.Single(p => p.CompanyId == "C2").OptionsExercised);
    }

    // ---- Helpers ---------------------------------------------------------------------------------------------------

    private SqliteDataSetIngestor NewIngestor() => NewSite([]).Ingestor;

    private (SqliteDataSetIngestor Ingestor, PublishedCompanyRepository Site) NewSite(IPublishedDataReader[] others, IDataChangeSignal? signal = null)
    {
        var database = new PublishedDatabase(Options.Create(_options), new Paths(), new Clock(), NullLogger<PublishedDatabase>.Instance);
        var site = new PublishedCompanyRepository(database, new Clock(), signal ?? new DataChangeSignal(), NullLogger<PublishedCompanyRepository>.Instance);
        IPublishedDataReader[] readers = signal is null ? others : [site, .. others];
        var publication = new Publication(Options.Create(_options), database, readers);
        _history = new SqliteDataSetHistory(database, publication, new Clock(), _journal, NullLogger<SqliteDataSetHistory>.Instance);
        return (new SqliteDataSetIngestor(Options.Create(_options), database, publication, new Clock(), _journal, NullLogger<SqliteDataSetIngestor>.Instance), site);
    }

    [Fact]
    public async Task The_site_shows_an_update_as_soon_as_it_is_applied()
    {
        var signal = new DataChangeSignal();
        var (ingestor, site) = NewSite([], signal);
        Assert.Equal("Company 1", (await site.GetCompanyAsync("C1"))!.Name);   // also creates the file, from the seed
        var (before, after) = await Work(db => Run(db, "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'"));
        var batch = Batch(before, after);

        await ingestor.ApplyAsync(batch);
        Assert.Equal("Renamed", (await site.GetCompanyAsync("C1"))!.Name);
        Assert.Equal(1, signal.Generation);
        var shown = await site.GetCompaniesAsync();
        await ingestor.ApplyAsync(batch);   // a repeat changes nothing, so nothing is swapped or purged
        Assert.Equal(1, signal.Generation);
        Assert.Same(shown, await site.GetCompaniesAsync());
        // After a restart it reads the same from the file.
        Assert.Equal("Renamed", (await NewSite([], signal).Site.GetCompanyAsync("C1"))!.Name);
    }

    [Fact]
    public async Task An_update_that_arrives_before_the_first_visitor_shows_too()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'"));
        var (ingestor, site) = NewSite([], new DataChangeSignal());
        await ingestor.ApplyAsync(Batch(before, after));
        Assert.Equal("Renamed", (await site.GetCompanyAsync("C1"))!.Name);
    }

    [Fact]
    public async Task Visitors_and_updates_at_the_same_moment_dont_wait_for_each_other_forever()
    {
        var (before, after) = await Work(db => Run(db, "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'"));
        var (ingestor, site) = NewSite([], new DataChangeSignal());
        var visitors = Enumerable.Range(0, 8).Select(_ => Task.Run(() => site.GetCompanyAsync("C1"))).ToList();
        await Task.WhenAll([ingestor.ApplyAsync(Batch(before, after)), .. visitors]).WaitAsync(TimeSpan.FromSeconds(60));
        Assert.Equal("Renamed", (await site.GetCompanyAsync("C1"))!.Name);
    }

    private sealed class BrokenReader : IPublishedDataReader
    {
        public void EnsureLoaded() { }
        public Action Prepare(CompanyData data) => throw new ArgumentException("can't be shown");
    }

    [Fact]
    public async Task Data_the_site_cant_show_is_refused_and_the_last_good_data_stays()
    {
        var signal = new DataChangeSignal();
        var (ingestor, site) = NewSite([new BrokenReader()], signal);
        Assert.Equal("Company 1", (await site.GetCompanyAsync("C1"))!.Name);
        var (before, after) = await Work(db => Run(db, "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'"));
        var bytes = Hash(_live);

        var ex = await Assert.ThrowsAsync<BatchRefusedException>(() => ingestor.ApplyAsync(Batch(before, after)));
        Assert.Equal(RefusalCode.ChecksFailed, ex.Code);
        Assert.Equal(bytes, Hash(_live));
        Assert.Equal("Company 1", (await site.GetCompanyAsync("C1"))!.Name);
        Assert.Equal(0, signal.Generation);
    }

    [Fact]
    public async Task What_was_worked_out_from_the_old_data_goes_with_it()
    {
        var (ingestor, site) = NewSite([], new DataChangeSignal());
        var perDataSet = new PerDataSet<List<string>>(site, (companies, _) => Task.FromResult(companies.Select(c => c.Name).ToList()));
        var (before, after) = await Work(db => Run(db, "UPDATE companies SET name = 'Renamed' WHERE company_id = 'C1'"));

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        WeakReference Old()
        {
            var list = perDataSet.GetAsync().GetAwaiter().GetResult();
            Assert.Same(list, perDataSet.GetAsync().GetAwaiter().GetResult());
            return new WeakReference(list);
        }
        var old = await Task.Run(Old);
        await ingestor.ApplyAsync(Batch(before, after));
        for (var i = 0; i < 10 && old.IsAlive; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); await Task.Delay(20); }
        Assert.False(old.IsAlive);
        Assert.Contains("Renamed", await perDataSet.GetAsync());
    }

    private Task<BatchResult> Send(IncomingBatch batch) => _ingestor.ApplyAsync(batch);

    private async Task Refused(RefusalCode code, IncomingBatch batch) =>
        Assert.Equal(code, (await Assert.ThrowsAsync<BatchRefusedException>(() => _ingestor.ApplyAsync(batch))).Code);

    /// <summary>What a worker does: takes a snapshot and runs a job on a copy of it.</summary>
    private async Task<(string Before, string After)> Work(Action<SqliteConnection> job, Action<string>? importer = null)
    {
        var before = Path.Combine(_folder, $"{Guid.NewGuid():N}.before.db");
        var (_, stream) = await _ingestor.SnapshotAsync();
        await using (stream)
        await using (var file = File.Create(before)) await stream.CopyToAsync(file);
        var after = before.Replace(".before.", ".after.");
        File.Copy(before, after);
        using (var db = Connect(after)) job(db);
        importer?.Invoke(after);
        return (before, after);
    }

    private IncomingBatch Batch(string before, string after)
    {
        var path = Path.Combine(_folder, $"{Guid.NewGuid():N}.batch");
        using (var file = File.Create(path)) DataSetComparer.WriteBatch(before, after, file, "test-job", "1.0");
        return new IncomingBatch(Guid.NewGuid().ToString("D"), Hash(path), "test-pc", path);
    }

    private static int BatchFormatCount(string before, string after) => DataSetComparer.WriteBatch(before, after, Stream.Null, "test-job", "1.0");

    private IncomingBatch Write(string revision, IEnumerable<Change> changes, Dictionary<string, IReadOnlyList<string>>? columns = null)
    {
        var path = Path.Combine(_folder, $"{Guid.NewGuid():N}.batch");
        using (var file = File.Create(path))
            BatchFormat.Write(file, new BatchHeader(BatchFormat.Version, SqliteDataStore.SchemaVersion, revision, "test-job", "1.0", columns ?? _allColumns), changes);
        return new IncomingBatch(Guid.NewGuid().ToString("D"), Hash(path), "test-pc", path);
    }

    private readonly Dictionary<string, IReadOnlyList<string>> _allColumns = [];

    /// <summary>Every row of a file as changes: compared with an emptied copy of itself.</summary>
    private List<Change> Everything(string path)
    {
        var empty = path + ".empty";
        File.Copy(path, empty);
        using (var db = Connect(empty)) foreach (var t in FactTables.All) Run(db, $"DELETE FROM {t.Name}");
        using var bytes = new MemoryStream();
        DataSetComparer.WriteBatch(empty, path, bytes, "test-job", "1.0");
        bytes.Position = 0;
        var (header, changes) = BatchFormat.Read(bytes, long.MaxValue);
        var all = changes.ToList();
        foreach (var (table, columns) in header.Columns) _allColumns[table] = columns;
        return all;
    }

    private static List<Company> Companies(int count) => Enumerable.Range(1, count).Select(i => new Company
    {
        CompanyId = $"C{i}", Name = $"Company {i}", Ticker = $"C{i}", Exchange = "Nasdaq", Sector = "Technology", Currency = "USD", Market = "sec"
    }).ToList();

    private static void Publish(string path, IReadOnlyList<Company> companies) => SqliteDataStore.ReplaceMarket(path, "sec", new CompanyData(
        companies,
        companies.Select(c => new CompanyLocation
        {
            LocationId = c.CompanyId + "-hq", CompanyId = c.CompanyId, Type = LocationType.Headquarters, Label = "HQ", Street = "1 Main St", City = "Lehi",
            State = "UT", PostalCode = "84043", Point = new GeoPoint(40.4, -111.8)
        }).ToList(),
        companies.Select(c => new FinancialPeriod
        {
            CompanyId = c.CompanyId, PeriodType = PeriodType.Annual, FiscalYear = 2025, Revenue = 1_000, NetIncome = 100,
            SourceFiling = $"https://www.sec.gov/Archives/edgar/data/1/{c.CompanyId}"
        }).ToList(),
        companies.Select(c => new ExecutiveCompensation
        {
            CompanyId = c.CompanyId, PersonId = $"person-{c.CompanyId}", ExecutiveName = "Ada Jones", Title = "Chief Executive Officer", Year = 2025,
            Salary = 1_000, Bonus = 0, StockAwards = 0, Other = 0, Total = 1_000
        }).ToList(),
        companies.Select(c => new Person { PersonId = $"person-{c.CompanyId}", Name = "Ada Jones" }).ToList(),
        new DataSetMetadata("test", null, false, Now)), new Dictionary<string, string> { ["data_version"] = "test", ["as_of_date"] = "2026-12-24" });

    private static JobSalary Salary(string company, string title, decimal median) => new()
    {
        CompanyId = company, Title = title, City = "Lehi", State = "UT", Filings = 5, Low = median, Median = median, High = median, Min = median, Max = median
    };

    private static SqliteConnection Connect(string path)
    {
        var db = new SqliteConnection($"Data Source={path};Pooling=False");
        db.Open();
        return db;
    }

    private static void Run(SqliteConnection db, string sql)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    private sealed class Paths : IFilePathResolver { public string Resolve(string path) => Path.GetFullPath(path); }
    private sealed class Clock : IClock { public DateTimeOffset UtcNow => Now; }
}
