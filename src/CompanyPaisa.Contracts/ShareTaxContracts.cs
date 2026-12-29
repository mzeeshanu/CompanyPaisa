namespace CompanyPaisa.Contracts;

/// <summary>
/// The same amount paid in cash or in shares, and what is left after US tax. An example with assumptions, never a named
/// person's bill. US dollars, rounded to whole dollars.
/// </summary>
/// <param name="State">Whose state tax is included; null for federal tax only.</param>
/// <param name="States">The states whose rules we have.</param>
/// <param name="Cash">The amount paid in cash.</param>
/// <param name="Received">The shares on the day they are received, after paying the tax out of them.</param>
/// <param name="Sold">The shares that were kept, sold more than a year later.</param>
public sealed record ShareTaxResponse(int TaxYear, decimal Amount, decimal OtherCash, TaxStateDto? State, IReadOnlyList<TaxStateDto> States,
    TaxedPayDto Cash, TaxedPayDto Received, TaxedGainDto Sold, IReadOnlyList<TaxSourceDto> Sources);

public sealed record TaxStateDto(string Code, string Name);

/// <param name="Value">What was received.</param>
public sealed record TaxedPayDto(decimal Value, decimal Tax, decimal Kept)
{
    public decimal TaxShare => Value == 0 ? 0 : Math.Round(Tax / Value, 4);
}

/// <param name="Gain">Negative for a loss.</param>
/// <param name="Tax">On the gain alone; a loss gives nothing back.</param>
/// <param name="Kept">After this tax and the tax paid when the shares were received.</param>
public sealed record TaxedGainDto(decimal Gain, decimal Tax, decimal Kept)
{
    public decimal TaxShare => Gain <= 0 ? 0 : Math.Round(Tax / Gain, 4);
}

public sealed record TaxSourceDto(string Name, string Url);
