using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CompanyPaisa.Ingestion;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Ingestion.Client;

/// <summary>A file on this PC that the server keeps as well.</summary>
/// <param name="Path">The file or, for <paramref name="IsFolder"/>, the folder whose files are kept together as one.</param>
/// <param name="CantBeRemade">It holds what can't be found again, such as ads that have closed: this PC's copy is never thrown away.</param>
public sealed record WorkerFile(string Name, string Path, bool IsFolder = false, bool CantBeRemade = false);

public interface IWorkerFiles
{
    /// <summary>
    /// Before a job: makes this PC's files the server's. Kept are what a finished job couldn't send, and files that
    /// <see cref="WorkerFile.CantBeRemade"/>; if the server's changed too, this PC's copy is set aside.
    /// </summary>
    Task FetchAsync(IReadOnlyList<WorkerFile> files, Action<string> log, CancellationToken ct = default);

    /// <summary>After a job: sends the files that changed. One that can't be sent doesn't stop the others.</summary>
    /// <param name="thisPcIsRight">Send this PC's version whatever the server has, for a PC the files are made on.</param>
    /// <exception cref="InvalidOperationException">Some weren't sent; they are tried again after the next job.</exception>
    Task SaveAsync(IReadOnlyList<WorkerFile> files, Action<string> log, bool thisPcIsRight = false, CancellationToken ct = default);
}

/// <summary>
/// Keeps files the same here and on the server. A small list (files.json) says which version each one here is and what it
/// held then, so a change on either side is seen without downloading anything. Without the list everything is just compared again.
/// </summary>
public sealed class WorkerFiles(IServerFiles server, PublisherSettings settings) : IWorkerFiles
{
    /// <param name="Content">What the file held as that version.</param>
    /// <param name="Unsent">What a finished job left in it, still to be sent.</param>
    private sealed record Known(string? Version, string? Content, string? Unsent);

    private string ListPath => Path.Combine(settings.Folder, "files.json");

    public async Task FetchAsync(IReadOnlyList<WorkerFile> files, Action<string> log, CancellationToken ct = default)
    {
        var stored = await ListAsync(log, ct);
        var known = Load();
        foreach (var file in files)
        {
            if (!stored.TryGetValue(file.Name, out var theirs)) continue;   // the first to have it sends it
            var mine = known.GetValueOrDefault(Key(file));
            var content = Content(file);
            if (content is not null && mine?.Version == theirs.Version && (content == mine.Content || content == mine.Unsent || file.CantBeRemade)) continue;

            using var work = new WorkFolder(settings.Folder);
            var packed = Path.Combine(work.Path, "packed");
            var version = await Retry.RunAsync(() => server.DownloadFileAsync(file.Name, packed, ct), settings.Waits, log, ct);
            var fresh = file with { Path = Path.Combine(work.Path, "fresh") };
            Unpack(fresh, packed);
            var theirContent = Content(fresh);
            if (content != theirContent)
            {
                if (content is not null && content != mine?.Content && (file.CantBeRemade || content == mine?.Unsent)) SetAside(file, log);
                Replace(file, fresh.Path);
                log($"{file.Name}: got the version {theirs.Worker} stored on {theirs.At:yyyy-MM-dd HH:mm} UTC.");
            }
            known[Key(file)] = new Known(version, theirContent, null);
            Save(known);
        }
    }

    public async Task SaveAsync(IReadOnlyList<WorkerFile> files, Action<string> log, bool thisPcIsRight = false, CancellationToken ct = default)
    {
        var known = Load();
        // Noted before anything is sent: if the server can't be reached now, the next job still knows this is finished work.
        var here = files.Select(f => (File: f, Content: Content(f))).Where(f => f.Content is not null).ToList();
        foreach (var (file, content) in here)
            known[Key(file)] = (known.GetValueOrDefault(Key(file)) ?? new Known(null, null, null)) with { Unsent = content };
        Save(known);

        var stored = await ListAsync(log, ct);
        var failed = new List<string>();
        foreach (var (file, content) in here)
        {
            var mine = known[Key(file)];
            var theirs = stored.GetValueOrDefault(file.Name);
            if (theirs is null || theirs.Version != mine.Version || content != mine.Content)
            {
                try
                {
                    using var work = new WorkFolder(settings.Folder);
                    var packed = Path.Combine(work.Path, "packed");
                    // Compared again from the copy that is sent: another program may have changed the file meanwhile.
                    var sending = Pack(file, packed);
                    var replaces = theirs is null ? null : thisPcIsRight ? theirs.Version : mine.Version ?? "none";
                    var now = await Retry.RunAsync(() => server.SendFileAsync(file.Name, packed, replaces, ct), settings.Waits, log, ct);
                    mine = new Known(now.Version, sending, null);
                    log($"{file.Name}: stored on the server ({now.Size / 1024.0:N0} KB).");
                }
                catch (Exception ex) when (ex is BatchRefusedException or HttpRequestException or IOException or SqliteException || ex is OperationCanceledException && !ct.IsCancellationRequested)
                {
                    log($"{file.Name}: not stored. {ex.Message}");
                    failed.Add(file.Name);
                    continue;
                }
            }
            known[Key(file)] = mine with { Unsent = null };
            Save(known);
        }
        if (failed.Count > 0) throw new InvalidOperationException($"Not stored on the server: {string.Join(", ", failed)}. They are still on this PC and are tried again after the next job.");
    }

