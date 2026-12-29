using CompanyPaisa.Contracts;
using CompanyPaisa.Importer;
using CompanyPaisa.Importer.Compensation;
using CompanyPaisa.Importer.Sec;
using Microsoft.Extensions.Logging.Abstractions;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-199: what executives received from equity, from tables laid out as real proxies print them.</summary>
public class EquityReceivedTests
{
    private const string Heads = "<tr><td>Name</td><td>Number of Shares Acquired on Exercise (#)</td><td>Value Realized on Exercise ($)</td><td>Number of Shares Acquired on Vesting (#)</td><td>Value Realized on Vesting ($)(1)</td></tr>";
    private static string Row(params string[] cells) => $"<tr>{string.Concat(cells.Select(c => $"<td>{c}</td>"))}</tr>";
    private static IReadOnlyList<EquityReceived> Read(string rows, params string[] people) => EquityReceivedReader.Read($"<table>{rows}</table>", people);
    private static (decimal?, decimal?) One(string rows, string person = "Jane Smith") => Assert.Single(Read(rows, person)) is var r ? (r.OptionsExercised, r.StockVested) : default;

    [Fact]
    public void Options_used_and_shares_vested_are_read_by_person()
    {
        var read = Read(Heads + Row("William L. Meaney", "829,506", "49,136,789", "561,958", "56,707,744") + Row("Barry Hytinen (2)", "—", "—", "163,576", "16,506,618") + Row("John Doe, Former Chief Financial Officer", "1", "2", "3", "4") + Row("Mr. Roe", "1", "2", "3", "4"),
            "William L. Meaney", "Barry Hytinen");

        Assert.Equal([new("William L. Meaney", 49_136_789, 56_707_744), new("Barry Hytinen", 0, 16_506_618)], read);
    }

    [Fact]
    public void The_dollar_sign_in_a_cell_of_its_own_and_a_group_heading()
    {
        const string rows = """
            <tr><td></td><td colspan="4">Option Awards</td><td colspan="4">Stock Awards</td></tr>
            <tr><td></td><td colspan="2">Number of shares (#)</td><td colspan="2">Value realized ($)</td><td colspan="2">Number of shares (#)</td><td colspan="2">Value realized ($)</td></tr>
            <tr><td>Mr. Smith</td><td></td><td>7,306</td><td>$</td><td>506,744</td><td></td><td>57,779</td><td>$</td><td>5,830,541</td></tr>
            """;
        Assert.Equal((506_744m, 5_830_541m), One(rows));
    }

    [Fact]
    public void A_column_left_out_or_a_cell_left_blank_means_nothing()
    {
        Assert.Equal((0m, 4_777_059m), One(Row("Name", "Number of Shares Acquired on Vesting (#)", "Value Realized on Vesting ($)") + Row("Jane Smith", "309,395", "4,777,059")));
        Assert.Equal((0m, 958_763m), One(Heads + Row("Jane Smith", "", "", "14,000", "958,763")));
    }

    [Fact]
    public void Words_that_cannot_be_read_as_an_amount_leave_it_unknown() =>
        Assert.Equal((null, 958_763m), One(Heads + Row("Jane Smith", "see note", "see note", "14,000", "958,763")));

    [Fact]
    public void Several_awards_are_added_up_and_their_printed_total_is_not_counted_again()
    {
        // CorVel: one row per option used. Then Zillow: the name on a line of its own, a row per class of share.
        Assert.Equal((911_545m, 0m), One(Heads + Row("Jane Smith", "6,400", "659,328", "-", "-") + Row("President and CEO", "3,999", "252,217", "-", "-")));
        Assert.Equal((0m, 3_099_333m), One(Heads + Row("Jane Smith", "", "", "", "") + Row("Class C Capital", "-", "-", "73,932", "3,099,333") + Row("Class A Common", "-", "-", "-", "-")));
        Assert.Equal((0m, 300m), One(Heads + Row("Jane Smith", "-", "-", "", "") + Row("RSUs", "-", "-", "10", "100") + Row("PSUs", "-", "-", "20", "200") + Row("Total", "-", "-", "30", "300")));
        Assert.Equal((0m, 300m), One(Heads + Row("Jane Smith", "-", "-", "10 20 30", "100 200 300")));
    }

