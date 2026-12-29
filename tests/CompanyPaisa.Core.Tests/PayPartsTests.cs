using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Data;
using CompanyPaisa.Data.Sqlite;
using CompanyPaisa.Importer.Compensation;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-198: the cash incentive, pension growth and options are kept apart, and left empty when they aren't certain.</summary>
public class PayPartsTests
{
    private static CompRow Read(string stockHeading, string optionHeading, string total = "1,000,000") =>
        Assert.Single(new SummaryCompensationTableParser().Parse($"""
            <p>Summary Compensation Table</p><table>
            <tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>Bonus ($)</td><td>{stockHeading}</td><td>{optionHeading}</td>
                <td>Non-Equity Incentive Plan Compensation ($)</td><td>Change in Pension Value and Nonqualified Deferred Compensation Earnings ($)</td><td>All Other Compensation ($)</td><td>Total ($)</td></tr>
            <tr><td>Jane Smith, Chief Executive Officer</td><td>2025</td><td>200,000</td><td>50,000</td><td>300,000</td><td>150,000</td><td>220,000</td><td>60,000</td><td>20,000</td><td>{total}</td></tr></table>
            """).Rows);

    [Fact]
    public void Parts_are_kept_beside_the_columns_that_hold_them()
    {
        var row = Read("Stock Awards ($)", "Option Awards ($)");

        Assert.Equal((200_000m, 50_000m, 450_000m, 300_000m, 1_000_000m), (row.Salary, row.Bonus, row.StockAwards, row.Other, row.Total));
        Assert.Equal((220_000m, 60_000m, 150_000m), (row.CashIncentive, row.PensionGrowth, row.OptionAwards));
    }

    [Fact]
    public void Stock_options_are_options() => Assert.Equal((450_000m, 150_000m), (Read("Stock Awards ($)", "Stock Option Awards ($)") is var r ? (r.StockAwards, r.OptionAwards) : default));

    [Fact]
    public void One_column_for_stock_and_options_leaves_the_options_unknown()
    {
        var row = Read("Restricted Stock Awards ($)", "Stock and Option Awards ($)");

        Assert.Equal((450_000m, null, 220_000m), (row.StockAwards, row.OptionAwards, row.CashIncentive));
    }

    [Fact]
    public void Parts_that_do_not_add_up_are_left_empty()
    {
        var row = Read("Stock Awards ($)", "Option Awards ($)", total: "1,300,000");

        Assert.Equal((1_300_000m, false), (row.Total, row.ComponentsVerified));
        Assert.Equal((null, null, null), (row.CashIncentive, row.PensionGrowth, row.OptionAwards));
    }

    [Fact]
    public void A_part_bigger_than_its_column_is_left_empty()
    {
        // Dana's 2022 table: awards taken back make "all other" negative.
        var row = Assert.Single(new SummaryCompensationTableParser().Parse("""
            <p>Summary Compensation Table</p><table>
            <tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>Non-Equity Incentive Plan Compensation ($)</td><td>All Other Compensation ($)</td><td>Total ($)</td></tr>
            <tr><td>Jane Smith, President</td><td>2022</td><td>650,000</td><td>394,472</td><td>(502,049)</td><td>542,423</td></tr></table>
            """).Rows);

        Assert.Equal((542_423m, null, null, null), (row.Total, row.CashIncentive, row.PensionGrowth, row.OptionAwards));
    }

    /// <summary>Headings over five or more lines (Coca-Cola, Deere, AbbVie): their first words are lost.</summary>
    [Fact]
    public void Headings_printed_over_many_lines_are_still_recognised()
    {
        static string Line(string stock, string option, string plan, string pension, string other) =>
            $"<tr><td></td><td></td><td></td><td>{stock}</td><td>{option}</td><td>{plan}</td><td>{pension}</td><td>{other}</td><td></td></tr>";
        var row = Assert.Single(new SummaryCompensationTableParser().Parse($"""
            <p>Summary Compensation Table</p><table>
            {Line("", "", "", "Change in Pension", "")}{Line("", "", "Non-Equity", "Value and Deferred", "")}{Line("Stock", "SAR", "Incentive Plan", "Compensation", "All Other")}
            <tr><td></td><td></td><td>Salary</td><td>Awards</td><td>Awards</td><td>Compensation</td><td>Earnings</td><td>Compensation</td><td>Total</td></tr>
            <tr><td>Name and Principal Position</td><td>Year</td><td>($)</td><td>($)</td><td>($)</td><td>($)</td><td>($)</td><td>($)</td><td>($)</td></tr>
            <tr><td></td><td></td><td>($)</td><td>($)</td><td>($)</td><td>($)</td><td>($)</td><td>($)</td><td>($)</td></tr>
            <tr><td>Jane Smith, Chief Executive Officer</td><td>2025</td><td>1,000,000</td><td>3,000,000</td><td>2,000,000</td><td>1,500,000</td><td>400,000</td><td>100,000</td><td>8,000,000</td></tr></table>
            """).Rows);

        Assert.Equal((5_000_000m, 2_000_000m, 1_500_000m, 400_000m, true), (row.StockAwards, row.OptionAwards, row.CashIncentive, row.PensionGrowth, row.ComponentsVerified));
    }

