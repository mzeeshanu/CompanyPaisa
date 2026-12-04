using System.IO.Compression;
using CompanyPaisa.Extraction.DataSets;

namespace CompanyPaisa.Extraction.Tests;

/// <summary>
/// Reader D on real filings: Fixtures/datasets-2025.zip is cut from the SEC's 2025q1, 2025q2 and 2025q4 Financial
/// Statement Data Sets down to five annual reports (a bank, a REIT, a loss-making small cap, a 20-F filer and Apple).
/// The data sets give period ends rounded to the month end (Apple's 27 September is 30 September).
/// </summary>
public sealed class DataSetRealFilingTests
{
    private static readonly IReadOnlyList<DataSetFiling> Filings = Load();

    private static IReadOnlyList<DataSetFiling> Load()
    {
        using var zip = ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", "datasets-2025.zip"));
        return StatementDataSet.Read(zip, new HashSet<string>
        {
            "0000886982-25-000005", "0000906345-25-000008", "0000950170-25-042645", "0001690511-25-000011", "0000320193-25-000079",
        });
    }

    private static IReadOnlyList<Reading> Read(string accession) => DataSetReader.Read(Filings.Single(f => f.Accession == accession));

    [Fact]
    public void Finds_all_five_filings() => Assert.Equal(5, Filings.Count);

    [Theory]
    // Goldman Sachs: total net revenues (net of interest expense), not the larger gross interest income.
    [InlineData("0000886982-25-000005", "2024-12-31", "us-gaap:RevenuesNetOfInterestExpense", 53_512_000_000, "us-gaap:NetIncomeLoss", 14_276_000_000, "USD")]
    // Camden (a REIT with no revenue total): property revenues; net income attributable to common shareholders.
    [InlineData("0000906345-25-000008", "2024-12-31", "us-gaap:OperatingLeaseLeaseIncome", 1_543_842_000, "us-gaap:NetIncomeLoss", 163_293_000, "USD")]
    // Tigo: a net loss.
    [InlineData("0000950170-25-042645", "2024-12-31", "us-gaap:Revenues", 54_014_000, "us-gaap:NetIncomeLoss", -62_746_000, "USD")]
    // Canada Goose (20-F, IFRS, in Canadian dollars): profit attributable to the owners of the parent.
    [InlineData("0001690511-25-000011", "2025-03-31", "ifrs-full:Revenue", 1_348_400_000, "ifrs-full:ProfitLossAttributableToOwnersOfParent", 94_800_000, "CAD")]
    // Apple: net sales.
    [InlineData("0000320193-25-000079", "2025-09-30", "us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax", 416_161_000_000, "us-gaap:NetIncomeLoss", 112_010_000_000, "USD")]
    public void Reads_the_headline_revenue_and_net_income(string accession, string end, string revenueConcept, long revenue,
        string profitConcept, long profit, string unit)
    {
        var readings = Read(accession);
        var day = DateOnly.Parse(end);

        var r = readings.Headline(Measure.Revenue, day);
        var p = readings.Headline(Measure.NetIncome, day);

        Assert.Equal((revenueConcept, (decimal)revenue, unit), (r.Concept, r.Value, r.Unit));
        Assert.Equal((profitConcept, (decimal)profit, unit), (p.Concept, p.Value, p.Unit));
    }

    [Fact]
    public void Gives_each_comparative_year_on_the_statement()
    {
        var goldman = Read("0000886982-25-000005");

        Assert.Equal([2024, 2023, 2022], goldman.Where(r => r.Measure == Measure.Revenue).Select(r => r.End.Year));
        Assert.Equal(46_254_000_000m, goldman.Headline(Measure.Revenue, new(2023, 12, 31)).Value);
        Assert.Equal(new DateOnly(2023, 1, 1), goldman.Headline(Measure.Revenue, new(2023, 12, 31)).Start);
    }
}
