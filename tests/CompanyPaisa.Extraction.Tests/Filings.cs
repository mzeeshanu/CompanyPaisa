namespace CompanyPaisa.Extraction.Tests;

/// <summary>Builds a reader's input from fixtures: the archived files of one filing, and the company's facts.</summary>
internal static class Filings
{
    public static FilingInput Of(string cik, string accession, string form, DateOnly filed,
        IReadOnlyDictionary<string, string>? files = null, string? factsFixture = null)
    {
        var documents = new InMemoryFilingDocuments((files ?? new Dictionary<string, string>())
            .ToDictionary(kv => kv.Key, kv => Fixtures.Bytes(kv.Value), StringComparer.OrdinalIgnoreCase));
        var facts = factsFixture is null ? null : CompanyFacts.Parse(Fixtures.Bytes(factsFixture));
        return new FilingInput(cik, accession, form, filed, documents, facts);
    }

    public static Reading Headline(this IReadOnlyList<Reading> readings, Measure measure, DateOnly end) =>
        Assert.Single(readings, r => r.Measure == measure && r.End == end && r.Headline);
}