    [Fact]
    public void Options_and_shares_in_two_tables_are_put_together() =>
        Assert.Equal(new EquityReceived("Jane Smith", 500, 900), Assert.Single(EquityReceivedReader.Read(
            $"<table>{Row("Name", "Shares Acquired on Exercise", "Value Realized on Exercise ($)")}{Row("Jane Smith", "5", "500")}</table><table>{Row("Name", "Shares Acquired on Vesting", "Value Realized on Vesting ($)")}{Row("Jane Smith", "9", "900")}</table>", ["Jane Smith"])));

    [Fact]
    public void A_table_continued_on_the_next_page_is_read_to_its_end_and_details_of_one_kind_are_not_preferred()
    {
        var page = $"<table>{Heads}{Row("Jane Smith", "5", "500", "9", "900")}</table>";
        Assert.Equal([new("Jane Smith", 500, 900), new("Bob Jones", 0, 70)], EquityReceivedReader.Read(page + $"<table>{Heads}{Row("Bob Jones", "-", "-", "7", "70")}</table>", ["Jane Smith", "Bob Jones"]));
        var details = $"<table>{Row("Name", "Shares Acquired on Vesting", "Value Realized on Vesting ($)")}{Row("Jane Smith", "9", "900")}{Row("Bob Jones", "7", "70")}</table>";
        Assert.Equal([new("Jane Smith", 500, 900)], EquityReceivedReader.Read(details + page, ["Jane Smith", "Bob Jones"]));
    }

    [Fact]
    public void Other_tables_about_equity_are_left_alone()
    {
        // Winmark, Seven Hills, InterDigital; then a table of new grants.
        Assert.Empty(Read(Row("Name", "Grant Date", "Number of Shares of Stock (#)", "Value of Stock Awards ($)") + Row("Jane Smith", "4/7/2025", "5,055", "45,950"), "Jane Smith"));
        Assert.Empty(Read(Row("Name", "Unexercisable Option Shares (#)", "Option Exercise Price ($)", "Value Realized Upon Acceleration ($)") + Row("Jane Smith", "1,000", "164.84", "70,990"), "Jane Smith"));
        Assert.Empty(Read(Row("Name", "Number of Shares Vested Upon Termination Event (#)", "Value Realized on Termination Event ($)") + Row("Jane Smith", "5,055", "45,950"), "Jane Smith"));
        Assert.Empty(Read(Row("Name", "401(k) Plan ($)", "Value of Vested Relocation Received ($)") + Row("Jane Smith", "8,598", "3,151,873"), "Jane Smith"));
    }

    [Fact]
    public void Names_are_matched_the_way_people_are_written()
    {
        Assert.Equal((0m, 1m), One(Heads + Row("Mr. Cook", "-", "-", "1", "1"), "Timothy D. Cook"));
        Assert.Equal((0m, 1m), One(Heads + Row("Max Broden", "-", "-", "1", "1"), "Max K. Brodén, Jr."));
        Assert.Equal((0m, 1m), One(Heads + Row("Susan R. Salka", "-", "-", "1", "1"), "Susan R. Salka PEO"));
        // Liberty Energy: the heading "Stock Awards" isn't Michael Stock.
        Assert.Equal((0m, 2_123_139m), One("<tr><td>Name</td><td colspan=\"2\">Stock Awards</td></tr>" + Row("", "Shares Acquired on Vesting (#)", "Value Realized on Vesting ($)") + Row("Michael Stock", "137,509", "2,123,139"), "Michael Stock"));
        // Two people of one surname, told apart by the first name or not at all.
        Assert.Equal([new("Keith Bentley", 0, 5)], Read(Heads + Row("Keith Bentley", "-", "-", "1", "5"), "Greg Bentley", "Keith Bentley"));
        Assert.Empty(Read(Heads + Row("Mr. Bentley", "-", "-", "1", "5"), "Greg Bentley", "Keith Bentley"));
    }

