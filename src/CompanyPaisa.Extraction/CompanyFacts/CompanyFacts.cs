using System.Globalization;
using System.Text.Json;

namespace CompanyPaisa.Extraction;

/// <summary>One monetary fact from a company-facts file: what a filing reported for a concept and a period.</summary>
public sealed record CompanyFact(string Concept, string Unit, DateOnly? Start, DateOnly End, decimal Value, string Accession, string Form);

/// <summary>
/// A company's company-facts file (data.sec.gov/api/xbrl/companyfacts), indexed by the filing that reported each fact.
/// Only monetary facts (a currency unit) are kept. Each fact carries the accession of the filing it came from, so a
/// filing's own figures can be read back as filed, not as a later filing restated them.
/// </summary>
public sealed class CompanyFacts
{
    private readonly Dictionary<string, List<CompanyFact>> _byAccession;

    private CompanyFacts(Dictionary<string, List<CompanyFact>> byAccession) => _byAccession = byAccession;

    public IReadOnlyList<CompanyFact> ReportedIn(string accession) =>
        _byAccession.TryGetValue(accession, out var facts) ? facts : [];

    public static CompanyFacts Parse(byte[] json)
    {
        var index = new Dictionary<string, List<CompanyFact>>(StringComparer.Ordinal);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("facts", out var taxonomies)) return new CompanyFacts(index);
        foreach (var taxonomy in taxonomies.EnumerateObject())
        foreach (var concept in taxonomy.Value.EnumerateObject())
        {
            if (!concept.Value.TryGetProperty("units", out var units)) continue;
            var name = $"{taxonomy.Name}:{concept.Name}";
            foreach (var unit in units.EnumerateObject())
            {
                if (!IsCurrency(unit.Name)) continue;
                foreach (var f in unit.Value.EnumerateArray())
                {
                    if (!f.TryGetProperty("accn", out var accn) || !f.TryGetProperty("end", out var endEl)
                        || !f.TryGetProperty("val", out var val) || val.ValueKind != JsonValueKind.Number) continue;
                    if (Date(endEl.GetString()) is not { } end) continue;
                    var start = f.TryGetProperty("start", out var s) ? Date(s.GetString()) : null;
                    var form = f.TryGetProperty("form", out var fo) ? fo.GetString() ?? "" : "";
                    var fact = new CompanyFact(name, unit.Name, start, end, val.GetDecimal(), accn.GetString()!, form);
                    if (!index.TryGetValue(fact.Accession, out var list)) index[fact.Accession] = list = [];
                    list.Add(fact);
                }
            }
        }
        return new CompanyFacts(index);
    }

    /// <summary>ISO 4217 codes are three capital letters; other units are shares, pure, USD/shares and the like.</summary>
    internal static bool IsCurrency(string unit) => unit.Length == 3 && unit.All(char.IsAsciiLetterUpper);

    private static DateOnly? Date(string? s) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
}
