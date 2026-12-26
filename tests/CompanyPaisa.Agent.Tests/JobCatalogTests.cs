using CompanyPaisa.Ingestion;

namespace CompanyPaisa.Agent.Tests;

public class JobCatalogTests
{
    private static readonly JobCatalog Catalog = new(RepositoryJobs.Create(new SendDataJob(new NoPublisher(), new NoFiles())));

    private static string Command(params (string, string)[] options) => Command("daily-sec-feed", options);

    private static string Command(string id, params (string, string)[] options)
    {
        var catalog = Catalog;
        Assert.True(catalog.TryGet(id, out var job));
        Assert.True(catalog.TryValidateOptions(job, options.ToDictionary(o => o.Item1, o => o.Item2), out var valid, out _));
        var spec = job.BuildCommand!(valid, ".")!;
        return $"{spec.FileName} {string.Join(' ', spec.Arguments)}";
    }

    [Fact]
    public void The_daily_feed_runs_the_script_that_publishes()
    {
        Assert.EndsWith("-File tools/publish-daily.ps1 -Days 3", Command());
        Assert.EndsWith("-File tools/publish-daily.ps1 -Days 7 -DryRun", Command(("lookbackDays", "7"), ("dryRun", "true")));
    }

    [Fact]
    public void Salaries_are_published_and_never_beside_the_nightly_update()
    {
        Assert.EndsWith("-File tools/publish-daily.ps1 -Job salaries", Command("import-salaries"));
        Assert.EndsWith("-File tools/publish-daily.ps1 -Job postings", Command("import-salaries", ("source", "postings")));
        Assert.Equal(Catalog.All.Single(j => j.Id == "daily-sec-feed").ConcurrencyGroup, Catalog.All.Single(j => j.Id == "import-salaries").ConcurrencyGroup);
    }

    private sealed class NoPublisher : IDataSetPublisher
    {
        public Task<PublishResult> PublishAsync(string database, string job, Action<string> log, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
