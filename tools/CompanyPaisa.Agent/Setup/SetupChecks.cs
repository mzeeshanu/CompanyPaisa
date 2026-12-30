using CompanyPaisa.Ingestion;
using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent.Setup;

public interface ISetupChecks
{
    /// <exception cref="SetupException">Something setup must not go on with.</exception>
    Task RunAsync(AgentOptions options, Action<string> say, CancellationToken ct);
}

/// <summary>Tries the answers before anything is installed: the folder, its disk, and the server with this PC's key.</summary>
/// <param name="freeBytes">The free space of the disk a folder is on; null when it can't be told.</param>
/// <param name="synced">Folders that are uploaded elsewhere, such as OneDrive's.</param>
public sealed class SetupChecks(HttpMessageHandler? handler = null, Func<string, long?>? freeBytes = null, IReadOnlyList<string>? synced = null) : ISetupChecks
{
    private const long Gigabyte = 1L << 30;
    /// <summary>The published data and a job's working copies need this much at once.</summary>
    public const long LeastFree = 5 * Gigabyte;
    /// <summary>What the monthly refresh keeps from the SEC and the other sources (24 GB in December 2026), with room to grow.</summary>
    public const long GoodFree = 40 * Gigabyte;

    public async Task RunAsync(AgentOptions options, Action<string> say, CancellationToken ct)
    {
        Folder(options.DataFolder, say);
        await ServerAsync(options, say, ct);
    }

    private void Folder(string folder, Action<string> say)
    {
        if (!Path.IsPathFullyQualified(folder)) throw new SetupException($"The data folder must be a full path, such as D:\\CompanyPaisa. This isn't one: {folder}");
        var full = Path.GetFullPath(folder);
        // A service can't see the drives a person has connected, and a synced folder uploads every download.
        if (full.StartsWith(@"\\", StringComparison.Ordinal)) throw new SetupException("The data folder must be on a disk of this PC, not on the network.");
        foreach (var root in synced ?? SyncedFolders())
            if (IsInside(full, root)) throw new SetupException($"The data folder is inside OneDrive ({root}), which would upload every download. Choose another one.");

        var free = (freeBytes ?? FreeBytes)(full);
        if (free < LeastFree) throw new SetupException($"The disk has {free / (double)Gigabyte:0.#} GB free; the worker needs at least {LeastFree / Gigabyte} GB.");
        if (free < GoodFree) say($"Note: the disk has {free / Gigabyte} GB free. The monthly refresh keeps about 24 GB of downloads.");

        var existed = Directory.Exists(full);
        try
        {
            Directory.CreateDirectory(full);
            var probe = Path.Combine(full, $"{Guid.NewGuid():N}.probe");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            if (!existed) Directory.Delete(full);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { throw new SetupException($"The data folder can't be used: {ex.Message}", ex); }
        say($"Data folder: {full}{(free is { } f ? $" ({f / Gigabyte:N0} GB free)" : "")}.");
    }

    private async Task ServerAsync(AgentOptions options, Action<string> say, CancellationToken ct)
    {
        using var http = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false }, disposeHandler: handler is null)
        {
            BaseAddress = new Uri(options.ControlPlaneUrl), Timeout = TimeSpan.FromSeconds(30)
        };
        try
        {
            var revision = await new HttpIngestionApi(http, options.Credentials()).CurrentRevisionAsync(ct);
            say($"{options.ControlPlaneUrl} accepts this PC as \"{options.AgentId}\". The published data is at revision {revision}.");
        }
        catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            throw new SetupException("The server refuses this PC. Get a new connection code in the ops console, and check that this PC's clock is right.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or BatchRefusedException or IOException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new SetupException($"The server at {options.ControlPlaneUrl} can't be used: {(ex is OperationCanceledException ? "no answer in 30 seconds" : ex.Message)}", ex);
        }
    }

    private static bool IsInside(string folder, string root) =>
        (Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar).StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<string> SyncedFolders() =>
        [.. new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" }.Select(Environment.GetEnvironmentVariable).OfType<string>().Where(f => f.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];

    private static long? FreeBytes(string folder)
    {
        try { return new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace; }
        catch (DriveNotFoundException) { throw new SetupException($"There is no disk {Path.GetPathRoot(folder)} on this PC."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }
}
