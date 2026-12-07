using CompanyPaisa.Extraction;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Audit.Tests;

/// <summary>Small builders for hand-made cases.</summary>
internal static class Make
{
    public static Evidence E(string reader, decimal value, bool headline = true, bool own = true, string concept = "us-gaap:Revenues",
        string? label = "Revenue", string accession = "0000000001-25-000001", int filedYear = 2025) =>
        new(reader, "0000000001", accession, "10-K", new DateOnly(filedYear, 2, 20), new DateOnly(2024, 12, 31), value, "USD",
            concept, label, headline, own);

    public static AuditCase Case(decimal? ours, IReadOnlyList<Evidence> evidence, Measure measure = Measure.Revenue,
        bool covered = true, bool otherMeasure = true) =>
        new("X", measure, 2024, ours, evidence, covered, otherMeasure);

    public static Reading R(string reader, Measure measure, int year, decimal value, string concept = "us-gaap:Revenues",
        bool headline = true, string accession = "", string unit = "USD", int days = 365) =>
        new(reader, "0000000001", accession == "" ? $"0000000001-{(year + 1) % 100:D2}-000001" : accession, "10-K",
            new DateOnly(year + 1, 2, 20), measure, new DateOnly(year, 12, 31).AddDays(-days + 1), new DateOnly(year, 12, 31), value, unit,
            concept, measure == Measure.Revenue ? "Revenue" : "Net income", headline);

    public static Auditor Auditor(int firstYear = 2016) =>
        new(new VerdictPolicy(),
            [new ScaleRule(), new SignRule(), new LenderRevenueRule(), new ShareholdersShareRule(), new RevenueBelowNetIncomeRule()],
            Options.Create(new AuditOptions { AuditDb = "unused", FirstYear = firstYear }));

    public static Finding Finding(Measure measure, Verdict verdict, decimal? ours, decimal? filed, Evidence? source = null) =>
        new("X", measure, 2024, ours, verdict, filed, ["A", "B"], source, [], source is null ? [] : [source]);
}
