using CompanyPaisa.Data;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>
/// The last step of every change to the published data, whatever prepared it: the site's own checks on the prepared copy, the
/// current file kept as an earlier revision, then one move.
/// </summary>
public sealed class Publication(IOptions<IngestionOptions> options, PublishedDatabase database, IEnumerable<IPublishedDataReader> readers)
{
    private readonly IReadOnlyList<IPublishedDataReader> _readers = [.. readers];

    /// <summary>To be called before taking the file: see <see cref="IPublishedDataReader.EnsureLoaded"/>.</summary>
    internal Task LoadReadersAsync(CancellationToken ct) => _readers.Count == 0 ? Task.CompletedTask
        : Task.Run(() => { foreach (var reader in _readers) reader.EnsureLoaded(); }, ct);

    /// <summary>Makes the prepared copy the published data. Only with the file held (<see cref="PublishedDatabase.Alone{T}"/>).</summary>
    /// <param name="current">The revision it replaces.</param>
    /// <param name="source">What the copy comes from, for the message when it is refused.</param>
    internal void Publish(string current, string source)
    {
        var show = Check(source);
        Keep(current);
        File.Move(database.Staging, database.FilePath, overwrite: true);
        foreach (var swap in show) swap();
    }

    /// <summary>
    /// The site must be able to load the result: the rules it applies when it starts. What was loaded for that is what the
    /// site shows next, so an update is read once.
    /// </summary>
    private List<Action> Check(string source)
    {
        try
        {
            var data = database.CheckStaging(source);
            return _readers.Select(r => r.Prepare(data)).ToList();
        }
        catch (Exception ex) when (ex is DataLoadException or FormatException or InvalidCastException or ArgumentException or OverflowException or System.Text.Json.JsonException)
        {
            throw new BatchRefusedException(RefusalCode.ChecksFailed, ex.Message, ex);
        }
    }

    private void Keep(string revision)
    {
        if (options.Value.RevisionsKept == 0) return;
        Directory.CreateDirectory(database.Revisions);
        // Under another name until it is whole: a crash half way must not leave something that looks like a way back.
        var kept = database.KeptFile(revision);
        File.Copy(database.FilePath, kept + PublishedDatabase.Unfinished, overwrite: true);
        File.Move(kept + PublishedDatabase.Unfinished, kept, overwrite: true);
        foreach (var old in database.KeptFiles().Skip(options.Value.RevisionsKept)) File.Delete(old);
    }
}
