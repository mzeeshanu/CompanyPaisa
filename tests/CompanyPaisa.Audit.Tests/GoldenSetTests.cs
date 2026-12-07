using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit.Tests;

/// <summary>
/// The golden set (ADR 0002, plan step 6): 56 figures checked by hand against the income statements in the archive, with
/// the readings and published figures of their 42 companies frozen on 2026-12-07 (Fixtures/golden-companies.json.gz, made
/// by the auditor's fixture command). Each row of Fixtures/golden.csv says what the audit must conclude and what the
/// statement prints. Two rows are known false flags (marked in their note): a reader fix turns them, and this test then
/// says so.
/// </summary>
public class GoldenSetTests
{
    public sealed record Golden(string Ticker, Measure Measure, int Year, Verdict Verdict, decimal? Filed, bool ByDesign, string Checked)
    {
        public override string ToString() => $"{Ticker} {Measure} {Year}";
    }

    private static readonly Lazy<IReadOnlyList<Finding>> Findings = new(() =>
    {
        using var gz = new GZipStream(File.OpenRead(Fixture("golden-companies.json.gz")), CompressionMode.Decompress);
        var companies = JsonSerializer.Deserialize<List<AuditCompany>>(gz, AuditFixture.Json)!;
        var auditor = Make.Auditor();
        return companies.SelectMany(c => auditor.Audit(c, [])).ToList();
    });

    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    public static IEnumerable<object[]> Rows() =>
        File.ReadLines(Fixture("golden.csv")).Skip(1).Where(l => l.Length > 0).Select(line =>
        {
            var f = AuditDecisions.Csv(line);
            return new object[]
            {
                new Golden(f[0], Enum.Parse<Measure>(f[1]), int.Parse(f[2], CultureInfo.InvariantCulture), Enum.Parse<Verdict>(f[3]),
                    f[4].Length == 0 ? null : decimal.Parse(f[4], CultureInfo.InvariantCulture), bool.Parse(f[5]), f[6]),
            };
        });

    [Theory]
    [MemberData(nameof(Rows))]
    public void The_audit_concludes_what_the_hand_check_found(Golden g)
    {
        var finding = Findings.Value.SingleOrDefault(f => f.CompanyId == g.Ticker && f.Measure == g.Measure && f.FiscalYear == g.Year);
        Assert.True(finding is not null, $"no finding for {g}");
        Assert.True(g.Verdict == finding.Verdict, $"{g}: expected {g.Verdict}, got {finding.Verdict} ({g.Checked})");
        if (g.Filed is { } filed)
            Assert.True(finding.Filed is { } x && VerdictPolicy.Agree(x, filed), $"{g}: the filing's figure is {filed}, the audit cites {finding.Filed}");
        else
            Assert.Null(finding.Filed);
        Assert.True(g.ByDesign == finding.ByDesign, $"{g}: by design expected {g.ByDesign} ({string.Join("; ", finding.Causes)})");
    }

    [Fact]
    public void The_golden_set_is_about_fifty_figures_and_covers_every_verdict_but_the_reviewers()
    {
        var rows = Rows().Select(r => (Golden)r[0]).ToList();
        Assert.InRange(rows.Count, 50, 60);
        Assert.Equal(rows.Count, rows.Select(r => (r.Ticker, r.Measure, r.Year)).Distinct().Count());
        var covered = rows.Select(r => r.Verdict).ToHashSet();
        Assert.All(Enum.GetValues<Verdict>().Except([Verdict.Decided, Verdict.NotCovered, Verdict.OtherLine]), v => Assert.Contains(v, covered));
    }
}
