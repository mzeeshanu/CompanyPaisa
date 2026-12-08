using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Core.Tests;

/// <summary>Stage 4 of ADR 0002: the filing's figure where the audit's readers agree on it, applied as the data loads.</summary>
public class FilingFiguresTests
{
    private const string Filing = "https://www.sec.gov/Archives/edgar/data/33213/000003321322000011/";

    private static FinancialPeriod Year(string co, int year, decimal revenue, decimal income) =>
        new() { CompanyId = co, PeriodType = PeriodType.Annual, FiscalYear = year, Revenue = revenue, NetIncome = income, SourceFiling = "~sec/old/" };

    private static FinancialPeriod Quarter(string co, int year, int q, decimal revenue) =>
        new() { CompanyId = co, PeriodType = PeriodType.Quarterly, FiscalYear = year, FiscalQuarter = q, Revenue = revenue, NetIncome = 1 };

    private static readonly HashSet<(string, int)> NoHandCorrections = [];

    [Fact]
    public void Sets_the_filings_figure_and_source_and_keeps_the_other_measure()
    {
        // EQT 2021: gross sales $15.2bn (the import), total operating revenues after hedging losses $6.8bn (the statement).
        var r = FilingFigures.Apply([Year("EQT", 2021, 15_200, -1_156), Year("EQT", 2022, 12_100, 1_771)],
            [new FilingFigure("eqt", 2021, 6_804, null, Filing, "Revenue: …")], NoHandCorrections);

        var year = r.Financials.Single(f => f.FiscalYear == 2021);
        Assert.Equal((6_804m, -1_156m, Filing), (year.Revenue, year.NetIncome, year.SourceFiling));
        Assert.Equal(12_100, r.Financials.Single(f => f.FiscalYear == 2022).Revenue);
        Assert.Contains(("EQT", 2021), r.Covered);
        Assert.Empty(r.Unmatched);
    }

    [Fact]
    public void Quarters_on_the_old_basis_are_left_out()
    {
        FinancialPeriod[] rows = [Year("EQT", 2021, 15_200, 1), .. Enumerable.Range(1, 4).Select(q => Quarter("EQT", 2021, q, 3_800))];
        var r = FilingFigures.Apply(rows, [new FilingFigure("EQT", 2021, 6_804, null, Filing, "")], NoHandCorrections);
        Assert.Equal(4, r.QuartersDropped);
        Assert.Single(r.Financials);
    }

    [Fact]
    public void Quarters_that_already_disagreed_with_the_year_are_kept()
    {
        // An off-calendar year whose calendar quarters never added up to it: they say nothing about the old basis.
        FinancialPeriod[] rows = [Year("X", 2021, 15_200, 1), .. Enumerable.Range(1, 4).Select(q => Quarter("X", 2021, q, 1_000))];
        var r = FilingFigures.Apply(rows, [new FilingFigure("X", 2021, 6_804, null, Filing, "")], NoHandCorrections);
        Assert.Equal(0, r.QuartersDropped);
        Assert.Equal(5, r.Financials.Count);
    }

    [Fact]
    public void A_hand_correction_wins_and_an_unknown_year_is_reported()
    {
        HashSet<(string, int)> hand = new(new FinancialCorrections.KeyComparer()) { ("seat", 2024) };
        var r = FilingFigures.Apply([Year("SEAT", 2024, 775_586_000, 1)],
            [new FilingFigure("SEAT", 2024, 647_891_000, null, Filing, ""), new FilingFigure("SEAT", 2019, 1, null, Filing, "")], hand);

        Assert.Equal(775_586_000, r.Financials.Single().Revenue);
        Assert.Equal(2019, Assert.Single(r.Unmatched).FiscalYear);
    }
}
