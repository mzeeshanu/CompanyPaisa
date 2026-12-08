using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>What a rule may look at besides the finding: the company's other published figures.</summary>
public sealed record RuleContext(AuditCompany Company)
{
    private bool? _lender;

    /// <summary>A bank or other lender: some filing of the company tags interest income, or non-interest income (which only
    /// a lender prints: Arbor, TPG RE Finance), as a line of its income statement,
    /// or its SEC industry code is 6000–6199 (banks, savings institutions, credit and finance companies: Synchrony, 6199,
    /// whose filings the readers see only interchange fees in).</summary>
    public bool IsLender => _lender ??= Company.Readings.Any(r => LenderRevenueRule.InterestIncome.Contains(r.Concept) || r.Concept == "us-gaap:NoninterestIncome")
        || int.TryParse(Company.Sic, out var sic) && sic is >= 6000 and <= 6199;

    public decimal? Published(Measure measure, int fiscalYear) =>
        Company.Figures.FirstOrDefault(f => f.Measure == measure && f.FiscalYear == fiscalYear)?.Value;
}

/// <summary>Rules whose cause is a decision already taken about how the site shows a figure: the gap is by design, not an
/// error, and the report lists such findings apart.</summary>
public interface IDecidedPolicyRule : IAuditRule
{
    /// <summary>A gap from the filing's figure: the only verdicts a decision about how a figure is shown can explain.</summary>
    static bool IsGap(Verdict v) => v is Verdict.Ballooned or Verdict.Shrunk or Verdict.Differs or Verdict.Disputed;
}

/// <summary>Recognises a known cause for a finding. One class per rule; register more without changing the engine. Pure.</summary>
public interface IAuditRule
{
    /// <summary>True for a rule about our own figures, asked of every figure; false for one that explains a gap from the
    /// filings, asked only of figures that aren't verified.</summary>
    bool OwnFigures => false;

    /// <summary>A short explanation for the report, or null when the rule doesn't apply.</summary>
    string? Explain(Finding finding, RuleContext context);
}

/// <summary>Ours is the filing's figure times 1,000 or 1,000,000 (or divided): a units slip.</summary>
public sealed class ScaleRule : IAuditRule
{
    public string? Explain(Finding f, RuleContext _)
    {
        if (f.Ours is not { } o || f.Filed is not { } x || o == 0 || x == 0) return null;
        foreach (var (factor, name) in new[] { (1_000m, "1,000×"), (1_000_000m, "1,000,000×") })
        {
            if (VerdictPolicy.Agree(o, x * factor, 0.01m)) return $"{name} the filing's figure: a units slip";
            if (VerdictPolicy.Agree(o * factor, x, 0.01m)) return $"1/{name[..^1]} of the filing's figure: a units slip";
        }
        return null;
    }
}

/// <summary>Ours is the filing's figure with the sign turned round.</summary>
public sealed class SignRule : IAuditRule
{
    public string? Explain(Finding f, RuleContext _) =>
        f.Ours is { } o && f.Filed is { } x && o != 0 && Math.Sign(o) != Math.Sign(x) && VerdictPolicy.Agree(o, -x)
            ? "the filing's figure with the opposite sign" : null;
}

/// <summary>A lender's revenue: the site shows net interest income plus non-interest income (decided 2026-11-09), which no
/// reader takes as the headline; they take gross interest income, or a fee line when the bank prints no interest total.
/// A company is a lender when any of its filings tags interest income. A revenue of 0 or below is no decision of ours
/// (Capitol Federal 2023: -$18.2m).</summary>
public sealed class LenderRevenueRule : IDecidedPolicyRule
{
    internal static readonly HashSet<string> InterestIncome = new(StringComparer.Ordinal)
    {
        "us-gaap:InterestAndDividendIncomeOperating", "us-gaap:InterestIncomeOperating", "us-gaap:InterestAndFeeIncomeLoansAndLeases",
        "us-gaap:InterestIncome",
    };