    /// <summary>PepsiCo's $5.8M "Total for Annual and Long-Term Payouts" was read as the CEO's whole pay, $23.9M.</summary>
    [Fact]
    public void An_incentive_plans_own_total_is_not_the_total()
    {
        var row = Assert.Single(new SummaryCompensationTableParser().Parse("""
            <p>Summary Compensation Table</p><table>
            <tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>Stock Awards ($)</td><td>Subtotal for Annual Payouts ($)</td><td>Subtotal for Long-Term Payouts ($)</td>
                <td>Total for Annual and Long-Term Payouts ($)</td><td>All Other Compensation ($)</td><td>Total ($)</td></tr>
            <tr><td>Jane Smith, Chief Executive Officer</td><td>2025</td><td>1,804,615</td><td>11,550,008</td><td>3,136,000</td><td>2,635,000</td><td>5,771,000</td><td>652,355</td><td>19,777,978</td></tr></table>
            """).Rows);

        Assert.Equal((19_777_978m, 11_550_008m, 5_771_000m, true), (row.Total, row.StockAwards, row.CashIncentive, row.ComponentsVerified));
    }

    [Fact]
    public void Parts_are_stored_and_a_file_from_before_them_is_read_and_upgraded()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory().FullName, "test.db");
        var company = new Company { CompanyId = "AAA", Ticker = "AAA", Name = "A Inc", Exchange = "NYSE", Sector = "Other", Currency = "USD" };
        var home = new CompanyLocation { LocationId = "AAA-HQ", CompanyId = "AAA", Type = LocationType.Headquarters, Label = "HQ", Street = "1 Main St", City = "Lehi", State = "UT", PostalCode = "84043", Point = new GeoPoint(40.4, -111.9) };
        var year = new FinancialPeriod { CompanyId = "AAA", PeriodType = PeriodType.Annual, FiscalYear = 2025, Revenue = 10, NetIncome = 1 };
        var person = new Person { PersonId = "jane-smith", Name = "Jane Smith" };
        var pay = new ExecutiveCompensation { CompanyId = "AAA", PersonId = "jane-smith", ExecutiveName = "Jane Smith", Title = "CEO", Year = 2025, Salary = 200_000, StockAwards = 450_000, Other = 350_000, Total = 1_000_000,
            CashIncentive = 220_000, PensionGrowth = 0, OptionAwards = 150_000, OptionsExercised = 7_000_000, StockVested = 0 };
        SqliteDataStore.ReplaceMarket(path, "sec", new CompanyData([company], [home], [year], [pay], [person], new DataSetMetadata("1", new DateOnly(2026, 12, 27), false, DateTimeOffset.UtcNow)), new Dictionary<string, string> { ["data_version"] = "1" });

        var stored = Assert.Single(SqliteDataStore.Read(path, DateTimeOffset.UtcNow).Pay);
        Assert.Equal((220_000m, 0m, 150_000m, 7_000_000m, 0m), (stored.CashIncentive, stored.PensionGrowth, stored.OptionAwards, stored.OptionsExercised, stored.StockVested));

        using (var db = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "ALTER TABLE executive_compensation DROP COLUMN options_exercised; ALTER TABLE executive_compensation DROP COLUMN stock_vested; PRAGMA user_version = 7";
            cmd.ExecuteNonQuery();
        }
        for (var i = 0; i < 2; i++)
        {
            var old = Assert.Single(SqliteDataStore.Read(path, DateTimeOffset.UtcNow).Pay);
            Assert.Equal((1_000_000m, 220_000m, null, null), (old.Total, old.CashIncentive, old.OptionsExercised, old.StockVested));
            SqliteDataStore.Upgrade(path);   // the second time round it's read in the new layout
        }
    }
}
