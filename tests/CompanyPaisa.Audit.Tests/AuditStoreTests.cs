using CompanyPaisa.Extraction;
using static CompanyPaisa.Audit.Tests.Make;

namespace CompanyPaisa.Audit.Tests;

public class AuditStoreTests
{
    [Fact]
    public void Keeps_every_run_and_knows_what_the_last_one_published()
    {
        var file = Path.Combine(Path.GetTempPath(), $"audit-{Guid.NewGuid():N}.db");
        try
        {
            using (var store = new SqliteAuditStore(file))
            {
                Assert.Empty(store.LastPublished());
                var first = store.Save(DateTimeOffset.UtcNow, "v1", [Finding(Measure.Revenue, Verdict.Verified, 100, 100, E("B", 100))]);
                var second = store.Save(DateTimeOffset.UtcNow, "v2", [
                    Finding(Measure.NetIncome, Verdict.Shrunk, -5.5m, 10),
                    Finding(Measure.Revenue, Verdict.Missing, null, 120) with { FiscalYear = 2025 },
                ]);
                Assert.Equal(first + 1, second);
            }
            using var reopened = new SqliteAuditStore(file);
            Assert.Equal(new Dictionary<(string, Measure, int), decimal> { [("X", Measure.NetIncome, 2024)] = -5.5m }, reopened.LastPublished());
        }
        finally
        {
            foreach (var f in new[] { file, file + "-wal", file + "-shm" }) File.Delete(f);
        }
    }
}
