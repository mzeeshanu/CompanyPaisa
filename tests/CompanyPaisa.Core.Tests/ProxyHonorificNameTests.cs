using CompanyPaisa.Core.Services;
using CompanyPaisa.Importer.Compensation;

namespace CompanyPaisa.Core.Tests;

public sealed class ProxyHonorificNameTests
{
    [Fact]
    public void Resolves_Mr_Surname_Rows_From_Proxy_Named_Executive_List()
    {
        const string html = """
            <html><body>
              <p>Our Named Executive Officers for fiscal 2020 were:
                 Darin Harris, Chief Executive Officer;
                 Lenny Comma, Former Chairman and Chief Executive Officer;
                 and Dawn Hooper, Interim Principal Financial Officer.</p>
              <table>
                <tr>
                  <th>Name and Principal Position</th><th>Year</th><th>Salary ($)</th><th>Bonus ($)</th>
                  <th>Stock Awards ($)</th><th>All Other Compensation ($)</th><th>Total ($)</th>
                </tr>
                <tr>
                  <td>Mr. Harris<br/>Chief Executive Officer</td><td>2020</td><td>245,192</td><td>0</td>
                  <td>1,115,000</td><td>9,748</td><td>1,369,940</td>
                </tr>
                <tr>
                  <td>Mr. Comma<br/>Former CEO</td><td>2019</td><td>1,000,000</td><td>0</td>
                  <td>2,000,000</td><td>100,000</td><td>3,100,000</td>
                </tr>
                <tr>
                  <td>Ms. Hooper<br/>Interim CFO</td><td>2020</td><td>320,000</td><td>50,000</td>
                  <td>150,000</td><td>12,000</td><td>532,000</td>
                </tr>
              </table>
            </body></html>
            """;

        var parser = new SummaryCompensationTableParser();
        var result = parser.Parse(html);

        Assert.Equal(3, result.Rows.Count);
        var harris = Assert.Single(result.Rows, r => r.Name == "Darin Harris");
        Assert.Equal(1_369_940m, harris.Total);
        Assert.Equal(2020, harris.Year);

        var comma = Assert.Single(result.Rows, r => r.Name == "Lenny Comma");
        Assert.Equal(3_100_000m, comma.Total);

        var hooper = Assert.Single(result.Rows, r => r.Name == "Dawn Hooper");
        Assert.Equal(532_000m, hooper.Total);
    }

    [Fact]
    public void Does_Not_Guess_When_Two_Executives_Share_A_Surname()
    {
        const string html = """
            <html><body>
              <p>John Smith, Chief Executive Officer, and Jane Smith, Chief Financial Officer. Mr. Smith served all year.</p>
            </body></html>
            """;

        var map = SummaryCompensationTableParser.ExtractNamedExecutivesBySurname(html);
        Assert.DoesNotContain("Smith", map.Keys);
    }

    [Theory]
    [InlineData("72, President and Principal Executive Officer (PEO)", "President and Principal Executive Officer (PEO)")]
    [InlineData("58, Treasurer, Chief Financial Officer, and Principal Financial Officer Bank", "Treasurer, Chief Financial Officer, and Principal Financial Officer Bank")]
    [InlineData("Kenza B. Nelson 46, Senior Vice President General Counsel", "Senior Vice President General Counsel")]
    [InlineData("45, Former Treasurer and Principal Financial Officer", "Former Treasurer and Principal Financial Officer")]
    public void Strips_Leading_Age_And_Name_With_Age_From_Executive_Titles(string raw, string expected)
    {
        Assert.Equal(expected, ExecutiveTitles.Clean(raw));
    }
}
