using CompanyPaisa.Importer.Compensation;

namespace CompanyPaisa.Core.Tests;

/// <summary>Pay tables whose stock awards came out as "Other" (CP-46).</summary>
public class PayTableExtraColumnTests
{
    private static CompRow Row(string html, int year) =>
        new SummaryCompensationTableParser().Parse(html).Rows.Single(r => r.Year == year);

    [Fact]
    public void A_total_after_the_total_is_no_stock_subtotal()
    {
        // Figma 2026: a column for modified 2024 awards, and after "Total per SEC Rules" a "2024 Total Excluding … RSU
        // Release" that is "N/A" for 2025. Its "RSU" and "total" made it the stock subtotal, so stock awards read as 0.
        const string html = """
            <table>
              <tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>Bonus ($)</td><td>Stock Awards ($)</td>
                  <td>Modification of Previously Granted Stock Awards in Connection with May 2024 RSU Release ($)</td><td>Option Awards ($)</td>
                  <td>Non-Equity Incentive Plan Compensation ($)</td><td>All Other Compensation ($)</td><td>Total per SEC Rules ($)</td>
                  <td>2024 Total Excluding Amounts Relating to May 2024 RSU Release ($)</td></tr>
              <tr><td>Dylan Field Chief Executive Officer</td><td>2025</td><td>500,000</td><td>&#8212;</td><td>861,911,194</td><td>N/A</td><td>&#8212;</td><td>210,000</td><td>1,737,440</td><td>864,358,634</td><td>N/A</td></tr>
              <tr><td></td><td>2024</td><td>495,833</td><td>5,000,000</td><td>&#8212;</td><td>78,276,375</td><td>6,901,116</td><td>&#8212;</td><td>10,350</td><td>90,683,674</td><td>5,506,183</td></tr>
            </table>
            """;

        var y2025 = Row(html, 2025);
        var y2024 = Row(html, 2024);

        Assert.Equal((861_911_194m, 1_947_440m, 864_358_634m), (y2025.StockAwards, y2025.Other, y2025.Total));
        Assert.Equal((78_276_375m + 6_901_116m, 90_683_674m), (y2024.StockAwards, y2024.Total));
        Assert.True(y2025.ComponentsVerified && y2024.ComponentsVerified);
    }

    [Fact]
    public void A_row_read_in_column_order_skips_the_extra_total()
    {
        // Cisco 2026: header cells three columns wide over narrower data cells, and an "as adjusted" total after the real
        // one, which used to be taken as the total.
        const string html = """
            <table>
              <tr><td colspan="3">Name and Principal Position</td><td colspan="3">Fiscal Year</td><td colspan="3">Salary ($)</td><td colspan="3">Bonus ($)</td>
                  <td colspan="3">Stock Awards ($)</td><td colspan="3">Non-Equity Incentive Plan Compensation ($)</td><td colspan="3">All Other Compensation ($)</td>
                  <td colspan="3">Total ($)</td><td colspan="3">Total as Adjusted for Alternative Stock Award Values ($)</td></tr>
              <tr><td colspan="3">Charles H. Robbins</td><td colspan="3">2026</td><td colspan="2">1,390,000</td><td>&#8212;</td><td>39,040,851</td><td>6,685,900</td><td>1,411,062</td><td>48,527,813</td><td>41,287,067</td></tr>
            </table>
            """;

        var row = Row(html, 2026);

        Assert.Equal((39_040_851m, 48_527_813m), (row.StockAwards, row.Total));
        Assert.True(row.ComponentsVerified);
    }

    [Fact]
    public void Share_awards_are_stock_awards()
    {
        // Flex: "Share Awards ($)".
        const string html = """
            <table>
              <tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>Bonus ($)</td><td>Share Awards ($)</td>
                  <td>Non-Equity Incentive Plan Compensation ($)</td><td>All Other Compensation ($)</td><td>Total ($)</td></tr>
              <tr><td>Revathi Advaithi Chief Executive Officer</td><td>2026</td><td>1,325,000</td><td>&#8212;</td><td>38,446,348</td><td>3,950,117</td><td>669,673</td><td>44,391,138</td></tr>
            </table>
            """;

        Assert.Equal(38_446_348m, Row(html, 2026).StockAwards);
    }