    [Fact]
    public void Market_value_shares_are_shares_and_a_value_of_cents_a_share_is_not_believed()
    {
        Assert.Equal((0m, 685_470m), One(Row("Name", "Number of Book Value Shares Acquired on Vesting", "Number of Market Value Shares Acquired on Vesting", "Value Realized on Full Vesting (2)") + Row("Jane Smith", "9,414", "5,536", "685,470")));
        Assert.Empty(Read(Heads + Row("Jane Smith", "-", "-", "285,206", "8,637"), "Jane Smith"));
    }

    [Fact]
    public void A_long_note_in_brackets_does_not_stall_the_reader()
    {
        var note = "(a b c d e f " + string.Join(" ", Enumerable.Repeat("a", 200)) + " and more";
        var read = Task.Run(() => One(Heads + Row("Jane Smith " + note, "-", "-", "1", "7")));
        Assert.True(read.Wait(TimeSpan.FromSeconds(5)));
        Assert.Equal((0m, 7m), read.Result);
    }

    [Fact]
    public void A_grant_date_beside_each_award_is_fine() => Assert.Equal((0m, 654_432m), One(
        Row("Name", "Grant Date", "Shares Acquired on Exercise", "Value Realized on Exercise", "Shares Acquired on Vesting", "Value Realized on Vesting") +
        Row("Jane Smith", "2/28/2022", "", "", "6,620", "287,232") + Row("", "February 22, 2021", "", "", "10,951", "367,200")));

    [Fact]
    public void Thousands_are_scaled_and_a_point_typed_for_a_comma_is_a_comma()
    {
        Assert.Equal((0m, 4_777_000m), One(Row("Name", "Shares Acquired on Vesting (#)", "Value Realized on Vesting ($000)") + Row("Jane Smith", "309", "4,777")));
        Assert.Equal((0m, 78_940m), One(Heads + Row("Jane Smith", "-", "-", "7,333", "78.940")));
    }

    /// <summary>Through the import itself: each proxy gives what was received in its newest year, and the total paid stays as it was.</summary>
    [Fact]
    public async Task Each_proxy_fills_in_its_own_newest_year()
    {
        static string Proxy(int year, string vested) => $"""
            <table><tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>Bonus ($)</td><td>Stock Awards ($)</td><td>All Other Compensation ($)</td><td>Total ($)</td></tr>
            {Row("Jane Smith, Chief Executive Officer", $"{year}", "500,000", "0", "400,000", "10,000", "910,000")}{Row("", $"{year - 1}", "500,000", "0", "400,000", "10,000", "910,000")}{Row("", $"{year - 2}", "500,000", "0", "400,000", "10,000", "910,000")}</table>
            <table>{Heads}{Row("Jane Smith", "-", "-", "10,000", vested)}</table>
            """;
        var files = new Files(new() { ["a.htm"] = Proxy(2025, "777,000"), ["b.htm"] = Proxy(2024, "555,000") });
        var options = Microsoft.Extensions.Options.Options.Create(new ImporterOptions());
        var edgar = new EdgarService(files, options, null!, NullLogger<EdgarService>.Instance);
        var import = new ImportPipeline(edgar, null!, new SummaryCompensationTableParser(), null!, files, null!, null!, options, null!, NullLogger<ImportPipeline>.Instance);

        var pay = await import.ReadExecutivePayAsync(new(1, "Test Co", ["TEST"], ["NYSE"], null, "", null, null, null, [new("DEF 14A", new(2026, 4, 1), "1-26-1", "a.htm"), new("DEF 14A", new(2025, 4, 1), "1-25-1", "b.htm")]), "TEST", 2020, CancellationToken.None);

        Assert.Equal([(2022, null, 910_000), (2023, null, 910_000), (2024, 555_000, 910_000), (2025, 777_000, 910_000)],
            pay.Rows.OrderBy(r => r.Year).Select(r => (r.Year, r.StockVested, r.Total)).ToList<(int, decimal?, decimal)>());
    }

    private sealed class Files(Dictionary<string, string> files) : ISecClient
    {
        public Task<string?> GetStringAsync(string url, CachePolicy policy, CancellationToken ct = default) => Task.FromResult(files.GetValueOrDefault(url[(url.LastIndexOf('/') + 1)..]));
        public Task<byte[]?> GetBytesAsync(string url, CachePolicy policy, CancellationToken ct = default) => Task.FromResult<byte[]?>(null);
        public int NetworkRequests => 0;
    }
}
