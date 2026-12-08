using CompanyPaisa.Archiver;
using CompanyPaisa.Audit;
using CompanyPaisa.Contracts;
using CompanyPaisa.Data;
using CompanyPaisa.Extraction;

namespace CompanyPaisa.Auditor;

/// <summary>A published SEC company as the audit sees it: what the site shows, and the filers its figures come from.</summary>
public sealed record PublishedCompany(string CompanyId, string Ticker, string Currency, IReadOnlyList<string> Ciks,
    IReadOnlyList<PublishedFigure> Figures, string? Sic = null);

public static class PublishedFigures
{
    /// <summary>
    /// Every SEC company's annual revenue and net income as the site shows them (the data set as the API loads it: hand
    /// corrections and the load-time cleanup applied).
    /// </summary>
    public static IReadOnlyList<PublishedCompany> From(CompanyData data)
    {
        var financials = data.Financials.ToLookup(f => f.CompanyId, StringComparer.OrdinalIgnoreCase);
        var result = new List<PublishedCompany>();
        foreach (var company in data.Companies.Where(c => c.Market == "sec"))
        {
            var rows = financials[company.CompanyId].ToList();
            var ciks = rows.Select(r => PublishedSecCompanies.CikOf(r.SourceFiling)).OfType<string>()
                .Select(c => long.Parse(c).ToString("D10")).Distinct().Order(StringComparer.Ordinal).ToList();
            var annual = rows.Where(r => r.PeriodType == PeriodType.Annual).ToList();
            if (annual.Count == 0 || ciks.Count == 0) continue;
            var figures = annual.SelectMany(r => new[]
            {
                new PublishedFigure(Measure.Revenue, r.FiscalYear, r.Revenue, r.SourceFiling),
                new PublishedFigure(Measure.NetIncome, r.FiscalYear, r.NetIncome, r.SourceFiling),
            }).ToList();
            var sic = company.Classification is { Scheme: "SIC", Code: { } code } ? code : null;
            result.Add(new PublishedCompany(company.CompanyId, company.Ticker, company.Currency, ciks, figures, sic));
        }
        return result;
    }
}
