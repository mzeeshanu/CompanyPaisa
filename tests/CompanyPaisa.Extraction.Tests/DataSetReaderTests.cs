using System.IO.Compression;
using System.Text;
using CompanyPaisa.Extraction.DataSets;

namespace CompanyPaisa.Extraction.Tests;

/// <summary>Reader D: parsing a quarter's data set, and picking the statement's revenue and net income lines.</summary>
public sealed class DataSetReaderTests
{
    private const string Adsh = "0000000042-26-000001";

    /// <summary>A data set zip with the given members (tab-separated, header first).</summary>
    internal static ZipArchive DataSet(params (string Name, string[] Lines)[] members)
    {
        var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (name, lines) in members)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                foreach (var line in lines) writer.Write(line.Replace('|', '\t') + "\n");
            }
        buffer.Position = 0;
        return new ZipArchive(buffer, ZipArchiveMode.Read);
    }

    private static readonly string[] Sub = ["adsh|cik|name|form|period|fy|fp|filed", $"{Adsh}|42|CO|10-K|20251231|2025|FY|20260220",
        "0000000099-26-000001|99|OTHER|10-K|20251231|2025|FY|20260221"];

    private static readonly string[] Pre =
    [
        "adsh|report|line|stmt|inpth|rfile|tag|version|plabel|negating",
        $"{Adsh}|2|1|BS|0|H|Assets|us-gaap/2025|Total assets|0",
        $"{Adsh}|4|1|IS|0|H|RevenueFromContractWithCustomerExcludingAssessedTax|us-gaap/2025|Product sales|0",
        $"{Adsh}|4|2|IS|0|H|ServiceRevenue|{Adsh}|Service revenues|0",
        $"{Adsh}|4|3|IS|0|H|Revenues|us-gaap/2025|Total revenues|0",
        $"{Adsh}|4|4|IS|0|H|CostOfRevenue|us-gaap/2025|Cost of revenues|0",
        $"{Adsh}|4|5|IS|0|H|ProfitLoss|us-gaap/2025|Net income|0",
        $"{Adsh}|4|6|IS|0|H|NetIncomeLoss|us-gaap/2025|Net income attributable to CO|0",
        $"{Adsh}|4|7|IS|1|H|Revenues|us-gaap/2025|Parenthetical|0",
    ];

    private static readonly string[] Num =
    [
        "adsh|tag|version|ddate|qtrs|uom|segments|coreg|value|footnote",
        $"{Adsh}|Revenues|us-gaap/2025|20251231|4|USD|||1000||",
        $"{Adsh}|Revenues|us-gaap/2025|20241231|4|USD|||900||",
        $"{Adsh}|Revenues|us-gaap/2025|20251231|1|USD|||260||",                              // a quarter
        $"{Adsh}|Revenues|us-gaap/2025|20251231|4|USD|ProductOrService=Product;||700||",      // a segment
        $"{Adsh}|Revenues|us-gaap/2025|20251231|4|USD||SubsidiaryCo|400||",                    // a co-registrant
        $"{Adsh}|RevenueFromContractWithCustomerExcludingAssessedTax|us-gaap/2025|20251231|4|USD|||700||",
        $"{Adsh}|ServiceRevenue|{Adsh}|20251231|4|USD|||300||",
        $"{Adsh}|CostOfRevenue|us-gaap/2025|20251231|4|USD|||600||",
        $"{Adsh}|ProfitLoss|us-gaap/2025|20251231|4|USD|||130||",
        $"{Adsh}|NetIncomeLoss|us-gaap/2025|20251231|4|USD|||120||",
        $"{Adsh}|NetIncomeLoss|us-gaap/2025|20241231|4|USD|||110||",
        $"{Adsh}|EarningsPerShareBasic|us-gaap/2025|20251231|4|USD/shares|||1.2||",
    ];

    [Fact]
    public void Keeps_the_wanted_filings_income_statement_with_its_consolidated_amounts()
    {
        using var zip = DataSet(("sub.txt", Sub), ("pre.txt", Pre), ("num.txt", Num));

        var filing = Assert.Single(StatementDataSet.Read(zip, new HashSet<string> { Adsh }));

        Assert.Equal(("0000000042", "10-K", new DateOnly(2026, 2, 20)), (filing.Cik, filing.Form, filing.Filed));
        Assert.Equal(6, filing.Lines.Count);   // the IS lines; not the balance sheet or the parenthetical
        var total = filing.Lines.Single(l => l.Tag == "Revenues");
        Assert.Equal([(new DateOnly(2025, 12, 31), 4, 1000m), (new DateOnly(2024, 12, 31), 4, 900m), (new DateOnly(2025, 12, 31), 1, 260m)],
            total.Values.Select(v => (v.End, v.Quarters, v.Value)));
    }

    [Fact]
    public void Reads_the_total_revenue_and_the_parents_net_income_for_each_year()
    {
        using var zip = DataSet(("sub.txt", Sub), ("pre.txt", Pre), ("num.txt", Num));
        var filing = StatementDataSet.Read(zip, new HashSet<string> { Adsh })[0];

        var readings = DataSetReader.Read(filing);

        var revenue = readings.Headline(Measure.Revenue, new(2025, 12, 31));
        Assert.Equal(("D", "us-gaap:Revenues", "Total revenues", 1000m, "USD"), (revenue.Reader, revenue.Concept, revenue.Label, revenue.Value, revenue.Unit));
        Assert.Equal(new DateOnly(2025, 1, 1), revenue.Start);
        var profit = readings.Headline(Measure.NetIncome, new(2025, 12, 31));
        Assert.Equal(("us-gaap:NetIncomeLoss", 120m), (profit.Concept, profit.Value));
        Assert.Equal(900m, readings.Headline(Measure.Revenue, new(2024, 12, 31)).Value);
        Assert.Equal(110m, readings.Headline(Measure.NetIncome, new(2024, 12, 31)).Value);
    }

    [Fact]
    public void Reads_files_from_before_the_2024_reprocessing_without_a_segments_column()
    {
        var oldNum = Num.Where(l => !l.Contains("ProductOrService") && !l.Contains("SubsidiaryCo"))
            .Select(l => l.Replace("|segments|coreg|", "|coreg|").Replace("|||", "||")).ToArray();
        using var zip = DataSet(("sub.txt", Sub), ("pre.txt", Pre), ("num.txt", oldNum));

        var filing = StatementDataSet.Read(zip, new HashSet<string> { Adsh })[0];

        Assert.Equal(1000m, DataSetReader.Read(filing).Headline(Measure.Revenue, new(2025, 12, 31)).Value);
    }

    private static (DataSetLine, DataSetValue) Shown(string tag, string label, decimal value, string version = "us-gaap/2025") =>
        (new DataSetLine(4, 1, "IS", tag, version, label, []), new DataSetValue(new(2025, 12, 31), 4, "USD", value));

    [Fact]
    public void Without_a_revenue_total_the_largest_revenue_line_is_the_top_line()
    {
        var shown = new[]
        {
            Shown("OperatingLeaseLeaseIncome", "Property revenues", 1_043_837),
            Shown("RevenueFromContractWithCustomerExcludingAssessedTax", "Fee and asset management", 10_800),
            Shown("GainLossOnSaleOfProperties", "Gain on sale of properties", 2_000_000),
        };

        Assert.Equal("Property revenues", DataSetReader.RevenueLine(shown)?.Line.Label);
    }

    [Fact]
    public void An_expense_named_for_sales_is_not_revenue()
    {
        var shown = new[]
        {
            Shown("SellingAndMarketingExpense", "Sales and marketing", 90_000),
            Shown("ProductSales", "Net sales", 60_000, "0000000042-26-000001"),
        };

        Assert.Equal("Net sales", DataSetReader.RevenueLine(shown)?.Line.Label);
    }

    [Fact]
    public void Revenue_net_of_excise_taxes_wins_over_revenue_including_them()
    {
        var shown = new[]
        {
            Shown("RevenueFromContractWithCustomerIncludingAssessedTax", "Revenues including excise taxes", 80_669),
            Shown("ExciseAndSalesTaxes", "Excise taxes on products", 48_907),
            Shown("RevenueFromContractWithCustomerExcludingAssessedTax", "Net revenues", 31_762),
        };

        Assert.Equal(31_762m, DataSetReader.RevenueLine(shown)!.Value.Value.Value);
    }

    [Fact]
    public void A_bank_without_a_revenue_line_gives_its_interest_and_dividend_income()
    {
        var shown = new[]
        {
            Shown("InterestAndDividendIncomeOperating", "Total interest and dividend income", 294_347),
            Shown("GainLossOnSalesOfLoansNet", "Sales of loans", 5_000),
            Shown("InsuranceCommissionsAndFees", "Commissions from insurance sales", 3_000),
        };

        Assert.Equal("us-gaap:InterestAndDividendIncomeOperating", DataSetReader.Concept(DataSetReader.RevenueLine(shown)!.Value.Line));
    }

    [Fact]
    public void An_ifrs_filers_net_income_is_the_owners_share_and_its_concepts_get_the_ifrs_prefix()
    {
        var shown = new[]
        {
            Shown("Revenue", "Revenue", 1_528_200_000, "ifrs/2025"),
            Shown("ProfitLoss", "Net income", 27_800_000, "ifrs/2025"),
            Shown("ProfitLossAttributableToOwnersOfParent", "Shareholders of the Company", 22_500_000, "ifrs/2025"),
        };

        Assert.Equal("ifrs-full:Revenue", DataSetReader.Concept(DataSetReader.RevenueLine(shown)!.Value.Line));
        Assert.Equal(22_500_000m, DataSetReader.NetIncomeLine(shown)!.Value.Value.Value);
    }

    [Fact]
    public void A_companys_own_element_is_named_ext() =>
        Assert.Equal("ext:ServiceRevenue", DataSetReader.Concept(new DataSetLine(4, 2, "IS", "ServiceRevenue", Adsh, "Service revenues", [])));
}
