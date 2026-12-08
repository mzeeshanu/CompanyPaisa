using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>The question asked of one figure: ours (if published), every reading for that year, and what else is known.</summary>
/// <param name="Covered">The year is inside the company's archived annual reports.</param>
/// <param name="YearHasOtherMeasure">Some reader read the other measure for this year (a year with net income but no revenue
/// line is a year without sales, not an unsupported one).</param>
public sealed record AuditCase(string CompanyId, Measure Measure, int FiscalYear, decimal? Ours, IReadOnlyList<Evidence> Evidence,
    bool Covered, bool YearHasOtherMeasure);

/// <summary>Turns one case into a verdict. Pure.</summary>
public interface IVerdictPolicy
{
    /// <summary>Null when there is nothing to say (no figure of ours and no agreed figure in the filings).</summary>
    Finding? Judge(AuditCase c);
}

/// <summary>
/// ADR 0002's verdicts. Two values agree within 0.5% of the larger (plus one unit, for rounding). A filing's figure counts
/// when reader B (the statement as printed) shows it or two readers that share no code agree on it; ours is judged against
/// every filing for the year, so a figure a later report restated is still verified.
/// </summary>
public sealed class VerdictPolicy : IVerdictPolicy
{
    public const decimal Tolerance = 0.005m;
    public const decimal Gap = 0.10m;

    /// <summary>The note on a revenue of 0 verified by the no-sales rule.</summary>
    public const string NoSalesNote = "no revenue line in the filing: a year without sales, shown as 0 (decided 2026-11-28)";

    /// <summary>Which reading to cite when several show the same figure: the filing's own year first, then the statement
    /// as printed (B), the company facts (A), the SEC's data sets (D), EdgarTools (C); then the newest filing.</summary>
    private static readonly string[] CiteOrder = ["B", "A", "D", "C"];

    public static bool Agree(decimal a, decimal b, decimal tolerance = Tolerance) =>
        Math.Abs(a - b) <= Math.Max(Math.Abs(a), Math.Abs(b)) * tolerance + 1;

    public Finding? Judge(AuditCase c)
    {
        var headline = c.Evidence.Where(e => e.Headline).ToList();
        if (c.Ours is not { } ours) return Missing(c, headline);

        var matched = headline.Where(e => Agree(ours, e.Value)).ToList();
        if (matched.Any(e => e.Reader == "B") || matched.Select(e => e.Reader).Distinct().Count() >= 2)
            return Make(c, Verdict.Verified, ours, matched);

        if (headline.Count == 0 && c.Measure == Measure.Revenue && ours == 0 && c.YearHasOtherMeasure)
            return Make(c, Verdict.Verified, 0m, [], [NoSalesNote]);

        // Ours on a line the readers didn't take as the headline: an explanation, not a pass. When two readers agree on
        // another figure, the gap to theirs is the verdict (Mastercard 2020: ours is revenue before rebates, $23.6bn,
        // the filing's net revenue $15.3bn); only when they don't is "on another line" the verdict.
        var other = c.Evidence.Where(e => Agree(ours, e.Value)).ToList();
        var onLine = other.Count == 0 ? null : OnLine(Cite(other));
        var consensus = headline.Count == 0 ? [] : Consensus(headline);
        if (consensus.Select(e => e.Reader).Distinct().Count() < 2)
        {
            if (onLine is not null) return Make(c, Verdict.OtherLine, ours, other, [onLine]);
            if (headline.Count == 0)
                return new Finding(c.CompanyId, c.Measure, c.FiscalYear, ours, c.Covered ? Verdict.Unsupported : Verdict.NotCovered,
                    null, [], null, [], c.Evidence);
            return Make(c, Verdict.Disputed, Cite(consensus).Value, consensus);
        }

        var filed = Cite(consensus).Value;
        var verdict = Agree(ours, filed, Gap) ? Verdict.Differs : Math.Abs(ours) > Math.Abs(filed) ? Verdict.Ballooned : Verdict.Shrunk;
        return Make(c, verdict, filed, consensus, onLine is null ? null : [onLine]);
    }

    private static string OnLine(Evidence e) => e.Label is { } label
        ? $"ours is the filing's line \"{label}\" ({e.Concept}), not the readers' headline"
        : $"ours is the filing's {e.Concept}, not the readers' headline";

    private static Finding? Missing(AuditCase c, List<Evidence> headline)
    {
        if (!c.Covered || headline.Count == 0) return null;
        var consensus = Consensus(headline);
        return consensus.Select(e => e.Reader).Distinct().Count() < 2 ? null : Make(c, Verdict.Missing, Cite(consensus).Value, consensus);
    }

    /// <summary>The largest group of agreeing readings, counted by distinct readers; B breaks a tie, then the filing's own year.</summary>
    internal static List<Evidence> Consensus(IReadOnlyList<Evidence> headline) =>
        headline.Select(e => headline.Where(x => Agree(x.Value, e.Value)).ToList())
            .OrderByDescending(g => g.Select(x => x.Reader).Distinct().Count())
            .ThenByDescending(g => g.Any(x => x.Reader == "B"))
            .ThenByDescending(g => g.Any(x => x.OwnYear))
            .First();

    internal static Evidence Cite(IEnumerable<Evidence> readings) =>
        readings.OrderByDescending(e => e.OwnYear)
            .ThenBy(e => Array.IndexOf(CiteOrder, e.Reader) is var i && i < 0 ? CiteOrder.Length : i)
            .ThenByDescending(e => e.Headline)
            .ThenByDescending(e => e.Filed)
            .First();

    private static Finding Make(AuditCase c, Verdict verdict, decimal filed, IReadOnlyCollection<Evidence> backing, IReadOnlyList<string>? causes = null) =>
        new(c.CompanyId, c.Measure, c.FiscalYear, c.Ours, verdict, filed,
            backing.Select(e => e.Reader).Distinct().Order(StringComparer.Ordinal).ToList(),
            backing.Count == 0 ? null : Cite(backing), causes ?? [], c.Evidence);
}
