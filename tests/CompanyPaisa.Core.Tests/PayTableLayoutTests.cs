using CompanyPaisa.Importer.Compensation;

namespace CompanyPaisa.Core.Tests;

/// <summary>Summary Compensation Tables laid out in ways the reader used to miss, or filed under the wrong person (CP-189).</summary>
public class PayTableLayoutTests
{
    private static readonly string[] Header = ["Name and Principal Position", "Year", "Salary ($)", "Stock Awards ($)", "All Other Compensation ($)", "Total ($)"];

    private static string Table(string[] header, params string[][] rows) =>
        "<table>" + string.Concat(new[] { header }.Concat(rows).Select(r => "<tr>" + string.Concat(r.Select(c => $"<td>{c}</td>")) + "</tr>")) + "</table>";

    private static IReadOnlyList<CompRow> Read(string html) => new SummaryCompensationTableParser().Parse(html).Rows;

    private static List<string> Brief(string html) => Read(html).Select(r => $"{r.Name} {r.Year} {r.Total:0}").ToList();

    [Theory]
    [InlineData("2025", 2025)]
    [InlineData("2025 (1)", 2025)]
    [InlineData("Fiscal 2025", 2025)]
    [InlineData("FY25", 2025)]
    [InlineData("2025-26", 2026)]
    [InlineData("2025–2026", 2026)]
    [InlineData("December 31, 2025", 2025)]
    [InlineData("FYE 6/30/2026", 2026)]
    [InlineData("2025-31", null)]
    [InlineData("TP 2025", null)]
    [InlineData("25", null)]
    [InlineData("2,025", null)]
    public void Year_cells(string cell, int? year) => Assert.Equal(year, SummaryCompensationTableParser.YearOf(cell));

    [Fact]
    public void No_heading_over_the_names_and_each_name_on_a_line_of_its_own()
    {
        var html = Table(["Year", "Salary ($)", "Stock Awards ($)", "All Other Compensation ($)", "Total ($)"],
            ["Ann B. Carter Chief Executive Officer"], ["2025", "1,000,000", "2,000,000", "50,000", "3,050,000"], ["2024", "900,000", "1,000,000", "50,000", "1,950,000"],
            ["Dan E. Foster Chief Financial Officer"], ["2025", "500,000", "600,000", "10,000", "1,110,000"]);
        Assert.Equal(["Ann B. Carter 2025 3050000", "Ann B. Carter 2024 1950000", "Dan E. Foster 2025 1110000"], Brief(html));
    }

