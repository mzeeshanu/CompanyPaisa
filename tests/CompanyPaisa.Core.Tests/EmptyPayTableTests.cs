using CompanyPaisa.Importer.Compensation;

namespace CompanyPaisa.Core.Tests;

/// <summary>A pay table with no pay in it must come back with a reason: without one the whole import stopped (CP-206).</summary>
public class EmptyPayTableTests
{
    [Theory]
    [InlineData("Chief Executive Officer", "500,000", "20,000", "520,000")]   // pay, but no name we can read
    [InlineData("Jane Smith, Chief Executive Officer", "—", "—", "—")]        // a name, but no pay
    public void A_table_that_gives_no_ones_pay_gives_a_reason(string person, string salary, string other, string total)
    {
        var result = new SummaryCompensationTableParser().Parse($"""
            <p>Summary Compensation Table</p><table>
            <tr><td>Name and Principal Position</td><td>Year</td><td>Salary ($)</td><td>All Other Compensation ($)</td><td>Total ($)</td></tr>
            <tr><td>{person}</td><td>2025</td><td>{salary}</td><td>{other}</td><td>{total}</td></tr></table>
            """);

        Assert.Empty(result.Rows);
        Assert.NotEmpty(result.Warnings);
    }
}
