using System.Diagnostics;
using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent;

/// <summary>
/// Brings the ingestion API's database level with the one the live site uses: the copy on main (ADR 0003, stage B). Every
/// update ends up on main, whichever job or person made it, so one job covers them all and a missed day catches up by itself.
/// It also gives the server the files that are on this PC only, so losing it doesn't lose them (CP-179).
/// </summary>
public sealed class SendDataJob(IDataSetPublisher publisher, IWorkerFiles files)
{
    public const string JobId = "send-data";
    private const string Database = "data/companypaisa.db";

    public async Task<string> RunAsync(string repoRoot, Action<string> log, CancellationToken ct)
    {
        var folder = Directory.CreateTempSubdirectory("companypaisa-main-").FullName;
        try
        {
            // Read from git, not from the working folder: that one may hold unpublished work.
            await GitAsync(repoRoot, null, ct, "fetch", "--quiet", "origin", "main");
            var commit = await GitAsync(repoRoot, null, ct, "log", "-1", "--format=%h of %cs", "origin/main", "--", Database);
            log($"The live site's database: commit {commit}.");
            var copy = Path.Combine(folder, "main.db");
            await GitAsync(repoRoot, copy, ct, "cat-file", "blob", $"origin/main:{Database}");
            var result = await publisher.PublishAsync(copy, JobId, log, ct);
            var summary = result.Changes == 0
                ? $"Already the same (revision {result.Revision})."
                : $"Sent {result.Changes:N0} changes; both databases are the same (revision {result.Revision}).";
            // They are made here, so this PC's are right. Said first, or a file's problem would hide that the data is fine.
            log(summary);
            await files.SaveAsync(JobFiles.OnlyHere(repoRoot), log, thisPcIsRight: true, ct);
            return summary;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Runs git; its output goes to a file as bytes when one is named, and is returned otherwise.</summary>
    private static async Task<string> GitAsync(string repoRoot, string? toFile, CancellationToken ct, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = repoRoot, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var git = Process.Start(start) ?? throw new InvalidOperationException("git didn't start.");
        try
        {
            var errors = git.StandardError.ReadToEndAsync(ct);
            var text = "";
            if (toFile is null) text = await git.StandardOutput.ReadToEndAsync(ct);
            else
                await using (var file = File.Create(toFile)) await git.StandardOutput.BaseStream.CopyToAsync(file, ct);
            await git.WaitForExitAsync(ct);
            return git.ExitCode == 0 ? text.Trim() : throw new InvalidOperationException($"git {arguments[0]} failed: {(await errors).Trim()}");
        }
        catch (OperationCanceledException)
        {
            if (!git.HasExited) git.Kill(entireProcessTree: true);
            throw;
        }
    }
}
