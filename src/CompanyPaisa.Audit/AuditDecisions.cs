using System.Globalization;
using CompanyPaisa.Extraction;

namespace CompanyPaisa.Audit;

/// <summary>A reviewer's ruling on one figure, from data/curated/audit-decisions.csv.</summary>
public sealed record AuditDecision(string CompanyId, Measure Measure, int FiscalYear, string Decision, string Note, string ReviewedOn);

/// <summary>
/// The audit's rows in the shared decisions file (columns: check, company_id, match, decision, note, reviewed_on). Its check
/// is "Audit: revenue" or "Audit: net income" and match is the fiscal year; the validator's own checks are left alone.
/// </summary>
public static class AuditDecisions
{
    public const string RevenueCheck = "Audit: revenue";
    public const string NetIncomeCheck = "Audit: net income";

    public static IReadOnlyList<AuditDecision> Parse(IEnumerable<string> lines)
    {
        var result = new List<AuditDecision>();
        foreach (var line in lines.Skip(1))
        {
            var f = Csv(line);
            if (f.Count < 6) continue;
            Measure? measure = f[0] switch { RevenueCheck => Measure.Revenue, NetIncomeCheck => Measure.NetIncome, _ => null };
            if (measure is null || !int.TryParse(f[2], NumberStyles.None, CultureInfo.InvariantCulture, out var year)) continue;
            result.Add(new AuditDecision(f[1], measure.Value, year, f[3], f[4], f[5]));
        }
        return result;
    }

    /// <summary>One CSV line: commas separate fields, double quotes wrap a field and "" is a quote inside one.</summary>
    internal static List<string> Csv(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else current.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == ',') { fields.Add(current.ToString()); current.Clear(); }
            else current.Append(ch);
        }
        fields.Add(current.ToString());
        return fields;
    }
}
