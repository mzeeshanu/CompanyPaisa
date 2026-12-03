namespace CompanyPaisa.Archive;

/// <summary>
/// Where a file sits in the archive: a relative path of plain segments ("sec/cik/0000320193/filings/…/index.json").
/// Validated on creation, so a key can never climb out of the archive root or name a different file on another OS.
/// </summary>
public readonly record struct ArchiveKey
{
    public ArchiveKey(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        foreach (var segment in path.Split('/'))
            if (!IsValidSegment(segment))
                throw new ArgumentException($"Not a valid archive path: '{path}' (segment '{segment}')", nameof(path));
        Path = path;
    }

    public string Path { get; }

    /// <summary>The last segment: the file name.</summary>
    public string Name => Path[(Path.LastIndexOf('/') + 1)..];

    public static ArchiveKey Of(params string[] segments) => new(string.Join('/', segments));

    /// <summary>A file name from a source (a filing's document list) made safe as one segment.</summary>
    public static string SafeSegment(string name)
    {
        var chars = name.Select(c => IsAllowed(c) ? c : '_').ToArray();
        var safe = new string(chars).Trim('.');
        return safe.Length == 0 ? "_" : safe;
    }

    public bool StartsWith(string prefix) => Path.StartsWith(prefix, StringComparison.Ordinal);

    public override string ToString() => Path;

    private static bool IsValidSegment(string s) =>
        s.Length is > 0 and <= 200 && s != "." && s != ".." && s.All(IsAllowed);

    private static bool IsAllowed(char c) => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-';
}
