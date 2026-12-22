using CompanyPaisa.Extraction;
using static CompanyPaisa.Audit.Tests.Make;

namespace CompanyPaisa.Audit.Tests;

public class AuditorTests
{
    private static AuditCompany Company(IReadOnlyList<PublishedFigure> figures, IReadOnlyList<Reading> readings) =>
        new("X", "USD", ["0000000001"], figures, readings);

    private static IReadOnlyList<Reading> TwoReaders(Measure measure, int year, decimal value) =>
        [R("A", measure, year, value), R("B", measure, year, value)];

    [Fact]
    public void Every_published_figure_and_every_agreed_filing_figure_gets_a_finding()
    {
        var readings = TwoReaders(Measure.Revenue, 2022, 100).Concat(TwoReaders(Measure.Revenue, 2023, 120))
            .Concat(TwoReaders(Measure.Revenue, 2024, 130)).ToList();
        var findings = Auditor().Audit(Company([new(Measure.Revenue, 2022, 100), new(Measure.Revenue, 2024, 200)], readings), []);
        Assert.Equal([(2022, Verdict.Verified), (2023, Verdict.Missing), (2024, Verdict.Ballooned)],
            findings.Select(f => (f.FiscalYear, f.Verdict)));
    }

    [Fact]
    public void Quarters_and_other_currencies_are_not_evidence()
    {
        var readings = new[] { R("A", Measure.Revenue, 2024, 25, days: 91), R("B", Measure.Revenue, 2024, 100, unit: "EUR"),
            R("A", Measure.Revenue, 2023, 90), R("B", Measure.Revenue, 2023, 90) };
        var f = Auditor().Audit(Company([new(Measure.Revenue, 2024, 100)], readings), []).Single(f => f.FiscalYear == 2024);
        Assert.Equal(Verdict.NotCovered, f.Verdict);
    }

    [Fact]
    public void Years_before_the_sites_history_are_not_missing()
    {
        var findings = Auditor(firstYear: 2016).Audit(Company([], TwoReaders(Measure.Revenue, 2015, 100)), []);
        Assert.Empty(findings);
    }

    [Fact]
    public void Years_before_the_companys_ten_year_window_are_not_missing()
    {
        var readings = TwoReaders(Measure.Revenue, 2016, 90).Concat(TwoReaders(Measure.Revenue, 2017, 95)).ToList();
        var figures = Enumerable.Range(2017, 10).Select(y => new PublishedFigure(Measure.Revenue, y, y == 2017 ? 95 : 100)).ToList();
        var findings = Auditor().Audit(Company(figures, readings), []);
        Assert.DoesNotContain(findings, f => f.FiscalYear == 2016);
        Assert.Equal(Verdict.Verified, findings.Single(f => f.FiscalYear == 2017).Verdict);
    }

    [Fact]
    public void A_recast_no_annual_report_has_superseded_is_the_latest_version_by_design()
    {
        // Coherus 2023: ours $1.2m from a 2025 8-K recasting the year after selling its products; the 10-K said $257m.
        var readings = TwoReaders(Measure.Revenue, 2023, 257_244);
        var f = Auditor().Audit(Company([new(Measure.Revenue, 2023, 1_218, "~sec/1512762/000110465925111484/")], readings), []).Single();
        Assert.True(f.Recast);
        Assert.True(f.ByDesign);
        Assert.Contains(f.Causes, c => c.Contains("0001104659-25-111484") && c.Contains("decided 2026-12-08"));
        Assert.False(FilingFigureSelection.Publishable(f));
        // A 2023 recast of 2022, then the 2024 10-K gives 2022 again: the recast is superseded, for review.
        var superseded = Auditor().Audit(Company([new(Measure.Revenue, 2022, 1_000, "~sec/1/000110465923000001/")],
            [.. TwoReaders(Measure.Revenue, 2022, 2_000),
             R("A", Measure.Revenue, 2022, 2_100, accession: "0000000001-24-000009") with { Filed = new DateOnly(2024, 2, 20) },
             R("B", Measure.Revenue, 2022, 2_100, accession: "0000000001-24-000009") with { Filed = new DateOnly(2024, 2, 20) }]), []).Single();
        Assert.True(superseded.Recast);
        Assert.False(superseded.ByDesign);
        var fromReport = Auditor().Audit(Company([new(Measure.Revenue, 2023, 1_218, $"~sec/1/{readings[0].Accession.Replace("-", "")}/")], readings), []).Single();
        Assert.False(fromReport.Recast);
    }

    [Fact]
    public void A_reviewers_decision_settles_a_finding()
    {
        var decisions = new[] { new AuditDecision("x", Measure.Revenue, 2024, "accept", "checked by hand", "2026-12-07") };
        var f = Auditor().Audit(Company([new(Measure.Revenue, 2024, 200)], TwoReaders(Measure.Revenue, 2024, 100)), decisions).Single();
        Assert.Equal(Verdict.Decided, f.Verdict);
        Assert.Equal("accept: checked by hand (2026-12-07)", f.Decision);
    }

    [Fact]
    public void A_decision_does_not_hide_a_verified_figure()
    {
        var decisions = new[] { new AuditDecision("X", Measure.Revenue, 2024, "accept", "", "2026-12-07") };
        Assert.Equal(Verdict.Verified, Auditor().Audit(Company([new(Measure.Revenue, 2024, 100)], TwoReaders(Measure.Revenue, 2024, 100)), decisions).Single().Verdict);
    }

    [Fact]
    public void A_gap_a_decided_policy_explains_is_by_design()
    {
        var readings = TwoReaders(Measure.Revenue, 2024, 484).Append(R("A", Measure.Revenue, 2024, 484, "us-gaap:InterestAndDividendIncomeOperating", headline: false)).ToList();
        var f = Auditor().Audit(Company([new(Measure.Revenue, 2024, 387)], readings), []).Single();
        Assert.Equal(Verdict.Shrunk, f.Verdict);
        Assert.True(f.ByDesign);
    }

    [Fact]
    public void Rules_about_our_own_figures_run_on_verified_figures_too()
    {
        var readings = TwoReaders(Measure.Revenue, 2024, 100).Concat(TwoReaders(Measure.NetIncome, 2024, 200)).ToList();
        var f = Auditor().Audit(Company([new(Measure.Revenue, 2024, 100), new(Measure.NetIncome, 2024, 200)], readings), [])
            .Single(f => f.Measure == Measure.Revenue);
        Assert.Equal(Verdict.Verified, f.Verdict);
        Assert.Equal(["revenue below net income"], f.Causes);
        Assert.False(f.ByDesign);
    }
}
