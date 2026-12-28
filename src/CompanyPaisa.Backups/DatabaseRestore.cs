using CompanyPaisa.Archive;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CompanyPaisa.Backups;

/// <summary>
/// For a server that starts with an empty disk, new or after losing its volume: puts back the newest backup of each source
/// that asks for it. A file that is there is never touched.
/// </summary>
public sealed class DatabaseRestore(IDeletableBlobStore store, IEnumerable<BackupSource> sources, ILogger<DatabaseRestore> logger)
{
    /// <summary>
    /// Fails when the store can't be read or every backup is damaged: starting without the file would look like a fresh
    /// server, and its backups would push out the good ones. The host then tries again.
    /// </summary>
    public async Task RunAsync(CancellationToken ct = default)
    {
        foreach (var source in sources.Where(s => s.RestoreWhenMissing && s.Path.Length > 0 && !File.Exists(s.Path)))
        {
            var days = DatabaseBackup.Days(store, source).OrderDescending().ToList();
            if (days.Count == 0) { logger.LogInformation("{Source} isn't there and has no backup: starting without it", source.Name); continue; }
            var restored = false;
            foreach (var day in days)
            {
                if (restored = await TryRestoreAsync(source, day, ct)) break;
            }
            if (!restored) throw new InvalidDataException($"{source.Name} isn't there and none of its {days.Count} backups can be opened.");
        }
    }

    private async Task<bool> TryRestoreAsync(BackupSource source, DateOnly day, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(source.Path)!);
        var staging = source.Path + ".restoring";
        try
        {
            await DatabaseBackup.UnpackAsync(store, DatabaseBackup.PathOf(source, day), staging, ct);
            var rows = DatabaseBackup.Rows(staging);
            if (rows.Count == 0) throw new InvalidDataException("it holds no tables");   // to SQLite an empty file is a good one
            File.Move(staging, source.Path);
            logger.LogWarning("{Source} wasn't there: restored from the backup of {Day} ({Tables} tables, {Rows} rows)", source.Name, day, rows.Count, rows.Values.Sum());
            return true;
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException or SqliteException)
        {
            logger.LogError(ex, "The backup of {Source} of {Day} can't be opened; trying the one before it", source.Name, day);
            return false;
        }
        finally { File.Delete(staging); }
    }
}

public static class RestoreAtStart
{
    /// <summary>Before anything opens the files. Does nothing when backups are off.</summary>
    public static Task RestoreMissingDatabasesAsync(this IServiceProvider services, CancellationToken ct = default) =>
        services.GetService<DatabaseRestore>()?.RunAsync(ct) ?? Task.CompletedTask;
}
