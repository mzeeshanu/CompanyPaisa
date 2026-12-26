using System.Text.RegularExpressions;

namespace CompanyPaisa.Ingestion;

/// <summary>
/// A file jobs create and need again, kept on the server so it isn't lost with a PC (ADR 0003, decision 5): lists they
/// build up, the job-ad history, figures read from annual reports, run reports. Text files and databases
/// are sent as gzip, folders as zip.
/// </summary>
/// <param name="Version">SHA-256 of the bytes as sent, in hex.</param>
public sealed record StoredFile(string Name, string Version, long Size, string Worker, DateTimeOffset At);

/// <summary>A file as it arrived, already signed for and saved.</summary>
/// <param name="Replaces">The version the worker started from; null when it thinks there is none.</param>
public sealed record IncomingFile(string Name, string ContentHash, string Worker, string Path, string? Replaces);

/// <summary>Where the server keeps them.</summary>
public interface IFileStore
{
    IReadOnlyList<StoredFile> List();

    /// <summary>The stored bytes, or null. The caller closes the stream.</summary>
    (StoredFile File, Stream Content)? Open(string name);

    /// <summary>Stores a new version. Sending what is already there does nothing.</summary>
    /// <exception cref="BatchRefusedException">It was made from another version than the stored one, or lost most of its content.</exception>
    StoredFile Put(IncomingFile file);
}

public static partial class FileNames
{
    /// <summary>Lowercase letters, digits, dots and dashes: a name, never a path.</summary>
    public static bool IsValid(string name) => Allowed().IsMatch(name) && !name.Contains("..", StringComparison.Ordinal);

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9.-]{0,98}\z")]
    private static partial Regex Allowed();
}

/// <summary>The server's files as a worker sees them.</summary>
public interface IServerFiles
{
    Task<IReadOnlyList<StoredFile>> ListFilesAsync(CancellationToken ct = default);
    /// <summary>Downloads a file to <paramref name="path"/>, checked, and returns its version.</summary>
    Task<string> DownloadFileAsync(string name, string path, CancellationToken ct = default);
    /// <summary>Sends a new version. Sending the same one again is safe.</summary>
    Task<StoredFile> SendFileAsync(string name, string path, string? replaces, CancellationToken ct = default);
}
