using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Features.ShareTax;

namespace CompanyPaisa.Core.Tests;

/// <summary>Tax on the same amount in cash or in shares (CP-201), against amounts the tax authorities print themselves.</summary>
public class ShareTaxTests
{
    private static readonly TaxRules Rules = TaxRules.Current;
    private static decimal Bracket(string state, decimal income) => TaxRules.ByBracket(Rules.State(state)!.Brackets, income);
    private static ShareTaxResponse Compare(decimal amount, decimal otherCash = 0, string? state = null, decimal before = 0, decimal after = 0) =>
        CompareShareTaxHandler.Compare(new(amount, otherCash, state, before, after), Rules);

    [Theory]   // IRS Rev. Proc. 2025-32, table 3: the tax at the start of each bracket
    [InlineData(12_400, 1_240)]
    [InlineData(50_400, 5_800)]
    [InlineData(105_700, 17_966)]
    [InlineData(201_775, 41_024)]
    [InlineData(256_225, 58_448)]
    [InlineData(640_600, 192_979.25)]
    public void Federal_brackets_give_the_irs_table(decimal taxable, decimal tax) =>
        Assert.Equal(tax, TaxRules.ByBracket(Rules.Federal.Brackets, taxable));

    [Fact]
    public void Pay_also_carries_social_security_up_to_its_limit_and_medicare()
    {
        // Above every limit each extra dollar costs 37% + 1.45% + 0.9%.
        Assert.Equal(39_350, Rules.Federal.OnPay(1_100_000) - Rules.Federal.OnPay(1_000_000));
        // Below them: 10% after the deduction, 6.2% and 1.45%.
        Assert.Equal(1_000 + 26_100 * 0.0765m, Rules.Federal.OnPay(26_100));
    }

    [Theory]
    [InlineData("NJ", 2_000_000, 182_073.75)]     // rate schedule, step 3: 10.75% less $32,926.25
    [InlineData("NJ", 80_000, 2_969.75)]          // 6.37% less $2,126.25
    [InlineData("VA", 17_000, 720)]
    [InlineData("CA", 742_953, 72_219.83)]        // EDD 2026 table 5: $79,441.81 at 1.1 times the rates
    [InlineData("CA", 1_000_000, 103_836.61)]     // $114,220.27 / 1.1
    public void State_brackets_give_the_states_own_tables(string state, decimal income, decimal tax) =>
        Assert.InRange(Bracket(state, income) - tax, -0.06m, 0.06m);

    [Theory]   // New York IT-2105-I for 2026, single: the rate table, and the computation worksheets with their printed amounts
    [InlineData(100_000, 5_332.65)]                         // below $107,650: the table alone
    [InlineData(160_000, 9_440)]                            // worksheet 7: 5.9% of everything
    [InlineData(500_000, 34_250)]                           // worksheet 8: table + 567 + 2,047 = 6.85% of everything
    [InlineData(240_400, 12_141 + 1_712.5 + 567 + 1_023.5)] // half way through the $50,000
    [InlineData(2_000_000, 193_000)]                        // worksheet 9: + 2,614 + 30,172 = 9.65%
    [InlineData(6_000_000, 618_000)]                        // worksheet 10: + 32,786 + 32,500 = 10.3%
    [InlineData(26_000_000, 2_834_000)]                     // worksheet 11: 10.9% of everything
    public void New_york_takes_back_the_lower_rates(decimal income, decimal tax) =>
        Assert.InRange(Rules.State("NY")!.OnPay(income) - tax, -1.5m, 1.5m);   // New York rounds its printed amounts

    [Fact]
    public void A_gain_is_taxed_on_top_of_pay_and_washington_has_its_own_tax_on_it()
    {
        Assert.Equal(23_800, Rules.Federal.OnGain(1_000_000, 100_000));              // 20% and 3.8%
        Assert.Equal(0, Rules.Federal.OnGain(20_000, 10_000));                       // within the 0% band
        Assert.Equal(0, Rules.Federal.OnGain(0, 16_100 + 49_450));                   // the deduction covers what pay didn't use
        Assert.Equal(0, Rules.Federal.OnGain(1_000_000, -5));
        Assert.Equal(0, Rules.State("WA")!.OnPay(1_000_000));
        Assert.Equal(0, Rules.State("WA")!.OnGain(1_000_000, 290_000));
        Assert.Equal(70_000 + 9_900, Rules.State("WA")!.OnGain(0, 1_390_000));       // 7% of the first million, 9.9% above
        Assert.Equal(4_450, Rules.State("UT")!.OnGain(500_000, 100_000));
        Assert.Equal(9_000, Rules.State("MA")!.OnGain(2_000_000, 100_000));
    }

    [Fact]
    public void Shares_are_taxed_like_cash_when_received_and_only_a_later_rise_as_a_gain()
    {
        var same = Compare(1_000_000, 1_000_000, "TX");
        Assert.Equal((393_500, 606_500), (same.Cash.Tax, same.Cash.Kept));
        Assert.Equal(same.Cash, same.Received);                                       // no saving on the day
        Assert.Equal((0, 606_500), (same.Sold.Gain, same.Sold.Kept));

        var up = Compare(1_000_000, 1_000_000, "TX", before: 1, after: 0.5m);
        Assert.Equal((2_000_000, 787_000), (up.Received.Value, up.Received.Tax));
        Assert.Equal((606_500, 144_347), (up.Sold.Gain, up.Sold.Tax));                // 23.8%
        Assert.Equal(1_213_000 + 606_500 - 144_347, up.Sold.Kept);

        var down = Compare(1_000_000, 1_000_000, after: -0.5m);
        Assert.Equal((-303_250, 0, 303_250), (down.Sold.Gain, down.Sold.Tax, down.Sold.Kept));
        Assert.Null(down.State);
    }

    [Fact]
    public void Every_state_names_its_source_and_its_brackets_rise()
    {
        Assert.Equal(14, Rules.States.Count);
        Assert.Equal(["California", "Colorado", "Florida"], Compare(1).States.Take(3).Select(s => s.Name));
        foreach (var s in Rules.States)
        {
            Assert.All(s.Sources, x => Assert.StartsWith("https://", x.Url));
            Assert.NotEmpty(s.Sources);
            Assert.Equal(s.Brackets.Select(b => b[0]).Order(), s.Brackets.Select(b => b[0]));
            Assert.All(s.Brackets, b => Assert.InRange(b[1], 0.01m, 0.14m));
            var steps = Enumerable.Range(1, 400).Select(i => s.OnPay(i * 100_000m)).ToList();
            Assert.Equal(steps.Order(), steps);                                       // more pay is never less tax
        }
    }

    [Fact]
    public void What_cannot_be_worked_out_is_refused()
    {
        var v = new CompareShareTaxValidator();
        Assert.Empty(v.Validate(new(1_000, 0, "ut")));
        foreach (var bad in new CompareShareTaxQuery[] { new(0), new(1, -1), new(1, 0, "OH"), new(1, 0, null, -2), new(1, 0, null, 0, 11) })
            Assert.NotEmpty(v.Validate(bad));
    }
}
