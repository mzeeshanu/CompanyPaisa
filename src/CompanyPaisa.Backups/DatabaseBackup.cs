using System.Globalization;
using System.IO.Compression;
using CompanyPaisa.Archive;
using CompanyPaisa.Core.Services;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Backups;

/// <summary>
/// One backup a day per file, at "{name}/{yyyy-MM-dd}.db.gz". Each is proven when it is made: read back from the store,
/// unpacked and opened, with the same number of rows in every table. Older ones only go once the new one is good.
/// </summary>
public sealed class DatabaseBackup(IDeletableBlobStore store, IEnumerable<BackupSource> sources, IOptions<BackupOptions> options,
    BackupStatus status, TimeProvider clock, ILogger<DatabaseBackup> logger)
{
    private const string Extension = ".db.gz";
    private readonly BackupOptions _o = options.Value;

    /// <summary>Makes the backups that are due. A failing source is reported and doesn't stop the others.</summary>
    public async Task RunAsync(CancellationToken ct = default)
    {
        var made = false;
        foreach (var source in sources.Where(s => File.Exists(s.Path)))
        {
            IReadOnlyList<DateOnly> days = [];
            string? error = null;
            try
            {
                days = Days(store, source);
                var now = clock.GetUtcNow();
                var today = DateOnly.FromDateTime(now.UtcDateTime);
                if (!days.Contains(today) && (now.Hour >= _o.FromUtcHour || days.Count == 0))
                {
                    made = true;
                    await BackUpAsync(source, PathOf(source, today), ct);
                    days = await CleanUpAsync(source, [.. days, today], ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Backup of {Source} failed", source.Name);
                error = ex.Message;
            }
            status.Set(new BackupState(source.Name, days.Count > 0 ? days.Max() : LastKnown(source), days.Count, error, clock.GetUtcNow()));
        }
        // The packed copies were in memory. .NET would keep that space, and the host bills for it (CP-176). Once a day.
        if (made) GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }

    private DateOnly? LastKnown(BackupSource source) => status.States.FirstOrDefault(s => s.Name == source.Name)?.Latest;

    private async Task BackUpAsync(BackupSource source, string path, CancellationToken ct)
    {
        var folder = Directory.CreateTempSubdirectory("backup");
        try
        {
            var copy = Path.Combine(folder.FullName, "copy.db");
            Copy(source, copy);
            if (source.ReplacedWhole) FileCache.Release(source.Path);
            var rows = Rows(copy);

            using var packed = new MemoryStream();
            await using (var zip = new GZipStream(packed, CompressionLevel.Optimal, leaveOpen: true))
            await using (var file = File.OpenRead(copy)) await file.CopyToAsync(zip, ct);
            if (!await store.TryAddAsync(path, packed.GetBuffer().AsMemory(0, (int)packed.Length), ct))
                return;   // another copy of the server just made it, during a deploy; that one checks it

            try { await ProveAsync(path, Path.Combine(folder.FullName, "restored.db"), rows, ct); }
            catch (Exception ex) when (ex is InvalidDataException or SqliteException)
            {
                await store.DeleteAsync(path, ct);   // or it would count as today's, and be trusted one day
                throw new InvalidDataException($"The backup didn't read back right, so it was removed: {ex.Message}", ex);
            }
            logger.LogInformation("Backed up {Source}: {Tables} tables, {Rows} rows, {Kilobytes} KB", source.Name, rows.Count, rows.Values.Sum(), packed.Length / 1024);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>SQLite's own copy: whole and consistent, also while the file is being written to.</summary>
    private static void Copy(BackupSource source, string path)
    {
        using var from = Open(source.Path, SqliteOpenMode.ReadOnly);
        using var to = Open(path, SqliteOpenMode.ReadWriteCreate);
        from.BackupDatabase(to);
        using var cmd = to.CreateCommand();
        // VACUUM rewrites the file, so what was removed isn't still in its empty pages.
        cmd.CommandText = "PRAGMA journal_mode = DELETE;" + (source.RemoveSecretsSql is { } sql ? $"{sql}; VACUUM;" : "");
        cmd.ExecuteNonQuery();
    }

    private async Task ProveAsync(string path, string restored, IReadOnlyDictionary<string, long> expected, CancellationToken ct)
    {
        await UnpackAsync(store, path, restored, ct);
        var actual = Rows(restored);
        if (actual.Count != expected.Count || expected.FirstOrDefault(t => actual.GetValueOrDefault(t.Key, -1) != t.Value) is { Key: not null } wrong)
            throw new InvalidDataException("its tables have other row counts");
    }

    internal static async Task UnpackAsync(IBlobStore store, string path, string target, CancellationToken ct)
    {
        var bytes = await store.ReadAsync(path, ct) ?? throw new InvalidDataException("it isn't in the store");
        await using var zip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
        await using var file = File.Create(target);
        await zip.CopyToAsync(file, ct);
    }

    /// <summary>The rows in every table, once SQLite has found the file whole.</summary>
    internal static Dictionary<string, long> Rows(string path)
    {
        using var db = Open(path, SqliteOpenMode.ReadOnly);
        if (Values(db, "PRAGMA quick_check(1)") is not ["ok"]) throw new InvalidDataException("the file is damaged");
        return Values(db, "SELECT name FROM sqlite_master WHERE type = 'table'")
            .ToDictionary(t => t, t => long.Parse(Values(db, $"SELECT count(*) FROM \"{t}\"")[0], CultureInfo.InvariantCulture));
    }

    private static List<string> Values(SqliteConnection db, string sql)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        using var r = cmd.ExecuteReader();
        var values = new List<string>();
        while (r.Read()) values.Add(r.GetString(0));
        return values;
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
        db.Open();
        return db;
    }

    private async Task<IReadOnlyList<DateOnly>> CleanUpAsync(BackupSource source, IReadOnlyList<DateOnly> days, CancellationToken ct)
    {
        var keep = BackupRetention.Keep(days, _o);
        foreach (var old in days.Where(d => !keep.Contains(d))) await store.DeleteAsync(PathOf(source, old), ct);
        return [.. keep];
    }

    /// <summary>The days there is a backup of. Anything else in the folder isn't ours to count or delete.</summary>
    internal static List<DateOnly> Days(IBlobStore store, BackupSource source) => store.List(source.Name + "/")
        .Where(p => p.EndsWith(Extension, StringComparison.Ordinal))
        .Select(p => DateOnly.TryParseExact(p[(source.Name.Length + 1)..^Extension.Length], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : (DateOnly?)null)
        .OfType<DateOnly>().ToList();

    internal static string PathOf(BackupSource source, DateOnly day) => $"{source.Name}/{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{Extension}";
}
