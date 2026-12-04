namespace CompanyPaisa.Extraction.Tests;

/// <summary>Reader A on real company-facts files: the facts each filing itself tagged, kept as filed.</summary>
public sealed class CompanyFactsReaderTests
{
    private static readonly CompanyFactsReader Reader = new();

    private static IReadOnlyList<Reading> Read(string cik, string accession, string form, string facts) =>
        Reader.Read(Filings.Of(cik, accession, form, new(2020, 1, 1), factsFixture: facts));

    [Fact]
    public void A_reits_headline_revenue_is_its_rent_not_its_sliver_of_contract_revenue()
    {
        var readings = Read("0000906345", "0000906345-20-000008", "10-K", "cpt-facts.json");

        var revenue = readings.Headline(Measure.Revenue, new(2019, 12, 31));
        Assert.Equal(("us-gaap:OperatingLeaseLeaseIncome", 1_028_461_000m), (revenue.Concept, revenue.Value));
        // The other concept is kept, as tagged, but isn't the headline.
        Assert.Contains(readings, r => r.Concept == "us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax" && r.Value == 8_696_000m && !r.Headline);
        Assert.Equal(219_623_000m, readings.Headline(Measure.NetIncome, new(2019, 12, 31)).Value);
    }

    [Fact]
    public void A_banks_headline_revenue_is_net_of_interest_expense()
    {
        var readings = Read("0000886982", "0001193125-17-056804", "10-K", "gs-facts.json");

        var revenue = readings.Headline(Measure.Revenue, new(2016, 12, 31));
        Assert.Equal(("us-gaap:RevenuesNetOfInterestExpense", 30_608_000_000m), (revenue.Concept, revenue.Value));
        Assert.Equal(7_398_000_000m, readings.Headline(Measure.NetIncome, new(2016, 12, 31)).Value);
    }

    [Fact]
    public void A_restated_year_is_kept_as_each_filing_reported_it()
    {
        // Goldman Sachs restated 2017 net revenues in its 2018 10-K (new revenue standard): $32,073M → $32,730M.
        var original = Read("0000886982", "0001193125-18-056383", "10-K", "gs-facts.json").Headline(Measure.Revenue, new(2017, 12, 31));
        var restated = Read("0000886982", "0001193125-19-050198", "10-K", "gs-facts.json").Headline(Measure.Revenue, new(2017, 12, 31));

        Assert.Equal(32_073_000_000m, original.Value);
        Assert.Equal(32_730_000_000m, restated.Value);
        Assert.Equal(("0001193125-18-056383", "0001193125-19-050198"), (original.Accession, restated.Accession));
    }

    [Fact]
    public void A_fact_tagged_1000_times_too_big_is_kept_as_filed_but_is_not_the_headline()
    {
        // Tigo Energy's 2025 10-K tags contract revenue in dollars × 1,000 ($103.5bn) beside total revenues ($103.5M).
        var readings = Read("0001855447", "0001193125-26-115952", "10-K", "tygo-facts.json");

        Assert.Equal(("us-gaap:Revenues", 103_536_000m), readings.Headline(Measure.Revenue, new(2025, 12, 31)) is var h ? (h.Concept, h.Value) : default);
        Assert.Contains(readings, r => r.End == new DateOnly(2025, 12, 31) && r.Value == 103_536_000_000m && !r.Headline);
    }

    [Fact]
    public void Only_the_filings_own_facts_count()
    {
        // The 2025 10-K reports 2024 and 2025; earlier years (and the pre-merger company's 2022 loss) are other filings'.
        var readings = Read("0001855447", "0001193125-26-115952", "10-K", "tygo-facts.json");

        Assert.Equal([new DateOnly(2024, 12, 31), new DateOnly(2025, 12, 31)], readings.Select(r => r.End).Distinct().Order());
        Assert.All(readings, r => Assert.Equal("0001193125-26-115952", r.Accession));
    }

    [Fact]
    public void An_ifrs_filers_net_income_is_what_belongs_to_the_parents_shareholders()
    {
        var readings = Read("0001690511", "0001690511-25-000011", "20-F", "goos-facts.json");

        var revenue = readings.Headline(Measure.Revenue, new(2025, 3, 30));
        Assert.Equal(("ifrs-full:Revenue", 1_348_400_000m, "CAD"), (revenue.Concept, revenue.Value, revenue.Unit));
        var profit = readings.Headline(Measure.NetIncome, new(2025, 3, 30));
        Assert.Equal(("ifrs-full:ProfitLossAttributableToOwnersOfParent", 94_800_000m), (profit.Concept, profit.Value));
    }

    [Fact]
    public void Quarters_are_not_years()
    {
        var readings = Read("0000906345", "0000906345-20-000008", "10-K", "cpt-facts.json");

        Assert.All(readings, r => Assert.InRange(r.End.DayNumber - r.Start!.Value.DayNumber, 349, 379));
    }

    [Fact]
    public void No_company_facts_means_no_readings() =>
        Assert.Empty(Reader.Read(Filings.Of("0000320193", "x", "10-K", new(2026, 1, 1))));
}
