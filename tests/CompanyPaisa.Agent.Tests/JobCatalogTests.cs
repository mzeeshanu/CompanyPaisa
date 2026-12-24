namespace CompanyPaisa.Agent.Tests;

public class JobCatalogTests
{
    private static string Command(params (string, string)[] options)
    {
        var catalog = new JobCatalog();
        Assert.True(catalog.TryGet("daily-sec-feed", out var job));
        Assert.True(catalog.TryValidateOptions(job, options.ToDictionary(o => o.Item1, o => o.Item2), out var valid, out _));
        var spec = job.BuildCommand(valid, ".")!;
        return $"{spec.FileName} {string.Join(' ', spec.Arguments)}";
    }

    [Fact]
    public void The_daily_feed_runs_the_script_that_publishes()
    {
        Assert.EndsWith("-File tools/publish-daily.ps1 -Days 3", Command());
        Assert.EndsWith("-File tools/publish-daily.ps1 -Days 7 -DryRun", Command(("lookbackDays", "7"), ("dryRun", "true")));
    }
}
