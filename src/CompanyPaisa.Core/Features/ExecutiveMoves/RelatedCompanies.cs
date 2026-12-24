using System.Reflection;

namespace CompanyPaisa.Core.Features.ExecutiveMoves;

/// <summary>
/// Companies whose people didn't really change employer when they went from one to the other: a spin-off and its former
/// parent, sister companies under one owner, two sides of a merger (CP-153). From data/curated/related-companies.csv, which
/// is reviewed by hand and built into the site, plus pairs sharing so many people that they can't be separate moves.
/// </summary>
public sealed class RelatedCompanies
{
    /// <summary>This many people on record at both companies make them related without being listed.</summary>
    public const int SharedPeople = 3;

    private readonly HashSet<(string, string)> _pairs;

    public RelatedCompanies(IEnumerable<(string A, string B)> listed, IReadOnlyDictionary<(string A, string B), int>? shared = null) =>
        _pairs = [.. listed.Select(p => Key(p.A, p.B)), .. (shared ?? new Dictionary<(string, string), int>()).Where(p => p.Value >= SharedPeople).Select(p => Key(p.Key.A, p.Key.B))];

    public bool Contains(string a, string b) => _pairs.Contains(Key(a, b));

    /// <summary>The reviewed list built into this assembly.</summary>
    public static IReadOnlyList<(string A, string B)> Listed { get; } = Load();

    private static (string, string) Key(string a, string b)
    {
        (a, b) = (a.Trim().ToUpperInvariant(), b.Trim().ToUpperInvariant());
        return string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);
    }

    private static List<(string, string)> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("related-companies.csv")
                           ?? throw new InvalidOperationException("related-companies.csv isn't built into this assembly.");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>company_a,company_b,reason — one pair per line after the heading. company_b can be a former employer's name as an
    /// announcement writes it, for a company that is no longer listed. The reason is for people reading the file.</summary>
    internal static List<(string, string)> Parse(string csv) =>
        [.. csv.Split('\n').Skip(1).Select(l => l.Trim().Split(',', 3)).Where(c => c.Length >= 2 && c[0].Length > 0).Select(c => (c[0], c[1]))];
}