    public string? Explain(Finding f, RuleContext context)
    {
        if (f.Measure != Measure.Revenue || !IDecidedPolicyRule.IsGap(f.Verdict) || f.Ours is not > 0) return null;
        // A broker or other firm whose statement prints revenue net of interest expense (Raymond James): ours is that line.
        if (f.Evidence.Any(e => e.Concept == "us-gaap:RevenuesNetOfInterestExpense" && VerdictPolicy.Agree(f.Ours.Value, e.Value)))
            return "a lender: the site shows revenue net of interest expense, the filing's own line (decided 2026-11-09)";
        return context.IsLender
            ? "a lender: the site shows net interest income plus non-interest income, which is no single line of the statement (decided 2026-11-09)"
            : null;
    }
}

/// <summary>Net income as the shareholders' share (decided 2026-11-28), where the readers took another line:
/// <list type="bullet">
/// <item>the group's profit including minority holders: in a profit year ours is below it (the minority took a share);
/// in a loss year ours is a smaller loss (SHO 2020). Ours above a profit is no minority's doing (Mastercard 2020).</item>
/// <item>the common shareholders' line, after preferred dividends, when the statement prints no line for the company's
/// own share: ours lies between that line and the group's profit (Arbor 2016: group $62.5m, common $42.8m, ours
/// $50.4m, the company's share before preferred dividends; Caterpillar 2016, a loss year with a minority profit).</item>
/// </list></summary>
public sealed class ShareholdersShareRule : IDecidedPolicyRule
{
    private static readonly HashSet<string> GroupProfit = new(StringComparer.Ordinal)
    {
        "us-gaap:ProfitLoss", "ifrs-full:ProfitLoss",
        "us-gaap:IncomeLossFromContinuingOperationsIncludingPortionAttributableToNoncontrollingInterest",
    };

    /// <summary>Lines for one class of shareholder's part of the profit (the common shareholders', the owners').</summary>
    private static bool IsShareLine(string concept) =>
        concept.Contains("AvailableToCommonStockholders", StringComparison.Ordinal)
        || concept.Contains("AttributableToOrdinary", StringComparison.Ordinal)
        || concept == "us-gaap:NetIncomeLoss" || concept == "ifrs-full:ProfitLossAttributableToOwnersOfParent";

    public string? Explain(Finding f, RuleContext _)
    {
        if (f.Measure != Measure.NetIncome || !IDecidedPolicyRule.IsGap(f.Verdict) || f.Ours is not { } o) return null;
        if (f.Source is { } s && GroupProfit.Contains(s.Concept) && f.Filed is { } x && (x >= 0 ? o < x : o > x && o <= 0))
            return "the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28)";
        // Readers' headline choices only: a filing that mixes years' columns offers lines from other years (DDC 2023).
        var groups = f.Evidence.Where(e => e.Headline && GroupProfit.Contains(e.Concept)).Select(e => e.Value).Distinct().ToList();
        var shares = f.Evidence.Where(e => e.Headline && IsShareLine(e.Concept)).Select(e => e.Value).Distinct().ToList();
        // Ours equal to the group's profit is the group's profit, not a share of it (Canada Goose 2025).
        return groups.Any(g => !VerdictPolicy.Agree(o, g) && shares.Any(c => g != c && o >= Math.Min(g, c) - 1 && o <= Math.Max(g, c) + 1))
            ? "between the group's profit and the common shareholders' line: the company's own share before preferred dividends (decided 2026-11-28)"
            : null;
    }
}

/// <summary>Our own figures: revenue below net income for a company that isn't a lender or an investment holder is
/// worth a look, whatever the filings say.</summary>
public sealed class RevenueBelowNetIncomeRule : IAuditRule
{
    public bool OwnFigures => true;

    public string? Explain(Finding f, RuleContext context)
    {
        if (f.Measure != Measure.Revenue || f.Ours is not { } revenue || revenue <= 0) return null;
        if (context.Published(Measure.NetIncome, f.FiscalYear) is not { } profit || profit <= revenue) return null;
        return context.IsLender ? null : "revenue below net income";
    }
}
