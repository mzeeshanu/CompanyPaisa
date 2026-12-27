using System.ComponentModel.DataAnnotations;

namespace CompanyPaisa.Backups;

/// <summary>appsettings section "Backups". Where they go is the host's choice (Backups:Store for the bucket).</summary>
public sealed class BackupOptions
{
    public const string SectionName = "Backups";

    public bool Enabled { get; set; }
    /// <summary>The day's backup is made from this hour (UTC): after the nightly update, which starts at 04:30.</summary>
    [Range(0, 23)] public int FromUtcHour { get; set; } = 9;
    /// <summary>How often to look whether the day's backup is there. A failed one is tried again then.</summary>
    [Range(1, 1440)] public int CheckEveryMinutes { get; set; } = 60;
    [Range(1, 365)] public int KeepDays { get; set; } = 7;
    [Range(0, 52)] public int KeepWeeks { get; set; } = 4;
    [Range(0, 120)] public int KeepMonths { get; set; } = 6;
    /// <summary>Older than this and the console warns.</summary>
    [Range(1, 60)] public int WarnAfterDays { get; set; } = 2;
}

/// <summary>A SQLite file to back up.</summary>
/// <param name="Name">Its folder in the store.</param>
/// <param name="Path">The file. Skipped while it doesn't exist.</param>
/// <param name="RemoveSecretsSql">Run on the copy before it leaves the server.</param>
/// <param name="ReplacedWhole">Nothing writes to the file itself; a new version takes its place. Linux may then forget it after the copy.</param>
/// <param name="RestoreWhenMissing">A server that starts without the file gets the newest backup (<see cref="DatabaseRestore"/>).</param>
public sealed record BackupSource(string Name, string Path, string? RemoveSecretsSql = null, bool ReplacedWhole = false, bool RestoreWhenMissing = false);

/// <summary>How a source's backups stand.</summary>
/// <param name="Latest">The day of the newest one in the store.</param>
/// <param name="Error">Why the last attempt failed; null after a good one.</param>
public sealed record BackupState(string Name, DateOnly? Latest, int Count, string? Error, DateTimeOffset CheckedUtc);

/// <summary>For the console: every source's state, as of the last check.</summary>
public sealed class BackupStatus
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, BackupState> _states = new(StringComparer.Ordinal);

    public IReadOnlyList<BackupState> States => [.. _states.Values.OrderBy(s => s.Name, StringComparer.Ordinal)];
    public void Set(BackupState state) => _states[state.Name] = state;
}
