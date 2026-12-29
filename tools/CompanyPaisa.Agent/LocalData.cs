using System.Security.Cryptography;
using System.Text.Json;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent;

/// <summary>
/// The published data in a checkout of the repository, for work done by hand (CP-20): corrections, reviews, a market that has no
/// job. <c>tools/data.ps1</c> runs it. Get the data, change it, publish it: with the strict checks and the turn every job has.
/// </summary>
/// <param name="publishes">False while this PC's jobs still go through git: send-data would undo what is published here.</param>
public sealed class LocalData(IPublishedData published, IWorkerFiles files, IJobTurns turns, bool publishes, RunProgram? run = null)
{
    public const string JobId = "by-hand";
    private static readonly JobCommandSpec Check = new("dotnet", ["run", "--project", "tools/CompanyPaisa.Importer", "-c", "Release", "--", "--validate", "--strict"]);
    private readonly RunProgram _run = run ?? ChildProcess.RunAsync;

    /// <summary>What was downloaded, kept beside the database.</summary>
    private sealed record Origin(string Revision, string Content);

    private static string Database(string folder) => Path.Combine(folder, "data", "companypaisa.db");
    private static string OriginFile(string folder) => Database(folder) + ".origin";

    /// <param name="overwrite">Replace a database that holds changes, or whose origin isn't known.</param>
    /// <param name="withFiles">Also the lists, the annual reports' figures and the job-ad history; replaces the ones in the folder.</param>
    public async Task<string> GetAsync(string folder, bool overwrite, bool withFiles, Action<string> log, CancellationToken ct)
    {
        var database = Database(folder);
        if (!overwrite && File.Exists(database) && Read(folder)?.Content != Hash(database))
            throw new InvalidOperationException($"{database} may hold changes that aren't published. Publish them, or use -Overwrite to lose them.");
        if (withFiles) await files.FetchAsync(Files(folder), log, ct);
        Directory.CreateDirectory(Path.GetDirectoryName(database)!);
        // Gone first: if this stops half way, the old origin must not vouch for the new file.
        File.Delete(OriginFile(folder));
        var revision = await published.DownloadAsync(database, log, ct);
        await File.WriteAllTextAsync(OriginFile(folder), JsonSerializer.Serialize(new Origin(revision, Hash(database))), ct);
        return $"{database} is revision {revision}.";
    }

    /// <exception cref="BatchRefusedException">The data moved on since it was downloaded, or the server refused the changes.</exception>
    public async Task<string> PublishAsync(string folder, bool withFiles, Action<string> log, CancellationToken ct)
    {
        if (!publishes) throw new InvalidOperationException("This PC's jobs still publish through git, and send-data would undo this at night. Commit the database instead.");
        var database = Database(folder);
        var origin = Read(folder) ?? throw new InvalidOperationException($"It isn't known which revision {database} was made from. Get the data first, then change it.");
        return await turns.RunAsync(WorkerJobs.OneAtATime, JobId, null, async mine =>
        {
            if (await _run(Check, folder, log, mine) != 0) throw new InvalidOperationException("The strict checks found errors. Nothing was published.");
            var result = await published.PublishAsync(database, origin.Revision, JobId, log, mine);
            await File.WriteAllTextAsync(OriginFile(folder), JsonSerializer.Serialize(new Origin(result.Revision, Hash(database))), CancellationToken.None);
            if (withFiles) await files.SaveAsync(Files(folder), log, ct: mine);
            return result.Changes == 0 ? $"No figures changed (revision {result.Revision})." : $"Published {result.Changes:N0} changes (revision {result.Revision}).";
        }, log, ct);
    }

    /// <summary>The command line: <c>data get|publish --folder X [--overwrite] [--files]</c>. Returns the exit code.</summary>
    public async Task<int> RunAsync(IReadOnlyList<string> args, Action<string> log, CancellationToken ct)
    {
        var at = args.ToList().IndexOf("--folder");
        var folder = at >= 0 && at + 1 < args.Count ? Path.GetFullPath(args[at + 1]) : null;
        if (folder is null || !File.Exists(Path.Combine(folder, "CompanyPaisa.slnx")) || args[0] is not ("get" or "publish"))
        {
            log("Usage: data get|publish --folder <a checkout of the repository> [--overwrite] [--files]");
            return 2;
        }
        try
        {
            log(args[0] == "get"
                ? await GetAsync(folder, args.Contains("--overwrite"), args.Contains("--files"), log, ct)
                : await PublishAsync(folder, args.Contains("--files"), log, ct));
            return 0;
        }
        catch (Exception ex) when (ex is InvalidOperationException or BatchRefusedException or HttpRequestException or IOException or InvalidDataException)
        {
            log($"FAILED: {ex.Message}");
            return 1;
        }
    }

    private static IReadOnlyList<WorkerFile> Files(string folder) =>
        [.. JobFiles.OnlyHere(folder), .. JobFiles.Lists(folder, Path.Combine(folder, "data")), .. JobFiles.Reports(folder)];

    private static Origin? Read(string folder)
    {
        try { return JsonSerializer.Deserialize<Origin>(File.ReadAllText(OriginFile(folder))); }
        catch (Exception ex) when (ex is IOException or JsonException) { return null; }
    }

    private static string Hash(string path)
    {
        using var bytes = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }
}
