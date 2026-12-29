using System.Reflection;
using System.Text.Json;
using CompanyPaisa.Contracts;

namespace CompanyPaisa.Core.Features.ShareTax;

/// <summary>One year's US tax rules for a single person, from data/curated/tax-rules-us.json (CP-200), built into the site.</summary>
/// <remarks>Brackets are [from, rate] pairs: income above "from" is taxed at the rate, until the next one starts.</remarks>
public sealed record TaxRules(int TaxYear, FederalTax Federal, IReadOnlyList<StateTax> States)
{
    public static TaxRules Current { get; } = Load();

    public StateTax? State(string? code) => States.FirstOrDefault(s => s.Code.Equals(code?.Trim(), StringComparison.OrdinalIgnoreCase));

    private static TaxRules Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("tax-rules-us.json")
                           ?? throw new InvalidOperationException("tax-rules-us.json isn't built into this assembly.");
        return JsonSerializer.Deserialize<TaxRules>(stream, JsonSerializerOptions.Web) ?? throw new InvalidOperationException("tax-rules-us.json is empty.");
    }

    /// <summary>The tax on an amount by its brackets.</summary>
    public static decimal ByBracket(IReadOnlyList<decimal[]> brackets, decimal amount)
    {
        var tax = 0m;
        for (var i = 0; i < brackets.Count && amount > brackets[i][0]; i++)
            tax += (Math.Min(amount, i + 1 < brackets.Count ? brackets[i + 1][0] : decimal.MaxValue) - brackets[i][0]) * brackets[i][1];
        return tax;
    }
}

public sealed record FederalTax(decimal StandardDeduction, IReadOnlyList<decimal[]> Brackets, IReadOnlyList<decimal[]> LongTermGains,
    CappedRate SocialSecurity, IReadOnlyList<decimal[]> Medicare, RateAbove InvestmentIncome, IReadOnlyList<TaxSourceDto> Sources)
{
    /// <summary>Everything taken from pay: income tax, Social Security and Medicare.</summary>
    public decimal OnPay(decimal pay) =>
        TaxRules.ByBracket(Brackets, Math.Max(0, pay - StandardDeduction)) + Math.Min(pay, SocialSecurity.UpTo) * SocialSecurity.Rate + TaxRules.ByBracket(Medicare, pay);

    /// <summary>A long-term gain sits on top of the year's pay, which decides its rate; high incomes also pay the tax on investment income.</summary>
    public decimal OnGain(decimal pay, decimal gain)
    {
        if (gain <= 0) return 0;
        var income = Math.Max(0, pay - StandardDeduction);
        var unused = Math.Max(0, StandardDeduction - pay);
        return TaxRules.ByBracket(LongTermGains, income + Math.Max(0, gain - unused)) - TaxRules.ByBracket(LongTermGains, income)
               + Math.Min(gain, Math.Max(0, pay + gain - InvestmentIncome.Over)) * InvestmentIncome.Rate;
    }
}

public sealed record CappedRate(decimal Rate, decimal UpTo);
public sealed record RateAbove(decimal Rate, decimal Over);
/// <param name="From">Income above this starts to lose the benefit of the lower rates.</param>
/// <param name="Over">Each step is taken back over this much more income.</param>
public sealed record TakeBack(decimal From, decimal Over);
public sealed record StateGainsTax(decimal Allowance, IReadOnlyList<decimal[]> Brackets);

/// <param name="Brackets">Empty where pay isn't taxed.</param>
/// <param name="PayrollRate">Taken from all pay on top of the income tax (California's disability insurance).</param>
/// <param name="Gains">A tax of its own on gains; without it they are taxed as other income.</param>
public sealed record StateTax(string Code, IReadOnlyList<decimal[]> Brackets, IReadOnlyList<TaxSourceDto> Sources, decimal PayrollRate = 0,
    TakeBack? TakeBack = null, StateGainsTax? Gains = null)
{
    public decimal OnPay(decimal pay) => OnIncome(pay) + pay * PayrollRate;

    public decimal OnGain(decimal pay, decimal gain) =>
        gain <= 0 ? 0 : Gains is { } own ? TaxRules.ByBracket(own.Brackets, Math.Max(0, gain - own.Allowance)) : OnIncome(pay + gain) - OnIncome(pay);

    private decimal OnIncome(decimal income)
    {
        var tax = TaxRules.ByBracket(Brackets, income);
        if (TakeBack is not { } back || income <= back.From) return tax;
        var at = Brackets.Count - 1;
        while (Brackets[at][0] >= income) at--;
        // What the brackets below save, compared with one rate on everything: taken back until none is left.
        decimal Saved(int i) => Brackets[i][0] * Brackets[i][1] - TaxRules.ByBracket(Brackets, Brackets[i][0]);
        var start = Math.Max(Brackets[at][0], back.From);
        var share = at == Brackets.Count - 1 ? 1 : Math.Min(1, (income - start) / back.Over);
        var before = Brackets[at][0] > back.From ? Saved(at - 1) : 0;
        return tax + before + (Saved(at) - before) * share;
    }
}
