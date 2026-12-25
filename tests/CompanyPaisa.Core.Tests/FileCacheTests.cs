using CompanyPaisa.Core.Services;
using Xunit;

namespace CompanyPaisa.Core.Tests;

public sealed class FileCacheTests
{
    [Fact]
    public void Releasing_a_file_leaves_it_as_it_was()
    {
        var path = Path.GetTempFileName();
        try
        {
            var bytes = new byte[300_000];
            Random.Shared.NextBytes(bytes);
            File.WriteAllBytes(path, bytes);
            // GitHub runs this on Linux, where the call has to be accepted; elsewhere there is nothing to do.
            Assert.Equal(OperatingSystem.IsLinux(), FileCache.Release(path));
            Assert.Equal(bytes, File.ReadAllBytes(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void A_file_that_isnt_there_is_no_problem() =>
        Assert.False(FileCache.Release(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "none.db")));
}