    [Theory]
    [InlineData("Period")]
    [InlineData("Years Covered")]
    [InlineData("")]
    public void Years_without_a_year_heading(string heading)
    {
        var html = Table(["Name and Principal Position", heading, .. Header[2..]],
            ["Ann B. Carter Chief Executive Officer", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"]);
        Assert.Equal(["Ann B. Carter 2025 3050000"], Brief(html));
    }

    [Fact]
    public void Years_stacked_in_one_cell_become_a_row_each()
    {
        var html = Table(Header,
            ["Ann B. Carter Chief Executive Officer", "2025<br>2024", "$1,000,000<br>$900,000", "2,000,000<br>1,000,000", "50,000 5<br>40,000", "3,050,000<br>1,940,000"],
            ["Dan E. Foster Chief Financial Officer", "2025<br>2024", "500,000<br>400,000", "600,000<br>-", "10,000<br>10,000", "1,110,000<br>410,000"]);
        Assert.Equal(["Ann B. Carter 2025 3050000", "Ann B. Carter 2024 1940000", "Dan E. Foster 2025 1110000", "Dan E. Foster 2024 410000"], Brief(html));
        Assert.All(Read(html), r => Assert.True(r.ComponentsVerified));
    }

    [Fact]
    public void Stacked_column_with_a_gap_keeps_the_total_and_the_person()
    {
        // Packaging Corp: one amount missing. The next person's pay used to land on the first.
        var html = Table(Header,
            ["Ann B. Carter Chief Executive Officer", "2025<br>2024", "1,000,000<br>900,000", "2,000,000<br>1,000,000", "50,000", "3,050,000<br>1,900,000"],
            ["Dan E. Foster Chief Financial Officer", "2025<br>2024", "500,000<br>400,000", "600,000<br>500,000", "10,000<br>10,000", "1,110,000<br>910,000"]);
        Assert.Equal(["Ann B. Carter 2025 3050000", "Ann B. Carter 2024 1900000", "Dan E. Foster 2025 1110000", "Dan E. Foster 2024 910000"], Brief(html));
        Assert.Equal(50_000, Read(html)[0].Other);
    }

    [Fact]
    public void Person_whose_name_cannot_be_told_is_left_out_not_merged_into_the_one_above()
    {
        var html = Table(Header,
            ["Ann B. Carter Chief Executive Officer", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"],
            ["", "2024", "900,000", "1,000,000", "50,000", "1,950,000"],
            ["Mr. Vann Vice President", "2025", "300,000", "100,000", "10,000", "410,000"],
            ["", "2024", "200,000", "100,000", "10,000", "310,000"],
            ["Dan E. Foster Chief Financial Officer", "2025", "500,000", "600,000", "10,000", "1,110,000"]);
        var result = new SummaryCompensationTableParser().Parse(html);
        Assert.Equal(["Ann B. Carter 2025 3050000", "Ann B. Carter 2024 1950000", "Dan E. Foster 2025 1110000"], result.Rows.Select(r => $"{r.Name} {r.Year} {r.Total:0}"));
        Assert.Contains(result.Warnings, w => w.Contains("Mr. Vann"));
    }

    [Fact]
    public void Unreadable_first_person_does_not_shift_everyone_down_by_one()
    {
        var html = Table(Header,
            ["Chief Executive 007", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"],
            ["", "2024", "900,000", "1,000,000", "50,000", "1,950,000"],
            ["Dan E. Foster Chief Financial Officer", "2025", "500,000", "600,000", "10,000", "1,110,000"],
            ["", "2024", "400,000", "500,000", "10,000", "910,000"]);
        Assert.Equal(["Dan E. Foster 2025 1110000", "Dan E. Foster 2024 910000"], Brief(html));
    }

    [Fact]
    public void Oldest_year_first()
    {
        var html = Table(Header,
            ["Ann B. Carter", "2024", "900,000", "1,000,000", "50,000", "1,950,000"],
            ["Chief Executive Officer", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"],
            ["Dan E. Foster", "2024", "400,000", "500,000", "10,000", "910,000"],
            ["Chief Financial Officer", "2025", "500,000", "600,000", "10,000", "1,110,000"]);
        Assert.Equal(["Ann B. Carter 2024 1950000", "Ann B. Carter 2025 3050000", "Dan E. Foster 2024 910000", "Dan E. Foster 2025 1110000"], Brief(html));
        Assert.Equal("Chief Financial Officer", Read(html)[^1].Title);
    }

    [Theory]
    [InlineData("Karalyn Yearout Chief Talent Officer", "Karalyn Yearout")]                 // "Year" inside a name
    [InlineData(". Phillips S. Baker, Jr. President and CEO", "Phillips S. Baker, Jr.")]
    [InlineData("Pearson, Mark Chief Executive Officer", "Mark Pearson")]
    [InlineData("Choi, Brian J. CEO*", "Brian J. Choi")]
    [InlineData("George Kurian (5a, 5b) Chief Executive Officer", "George Kurian")]
    [InlineData("H. C. Schippers (retired 6/2/25) President", "H. C. Schippers")]
    [InlineData("Paul C. Burns VP of Strategy", "Paul C. Burns")]
    [InlineData("Dallas B. Tanner (Chief Executive Officer)", "Dallas B. Tanner")]
    [InlineData("Aart J. de Geus Executive Chair", "Aart J. de Geus")]
    public void Names(string cell, string name)
    {
        var html = Table(Header, [cell, "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"]);
        Assert.Equal(name, Assert.Single(Read(html)).Name);
    }

    [Fact]
    public void Surname_only_takes_the_full_name_from_the_rest_of_the_proxy()
    {
        // The space after "Mr." is often a &nbsp; in the source.
        var html = "<p>Dan L. Batrack has led the company since 2005. Dan L. Batrack joined in 1980.</p>" +
                   Table(Header, ["Mr.&#160;Batrack Chairman, CEO and President", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"]);
        Assert.Equal("Dan L. Batrack", Assert.Single(Read(html)).Name);
    }

    [Fact]
    public void Transition_period_row_gives_its_name_but_no_pay()
    {
        var html = Table(Header,
            ["Ann B. Carter", "TP 2025", "250,000", "-", "10,000", "260,000"],
            ["Chief Executive Officer", "2024", "900,000", "1,000,000", "50,000", "1,950,000"]);
        Assert.Equal(["Ann B. Carter 2024 1950000"], Brief(html));
    }

    [Fact]
    public void Old_windows_dash_is_a_zero()
    {
        var html = Table(Header, ["Ann B. Carter Chief Executive Officer", "2025", "1,000,000", "&#151;", "50,000", "1,050,000"]);
        var row = Assert.Single(Read(html));
        Assert.Equal((0m, 1_050_000m, true), (row.StockAwards, row.Total, row.ComponentsVerified));
    }

    [Fact]
    public void Table_of_targets_is_not_pay()
    {
        var html = Table([.. Header[..5], "Total Target Compensation"], ["Ann B. Carter Chief Executive Officer", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"]);
        Assert.Empty(Read(html));
    }

    [Fact]
    public void Headings_in_one_table_and_people_in_the_next()
    {
        var html = Table(Header) + "<p></p>" + Table(["Ann B. Carter Chief Executive Officer", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"],
            ["", "2024", "900,000", "1,000,000", "50,000", "1,950,000"]);
        Assert.Equal(["Ann B. Carter 2025 3050000", "Ann B. Carter 2024 1950000"], Brief(html));
    }

    [Fact]
    public void Table_inside_a_layout_table()
    {
        var html = "<table><tr><td><p>Summary</p>" + Table(Header, ["Ann B. Carter Chief Executive Officer", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"]) + "</td></tr></table>";
        Assert.Equal(["Ann B. Carter 2025 3050000"], Brief(html));
    }

    [Fact]
    public void Headings_in_small_capitals()
    {
        string Small(string word) => $"<font>{word[0]}</font><font>{word[1..].ToUpperInvariant()}</font>";
        var html = Table([Small("Name") + " AND " + Small("Principal") + " " + Small("Position"), Small("Year"), Small("Salary"), Small("Stock") + " " + Small("Awards"),
            Small("All") + " " + Small("Other") + " " + Small("Compensation"), Small("Total") + " ($)"],
            ["Ann B. Carter Chief Executive Officer", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"]);
        var row = Assert.Single(Read(html));
        Assert.Equal((2_000_000m, 3_050_000m, true), (row.StockAwards, row.Total, row.ComponentsVerified));
    }

    [Fact]
    public void Name_broken_over_two_rows()
    {
        var html = Table(Header,
            ["Charles E.", "2025", "1,000,000", "2,000,000", "50,000", "3,050,000"],
            ["McLaughlin Chief Financial Officer", "2024", "900,000", "1,000,000", "50,000", "1,950,000"]);
        Assert.All(Read(html), r => Assert.Equal(("Charles E. McLaughlin", "Chief Financial Officer"), (r.Name, r.Title)));
    }

    [Fact]
    public void Picture_with_hidden_text_and_the_title_before_the_years()
    {
        var html = "<img src=\"p.jpg\"/><span>52 Proxy Statement Name and Principal Position Fiscal Year Salary ($) Bonus ($)(a) Stock Awards ($)(b) All Other Compensation ($)(d) Total ($) " +
                   "Joshua J. Viets Executive Vice President 2025 599,004 &#8211; 3,854,150 41,516 4,494,670 2024 581,538 &#8211; 3,090,151 30,272 3,701,961 " +
                   "Daniel F. Turco(e) General Counsel 2025 413,783 875,000 3,232,442 400,049 4,921,274 2024 1 2 3 4 5 (a) Notes.</span>";
        Assert.Equal(["Joshua J. Viets 2025 4494670", "Joshua J. Viets 2024 3701961", "Daniel F. Turco 2025 4921274"], Brief(html));
    }

    [Theory]
    [InlineData("<p>Merger proxy.</p>", SummaryCompensationTableParser.NoTable)]
    [InlineData("<p>Summary&#160;<b>Compensation</b> Table</p><img src='t.jpg'>", SummaryCompensationTableParser.NotReadable)]
    public void Says_whether_there_was_a_table_to_read(string html, string warning) =>
        Assert.Equal([warning], new SummaryCompensationTableParser().Parse(html).Warnings);
}
