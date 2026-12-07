using CompanyPaisa.Extraction;
using static CompanyPaisa.Audit.Tests.Make;

namespace CompanyPaisa.Audit.Tests;

public class VerdictPolicyTests
{
    private readonly VerdictPolicy _policy = new();

    [Theory]
    [InlineData(1000, 1004, true)]      // within 0.5%
    [InlineData(1000, 1010, false)]
    [InlineData(5, 6, true)]            // one unit of rounding
    [InlineData(-1000, -1004, true)]
    public void Agree_is_half_a_percent_of_the_larger_plus_one(decimal a, decimal b, bool agree) =>
        Assert.Equal(agree, VerdictPolicy.Agree(a, b));

    [Fact]
    public void Reader_B_alone_verifies_the_statement_as_printed()
    {
        var f = _policy.Judge(Case(100, [E("B", 100), E("A", 90), E("C", 90)]))!;
        Assert.Equal(Verdict.Verified, f.Verdict);
        Assert.Equal(["B"], f.Support);
    }

    [Fact]
    public void Two_readers_without_B_verify()
    {
        var f = _policy.Judge(Case(100, [E("A", 100), E("D", 100), E("B", 90)]))!;
        Assert.Equal(Verdict.Verified, f.Verdict);
        Assert.Equal(["A", "D"], f.Support);
    }

    [Fact]
    public void A_restated_year_is_verified_by_the_later_filing()
    {
        var f = _policy.Judge(Case(110, [E("B", 100), E("A", 100), E("B", 110, own: false, accession: "0000000001-27-000001", filedYear: 2027)]))!;
        Assert.Equal(Verdict.Verified, f.Verdict);
        Assert.Equal("0000000001-27-000001", f.Source!.Accession);
    }

    [Theory]
    [InlineData(105, Verdict.Differs)]
    [InlineData(150, Verdict.Ballooned)]
    [InlineData(50, Verdict.Shrunk)]
    public void A_gap_from_two_agreeing_readers_is_measured(decimal ours, Verdict expected)
    {
        var f = _policy.Judge(Case(ours, [E("A", 100), E("B", 100), E("C", 100)]))!;
        Assert.Equal(expected, f.Verdict);
        Assert.Equal(100, f.Filed);
        Assert.Equal(["A", "B", "C"], f.Support);
    }

    [Fact]
    public void Ours_on_a_line_no_reader_took_as_headline_is_another_line_when_the_readers_disagree()
    {
        var f = _policy.Judge(Case(80, [E("A", 100), E("B", 120), E("A", 80, headline: false, concept: "us-gaap:InterestIncome", label: null)]))!;
        Assert.Equal(Verdict.OtherLine, f.Verdict);
        Assert.Contains("us-gaap:InterestIncome", f.Causes.Single());
    }

    [Fact]
    public void A_gap_from_agreeing_readers_wins_over_another_line()
    {
        // Mastercard 2020: ours is revenue before rebates ($23.6bn), every reader the net revenue ($15.3bn).
        var f = _policy.Judge(Case(236, [E("A", 153), E("B", 153), E("B", 236, headline: false, concept: "us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax")]))!;
        Assert.Equal(Verdict.Ballooned, f.Verdict);
        Assert.Equal(153, f.Filed);
        Assert.Contains("RevenueFromContractWithCustomerExcludingAssessedTax", f.Causes.Single());
    }

    [Fact]
    public void Readers_that_disagree_with_each_other_and_with_ours_are_disputed()
    {
        var f = _policy.Judge(Case(50, [E("A", 100), E("C", 120)]))!;
        Assert.Equal(Verdict.Disputed, f.Verdict);
    }

    [Fact]
    public void A_revenue_of_zero_is_a_year_without_sales_when_the_year_has_net_income()
    {
        var f = _policy.Judge(Case(0, [], otherMeasure: true))!;
        Assert.Equal(Verdict.Verified, f.Verdict);
        Assert.Equal([VerdictPolicy.NoSalesNote], f.Causes);
    }

    [Theory]
    [InlineData(true, Verdict.Unsupported)]
    [InlineData(false, Verdict.NotCovered)]
    public void A_figure_no_reading_supports_depends_on_the_archive_covering_the_year(bool covered, Verdict expected) =>
        Assert.Equal(expected, _policy.Judge(Case(100, [], covered: covered, otherMeasure: false))!.Verdict);

    [Fact]
    public void Missing_needs_two_agreeing_readers_and_a_covered_year()
    {
        Assert.Equal(Verdict.Missing, _policy.Judge(Case(null, [E("A", 100), E("D", 100)]))!.Verdict);
        Assert.Null(_policy.Judge(Case(null, [E("A", 100)])));
        Assert.Null(_policy.Judge(Case(null, [E("A", 100), E("D", 100)], covered: false)));
    }

    [Fact]
    public void Cite_prefers_the_filings_own_year_then_reader_B()
    {
        var comparative = E("B", 100, own: false, accession: "late", filedYear: 2026);
        var own = E("A", 100, accession: "own");
        var ownB = E("B", 100, accession: "ownB");
        Assert.Same(own, VerdictPolicy.Cite([comparative, own]));
        Assert.Same(ownB, VerdictPolicy.Cite([comparative, own, ownB]));
    }

    [Fact]
    public void Net_income_is_judged_the_same_way()
    {
        var f = _policy.Judge(Case(-40, [E("A", -40, concept: "us-gaap:NetIncomeLoss"), E("C", -40, concept: "us-gaap:NetIncomeLoss")], Measure.NetIncome))!;
        Assert.Equal(Verdict.Verified, f.Verdict);
    }
}
