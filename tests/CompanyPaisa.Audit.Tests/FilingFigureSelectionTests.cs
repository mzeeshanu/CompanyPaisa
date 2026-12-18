using CompanyPaisa.Extraction;
using static CompanyPaisa.Audit.Tests.Make;

namespace CompanyPaisa.Audit.Tests;

public class FilingFigureSelectionTests
{
    private static Finding Gap(Measure measure, Verdict verdict, params string[] support) =>
        Finding(measure, verdict, 150, 100, E(support.Contains("B") ? "B" : support[0], 100, label: "Total revenues")) with { Support = support };

    [Theory]
    [InlineData(Verdict.Ballooned, new[] { "A", "B" }, true)]
    [InlineData(Verdict.Shrunk, new[] { "A", "C", "D" }, true)]
    [InlineData(Verdict.Differs, new[] { "B", "D" }, true)]
    [InlineData(Verdict.Ballooned, new[] { "A", "D" }, false)]   // Instil Bio 2025: two readers without the statement
    [InlineData(Verdict.Disputed, new[] { "B" }, false)]
    [InlineData(Verdict.Missing, new[] { "A", "B", "C" }, false)]
    public void Publishes_a_figure_the_readers_agree_on(Verdict verdict, string[] support, bool published) =>
        Assert.Equal(published, FilingFigureSelection.Publishable(Gap(Measure.Revenue, verdict, support)));

    [Fact]
    public void Never_a_gap_by_design_or_one_a_reviewer_ruled_on()
    {
        Assert.False(FilingFigureSelection.Publishable(Gap(Measure.Revenue, Verdict.Shrunk, "A", "B", "D") with { ByDesign = true }));
        Assert.False(FilingFigureSelection.Publishable(Gap(Measure.Revenue, Verdict.Shrunk, "A", "B", "D") with { Decision = "accept: ok" }));
        Assert.False(FilingFigureSelection.Publishable(Gap(Measure.Revenue, Verdict.Shrunk, "A", "B", "D") with { Lender = true }));
    }

    [Fact]
    public void A_year_a_later_annual_report_restates_shows_the_latest_version()
    {
        // Sphere 2021: $180.4m as filed (2021); the 2023 10-K's comparative gives $647.5m after the spin-off. Ours $789.9m.
        var asFiled = E("B", 180.4m, filedYear: 2021);
        var gap = Finding(Measure.Revenue, Verdict.Ballooned, 789.9m, 180.4m, asFiled) with { Support = ["A", "B", "C", "D"] };
        Assert.Equal(180.4m, FilingFigureSelection.Choose(gap with { Evidence = [asFiled, E("B", 180.4m, own: false, filedYear: 2022)] })!.Value);

        const string later = "0000000001-23-000002";
        var restated = gap with { Evidence = [asFiled, E("B", 647.5m, own: false, accession: later, filedYear: 2023),
            E("C", 647.5m, own: false, accession: later, filedYear: 2023)] };
        Assert.True(FilingFigureSelection.Restated(restated));
        var choice = FilingFigureSelection.Choose(restated)!;
        Assert.Equal((647.5m, later), (choice.Value, choice.Source.Accession));
        Assert.Equal(["B", "C"], choice.Support);
        Assert.Contains("the latest version (restated)", FilingFigureSelection.Figures([restated]).Single().Note);

        // Only one reader in the newest report: nothing agreed there, so ours stays.
        Assert.Null(FilingFigureSelection.Choose(gap with { Evidence = [asFiled, E("B", 647.5m, own: false, accession: later, filedYear: 2023)] }));
        // Ours is the latest version already, or it is with the newest report's line missing its scale: nothing to publish.
        Assert.Null(FilingFigureSelection.Choose(restated with { Ours = 647.5m }));
        Assert.Null(FilingFigureSelection.Choose(restated with { Ours = 647_500m }));
    }

    [Fact]
    public void A_companys_own_line_needs_three_readers()
    {
        var carStory = E("B", 11.61m, concept: "vrm:CarstoryRevenue", label: "CarStory revenue");
        var gap = Finding(Measure.Revenue, Verdict.Ballooned, 168.8m, 11.61m, carStory);
        Assert.False(FilingFigureSelection.Publishable(gap with { Support = ["B", "D"] }));
        Assert.True(FilingFigureSelection.Publishable(gap with { Support = ["A", "B", "D"] }));
    }

    [Fact]
    public void Never_net_income_after_preferred_dividends()
    {
        // UMH 2024: $2.5m to common shareholders after preferred dividends; ours $21.6m, the company's share before them.
        var common = E("B", 2.472m, concept: "us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic");
        Assert.False(FilingFigureSelection.Publishable(
            Finding(Measure.NetIncome, Verdict.Ballooned, 21.6m, 2.472m, common) with { Support = ["A", "B", "C", "D"] }));
    }

    [Fact]
    public void One_row_per_company_year_with_both_measures_and_the_filing_as_source()
    {
        var figures = FilingFigureSelection.Figures([
            Gap(Measure.Revenue, Verdict.Ballooned, "A", "B", "C") with { CompanyId = "EQT", FiscalYear = 2021 },
            Gap(Measure.NetIncome, Verdict.Differs, "B", "C") with { CompanyId = "EQT", FiscalYear = 2021 },
            Gap(Measure.Revenue, Verdict.Ballooned, "A", "D") with { CompanyId = "TIL", FiscalYear = 2025 },
        ]);
        var f = Assert.Single(figures);
        Assert.Equal(("EQT", 2021, (decimal?)100, (decimal?)100), (f.CompanyId, f.FiscalYear, f.Revenue, f.NetIncome));
        Assert.Equal(E("B", 100).Link, f.Source);
        Assert.Contains("\"Total revenues\" (us-gaap:Revenues), readers ABC; the import had 150 (Ballooned).", f.Note);
    }
}