    private async Task<Dictionary<string, StoredFile>> ListAsync(Action<string> log, CancellationToken ct) =>
        (await Retry.RunAsync(() => server.ListFilesAsync(ct), settings.Waits, log, ct)).ToDictionary(f => f.Name, StringComparer.Ordinal);

    /// <summary>By place as well: another folder on this PC has its own copy.</summary>
    private static string Key(WorkerFile file) => $"{file.Name} {Path.GetFullPath(file.Path)}";

    private Dictionary<string, Known> Load()
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, Known>>(File.ReadAllText(ListPath)) ?? []; }
        catch (Exception ex) when (ex is IOException or JsonException) { return []; }
    }

    private void Save(Dictionary<string, Known> known)
    {
        Directory.CreateDirectory(settings.Folder);
        File.WriteAllText(ListPath + ".new", JsonSerializer.Serialize(known));
        File.Move(ListPath + ".new", ListPath, overwrite: true);
    }

    /// <summary>A hash of what the file or folder holds; null when there is nothing.</summary>
    private static string? Content(WorkerFile file)
    {
        if (!file.IsFolder)
        {
            if (!File.Exists(file.Path)) return null;
            using var bytes = OpenWhole(file.Path);
            return Convert.ToHexStringLower(SHA256.HashData(bytes.Stream));
        }
        var parts = Parts(file.Path);
        return parts.Count == 0 ? null : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            string.Join('\n', parts.Select(p => $"{Path.GetFileName(p)} {Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)))}")))));
    }

    /// <summary>Packs what is there and returns its <see cref="Content"/>.</summary>
    private static string Pack(WorkerFile file, string packed)
    {
        using (var target = File.Create(packed))
        {
            if (!file.IsFolder)
            {
                using var bytes = OpenWhole(file.Path);
                using (var zip = new GZipStream(target, CompressionLevel.Optimal, leaveOpen: true)) bytes.Stream.CopyTo(zip);
                bytes.Stream.Position = 0;
                return Convert.ToHexStringLower(SHA256.HashData(bytes.Stream));
            }
            using var archive = new ZipArchive(target, ZipArchiveMode.Create);
            foreach (var part in Parts(file.Path))
            {
                var entry = archive.CreateEntry(Path.GetFileName(part), CompressionLevel.Optimal);
                entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);   // the same files always make the same bytes
                using var to = entry.Open();
                using var from = File.OpenRead(part);
                from.CopyTo(to);
            }
        }
        return Content(file)!;
    }

    private static void Unpack(WorkerFile file, string packed)
    {
        if (!file.IsFolder)
        {
            using var zip = new GZipStream(File.OpenRead(packed), CompressionMode.Decompress);
            using var target = File.Create(file.Path);
            zip.CopyTo(target);
            return;
        }
        Directory.CreateDirectory(file.Path);
        using var archive = ZipFile.OpenRead(packed);
        foreach (var entry in archive.Entries)
        {
            // Only plain names: an entry must not be able to write anywhere else.
            if (entry.Name.Length == 0 || entry.FullName != Path.GetFileName(entry.FullName) || entry.FullName.Contains('\\') || entry.FullName.Contains(':'))
                throw new InvalidDataException($"{file.Name} holds \"{entry.FullName}\", which isn't a plain file name.");
            entry.ExtractToFile(Path.Combine(file.Path, entry.Name));
        }
    }

    private static List<string> Parts(string folder) =>
        Directory.Exists(folder) ? [.. Directory.EnumerateFiles(folder).OrderBy(p => Path.GetFileName(p), StringComparer.Ordinal)] : [];

    private static void Replace(WorkerFile file, string fresh)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file.Path))!);
        if (!file.IsFolder) { File.Move(fresh, file.Path, overwrite: true); return; }
        // File by file: the folder may be on another drive, or a link to one.
        Directory.CreateDirectory(file.Path);
        var names = Parts(fresh).Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var part in Parts(fresh)) File.Move(part, Path.Combine(file.Path, Path.GetFileName(part)), overwrite: true);
        foreach (var old in Parts(file.Path).Where(p => !names.Contains(Path.GetFileName(p)))) File.Delete(old);
    }

    private void SetAside(WorkerFile file, Action<string> log)
    {
        var folder = Path.Combine(settings.Folder, "set-aside");
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{file.Name}{(file.IsFolder ? ".zip" : ".gz")}");
        Pack(file, target);
        log($"{file.Name}: changed both here and on the server. The server's is used; this PC's is kept as {target}.");
    }

    /// <summary>Opens a file for reading; a SQLite database only between two changes, never half way through one.</summary>
    private static Opened OpenWhole(string path)
    {
        SqliteConnection? db = null;
        try
        {
            if (Path.GetExtension(path) == ".db")
            {
                db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
                db.Open();
                using var hold = db.CreateCommand();
                hold.CommandText = "BEGIN IMMEDIATE";   // others can read, not write; the file itself isn't touched
                hold.ExecuteNonQuery();
            }
            return new Opened(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), db);
        }
        catch { db?.Dispose(); throw; }
    }

    private sealed record Opened(FileStream Stream, SqliteConnection? Hold) : IDisposable
    {
        public void Dispose() { Stream.Dispose(); Hold?.Dispose(); }
    }

    private sealed class WorkFolder : IDisposable
    {
        public WorkFolder(string parent) => Directory.CreateDirectory(Path = System.IO.Path.Combine(parent, $"files-{Guid.NewGuid():N}"));
        public string Path { get; }
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
