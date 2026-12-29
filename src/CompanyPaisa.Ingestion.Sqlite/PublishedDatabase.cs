using System.Security.Cryptography;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Services;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Ingestion.Sqlite;

/// <summary>
/// The file the published data set lives in (Ingestion:DatabasePath): created from the seed on first use, and touched by
/// one thing at a time.
/// </summary>
public sealed class PublishedDatabase(IOptions<IngestionOptions> options, IFilePathResolver paths, IClock clock, ILogger<PublishedDatabase> logger) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _ready;
    private bool _checked;   // a whole data set was read, to check it

    public string FilePath { get; } = paths.Resolve(options.Value.DatabasePath);

    /// <summary>Where the next version is prepared, before it takes the file's place in one move.</summary>
    internal string Staging => FilePath + ".incoming";

    /// <summary>The folder of earlier versions.</summary>
    internal string Revisions => FilePath + ".revisions";

    /// <summary>Ends the name of a revision that is still being written.</summary>
    internal const string Unfinished = ".incoming";

    internal string KeptFile(string revision) => Path.Combine(Revisions, revision + ".db");

    /// <summary>The kept revisions, newest first.</summary>
    internal IReadOnlyList<string> KeptFiles()
    {
        return Directory.Exists(Revisions) ? [.. Directory.GetFiles(Revisions, "*.db").OrderByDescending(Number)] : [];

        static int Number(string path) => int.TryParse(Path.GetFileName(path).Split('-')[0], out var n) ? n : -1;
    }

    /// <summary>Runs the work off the request's thread, with nothing else touching the file.</summary>
    internal async Task<T> Alone<T>(Func<T> work, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        // Once started it finishes: a dropped connection must not decide how far a batch got.
        try { return await Task.Run(() => { EnsureReady(); return work(); }, CancellationToken.None); }
        finally { Leave(); }
    }

    /// <summary>The published rows as the file has them now.</summary>
    internal CompanyData Read(DateTimeOffset loadedAt)
    {
        _gate.Wait();
        try
        {
            EnsureReady();
            return SqliteDataStore.Read(FilePath, loadedAt);
        }
        finally { Leave(); }
    }

    /// <summary>Loads the prepared version with the rules the site applies when it starts.</summary>
    internal CompanyData CheckStaging(string source)
    {
        _checked = true;
        return DataRules.Check(SqliteDataStore.Read(Staging, clock.UtcNow), source);
    }

    /// <summary>
    /// Checking loads a second copy of the whole data set. .NET would keep that space until the next restart, and the host
    /// bills for it (CP-176). Everything pauses for a moment, at most once per update. Linux keeps the files that were read
    /// and copied in the same way; the site reads them once, so they don't need to stay.
    /// </summary>
    private void Leave()
    {
        try
        {
            if (_checked)
            {
                _checked = false;
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
                foreach (var old in KeptFiles()) FileCache.Release(old);
            }
            FileCache.Release(FilePath);
        }
        finally { _gate.Release(); }
    }

    private void EnsureReady()
    {
        if (_ready) return;
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        foreach (var left in Directory.GetFiles(Path.GetDirectoryName(FilePath)!, Path.GetFileName(FilePath) + ".*.snapshot")) File.Delete(left);
        if (Directory.Exists(Revisions)) foreach (var left in Directory.GetFiles(Revisions, "*" + Unfinished)) File.Delete(left);
        if (File.Exists(FilePath) && IsPrepared()) { _ready = true; return; }
        // New, or from an older version of the site: prepared on a copy, like everything else.
        var source = File.Exists(FilePath) ? FilePath : paths.Resolve(options.Value.SeedPath);
        // Not an empty site instead: its backups would push out the good ones.
        if (!File.Exists(source))
            throw new FileNotFoundException($"There is no published database: '{FilePath}' is missing, no backup was put back, and there is none to start from at '{source}' (Ingestion:SeedPath). " +
                "On the server, check that the volume is attached and Backups is on. On a PC, tools/data.ps1 get downloads it.", FilePath);
        try
        {
            File.Copy(source, Staging, overwrite: true);
            string hash;
            using (var bytes = File.OpenRead(Staging)) hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            SqliteDataStore.Upgrade(Staging);
            using (var db = Sql.Open(Staging)) DataSetState.Prepare(db, $"0-{hash[..8]}");
            CheckStaging(source);
            File.Move(Staging, FilePath, overwrite: true);
        }
        finally
        {
            File.Delete(Staging);
        }
        if (source != FilePath) logger.LogInformation("Ingestion database created at {Path} from {Seed}", FilePath, source);
        _ready = true;
    }

    private bool IsPrepared()
    {
        using var db = Sql.Open(FilePath, readOnly: true);
        return Sql.Number(db, "PRAGMA user_version") == SqliteDataStore.SchemaVersion && DataSetState.Revision(db) is not null;
    }

    public void Dispose() => _gate.Dispose();
}
