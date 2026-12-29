using System.Globalization;
using CompanyPaisa.Contracts;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Core.Messaging;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Core.Features.ShareTax;

/// <param name="Amount">Paid in cash or in shares, on top of <paramref name="OtherCash"/>; US dollars.</param>
/// <param name="State">"UT". Federal tax only when nothing is asked for.</param>
/// <param name="BeforeChange">How much the share price moves before the shares are received: 0.5 is up 50%, -0.2 down 20%.</param>
/// <param name="AfterChange">And from then until they are sold, more than a year later.</param>
public sealed record CompareShareTaxQuery(decimal Amount, decimal OtherCash = 0, string? State = null, decimal BeforeChange = 0, decimal AfterChange = 0)
    : IRequest<ShareTaxResponse>
{
    public const decimal MaxAmount = 1_000_000_000;
    public const decimal MaxChange = 10;
}

public sealed class CompareShareTaxValidator : IRequestValidator<CompareShareTaxQuery>
{
    public IEnumerable<ValidationError> Validate(CompareShareTaxQuery q)
    {
        if (q.Amount is <= 0 or > CompareShareTaxQuery.MaxAmount) yield return new("amount", $"Amount must be above 0 and at most {CompareShareTaxQuery.MaxAmount.ToString("N0", CultureInfo.InvariantCulture)}.");
        if (q.OtherCash is < 0 or > CompareShareTaxQuery.MaxAmount) yield return new("otherCash", "Other cash pay can't be negative or above a billion.");
        if (q.BeforeChange is < -1 or > CompareShareTaxQuery.MaxChange) yield return new("beforeChange", $"A price change must be between -1 and {CompareShareTaxQuery.MaxChange}.");
        if (q.AfterChange is < -1 or > CompareShareTaxQuery.MaxChange) yield return new("afterChange", $"A price change must be between -1 and {CompareShareTaxQuery.MaxChange}.");
        if (!string.IsNullOrWhiteSpace(q.State) && TaxRules.Current.State(q.State) is null)
            yield return new("state", $"We have the rules for {string.Join(", ", TaxRules.Current.States.Select(s => s.Code))}. Leave it out for federal tax only.");
    }
}

/// <summary>
/// A single person with the standard deduction and nothing else. Shares count as pay when they are received (IRS Publication
/// 525), so they are taxed like cash then; the tax is paid out of the shares and only a later rise is a capital gain.
/// </summary>
public sealed class CompareShareTaxHandler : IRequestHandler<CompareShareTaxQuery, ShareTaxResponse>
{
    public Task<ShareTaxResponse> HandleAsync(CompareShareTaxQuery q, CancellationToken ct) => Task.FromResult(Compare(q, TaxRules.Current));

    public static ShareTaxResponse Compare(CompareShareTaxQuery q, TaxRules rules)
    {
        var state = rules.State(q.State);
        decimal OnPay(decimal pay) => rules.Federal.OnPay(pay) + (state?.OnPay(pay) ?? 0);
        TaxedPayDto Pay(decimal value) => Rounded(value, OnPay(q.OtherCash + value) - OnPay(q.OtherCash));

        var received = Pay(q.Amount * (1 + q.BeforeChange));
        var gain = received.Kept * q.AfterChange;
        var tax = rules.Federal.OnGain(q.OtherCash, gain) + (state?.OnGain(q.OtherCash, gain) ?? 0);
        return new(rules.TaxYear, q.Amount, q.OtherCash, state is null ? null : Dto(state), [.. rules.States.Select(Dto).OrderBy(s => s.Name, StringComparer.Ordinal)],
            Pay(q.Amount), received, new(Math.Round(gain), Math.Round(tax), Math.Round(received.Kept + gain - tax)),
            [.. rules.Federal.Sources, .. state?.Sources ?? []]);
    }

    private static TaxedPayDto Rounded(decimal value, decimal tax) => new(Math.Round(value), Math.Round(tax), Math.Round(value) - Math.Round(tax));

    private static TaxStateDto Dto(StateTax s) => new(s.Code, Regions.FromCode("US-" + s.Code)?.Name ?? s.Code);
}