    [Fact]
    public void The_summary_compensation_table_wins_over_a_company_s_own_longer_table()
    {
        // JPMorgan prints its own "performance year" table first, with more rows than the Summary Compensation Table.
        const string own = """
            <table>
              <tr><td>Name and principal position</td><td>Year</td><td>Salary</td><td>Cash</td><td>RSUs</td><td>PSUs</td><td>Total</td></tr>
              <tr><td>James Dimon Chairman and CEO</td><td>2024</td><td>1,500,000</td><td>5,000,000</td><td>&#8212;</td><td>32,500,000</td><td>39,000,000</td></tr>
              <tr><td></td><td>2023</td><td>1,500,000</td><td>5,000,000</td><td>&#8212;</td><td>29,500,000</td><td>36,000,000</td></tr>
              <tr><td></td><td>2022</td><td>1,500,000</td><td>5,000,000</td><td>&#8212;</td><td>28,000,000</td><td>34,500,000</td></tr>
            </table>
            """;
        const string sct = """
            <table>
              <tr><td>Name and principal position</td><td>Year</td><td>Salary ($)</td><td>Bonus ($)</td><td>Stock awards ($)</td><td>All other compensation ($)</td><td>Total ($)</td></tr>
              <tr><td>James Dimon Chairman and CEO</td><td>2024</td><td>1,500,000</td><td>5,000,000</td><td>29,500,000</td><td>1,683,462</td><td>37,683,462</td></tr>
              <tr><td></td><td>2023</td><td>1,500,000</td><td>5,000,000</td><td>28,000,000</td><td>1,460,259</td><td>35,960,259</td></tr>
              <tr><td></td><td>2022</td><td>1,500,000</td><td>5,000,000</td><td>28,000,000</td><td>1,110,013</td><td>35,610,013</td></tr>
            </table>
            """;
        // A real table whose long header hides "All Other Compensation" still beats a two-row pay-ratio table that has it.
        const string ratio = """
            <table>
              <tr><td>Name and principal position</td><td>Year</td><td>Salary ($)</td><td>Bonus ($)</td><td>All other compensation ($)</td><td>Total ($)</td></tr>
              <tr><td>Median Employee</td><td>2024</td><td>61,017</td><td>1,900</td><td>2,577</td><td>65,494</td></tr>
            </table>
            """;

        Assert.Equal(37_683_462m, Row(own + sct, 2024).Total);
        Assert.Equal(39_000_000m, Row(own + ratio, 2024).Total);
    }

    [Fact]
    public void A_self_closed_cell_keeps_its_rowspan()
    {
        // Carlyle 2026: <td rowspan="2" … /> beside the title; read as an open tag, it swallowed the next cell and the
        // 2023 row moved one column left (salary 2,023, the year).
        const string html = """
            <table>
              <tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>Cash Bonus ($)</td><td>Stock Awards ($)</td>
                  <td>Non-Equity Incentive Plan Compensation ($)</td><td>All Other Compensation ($)</td><td>Total ($)</td></tr>
              <tr><td>Harvey M. Schwartz</td><td>2024</td><td>1,000,000</td><td>&#8212;</td><td>22,513,410</td><td>6,000,000</td><td>76,766</td><td>29,590,176</td></tr>
              <tr><td rowspan="2" style="font-size:0"/><td>2023</td><td>838,462</td><td>&#8212;</td><td>179,981,039</td><td>6,000,000</td><td>174,597</td><td>186,994,098</td></tr>
            </table>
            """;

        var row = Row(html, 2023);

        Assert.Equal((838_462m, 179_981_039m, 186_994_098m), (row.Salary, row.StockAwards, row.Total));
    }
}
