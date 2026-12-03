namespace CompanyPaisa.Archive;

/// <summary>
/// Keeps bytes under a key, and never changes them once written. The port every storage adapter implements (local disk
/// now; an object store later), each proven by the same contract tests.
/// </summary>
public interface IBlobStore
{
    /// <summary>Writes the bytes only if nothing is stored under the key yet. False when something already was: the
    /// existing bytes are left exactly as they were. A half-written file is never visible under the key.</summary>
    Task<bool> TryAddAsync(string path, ReadOnlyMemory<byte> content, CancellationToken ct = default);

    /// <summary>The stored bytes, or null when there are none.</summary>
    Task<byte[]?> ReadAsync(string path, CancellationToken ct = default);

    bool Exists(string path);

    /// <summary>Every stored path that starts with the prefix ("" for all).</summary>
    IEnumerable<string> List(string prefix = "");
}
