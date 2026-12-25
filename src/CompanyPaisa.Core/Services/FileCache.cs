using System.Runtime.InteropServices;

namespace CompanyPaisa.Core.Services;

/// <summary>
/// Linux keeps every file that was read or written in memory until something else needs the space. On a server billed by
/// memory a large file read once a day would stay there for nothing (CP-176).
/// </summary>
public static partial class FileCache
{
    private const int DontNeed = 4;   // POSIX_FADV_DONTNEED

    /// <summary>
    /// Lets Linux forget the file's contents; the file itself isn't changed. True if Linux accepted it, always false elsewhere.
    /// Only for files nothing writes to in place: closing a file here drops the locks SQLite holds on it in this process.
    /// </summary>
    public static bool Release(string path)
    {
        if (!OperatingSystem.IsLinux()) return false;
        try
        {
            using var file = File.OpenHandle(path, share: FileShare.ReadWrite | FileShare.Delete);
            RandomAccess.FlushToDisk(file);   // what isn't on the disk yet can't be forgotten
            return Advise(file, 0, 0, DontNeed) == 0;
        }
        // It only saves memory: never a reason for the work before it to fail.
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    [LibraryImport("libc", EntryPoint = "posix_fadvise")]
    private static partial int Advise(SafeHandle file, long offset, long length, int advice);
}
