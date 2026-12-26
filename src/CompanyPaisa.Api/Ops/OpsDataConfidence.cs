using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Ops;

/// <summary>
/// Reads CompanyPaisa's validation report, EdgarTools cross-check report, and open audit worklist CSV
/// to power the Ops Console's Data Confidence page (CP-123).
/// </summary>
public sealed partial class OpsDataConfidenceService(
    IOptionsMonitor<OpsOptions> options,
    IHostEnvironment env,
    OpsStore store,
    IOptions<IngestionOptions> ingestion,
    IFileStore files)
{
    public OpsDataConfidenceResponse ReadSnapshot()
    {
        var dataDir = ResolveDataDirectory();
        var (valUtc, errors, openWarnings, reviewed, checks) = ParseValidationReport(Lines(dataDir, "validation-report.md"));
        var (xcUtc, coRead, coOk, coNoRep, coNoFig, matrix, discrepancies) = ParseEdgarCrossCheck(Lines(dataDir, "edgar-crosscheck.md"));
        var decisions = store.ListWorklistDecisions();
        var worklist = ParseWorklist(Lines(dataDir, "audit-worklist.csv"), decisions);

        return new OpsDataConfidenceResponse(
            ValidationReportUtc: valUtc,
            ErrorsCount: errors,
            OpenWarningsCount: openWarnings,
            ReviewedCount: reviewed,
            Checks: checks,
            CrossCheckUtc: xcUtc,
            CompaniesRead: coRead,
            CompaniesOk: coOk,
            CompaniesNoReport: coNoRep,
            CompaniesNoFigures: coNoFig,
            AgreementMatrix: matrix,
            TopDiscrepancies: discrepancies,
            Worklist: worklist);
    }

    /// <summary>A report: the one a worker stored, or else the one the site came with. Null when there is neither.</summary>
    private IReadOnlyList<string>? Lines(string dataDir, string name)
    {
        if (ingestion.Value.Enabled && files.Open(name) is var (_, content))
        {
            using var reader = new StreamReader(new GZipStream(content, CompressionMode.Decompress));
            var lines = new List<string>();
            while (reader.ReadLine() is { } line) lines.Add(line);
            return lines;
        }
        var path = Path.Combine(dataDir, name);
        return File.Exists(path) ? File.ReadAllLines(path) : null;
    }

    private string ResolveDataDirectory()
    {
        var configured = options.CurrentValue.DataDirectory;
        var candidates = new[]
        {
            Path.IsPathRooted(configured) ? configured : Path.GetFullPath(Path.Combine(env.ContentRootPath, configured)),
            Path.Combine(AppContext.BaseDirectory, "data"),
            Path.Combine(env.ContentRootPath, "data"),
        };
        return candidates.FirstOrDefault(Directory.Exists) ?? candidates[0];
    }

    private static (string? Timestamp, int Errors, int OpenWarnings, int Reviewed, IReadOnlyList<OpsValidationCheck> Checks)
        ParseValidationReport(IReadOnlyList<string>? lines)
    {
        if (lines is null) return (null, 0, 0, 0, []);

        string? ts = null;
        int errors = 0, warnings = 0, reviewed = 0;
        var checks = new List<OpsValidationCheck>();
        var inTable = false;

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (ts is null && line.StartsWith("# Data validation report", StringComparison.OrdinalIgnoreCase))
            {
                var dash = line.IndexOf('—');
                if (dash >= 0) ts = line[(dash + 1)..].Trim();
            }
            else if (line.StartsWith("- Errors:", StringComparison.OrdinalIgnoreCase))
                errors = ExtractBoldInt(line);
            else if (line.StartsWith("- Warnings", StringComparison.OrdinalIgnoreCase))
                warnings = ExtractBoldInt(line);
            else if (line.StartsWith("- Reviewed:", StringComparison.OrdinalIgnoreCase))
                reviewed = ExtractBoldInt(line);
            else if (line.StartsWith("## Checks", StringComparison.OrdinalIgnoreCase))
                inTable = true;
            else if (inTable && line.StartsWith("## ", StringComparison.Ordinal))
                inTable = false;
            else if (inTable && line.StartsWith('|'))
            {
                var cols = SplitMdRow(line);
                if (cols.Length < 5 || cols[0].Equals("Area", StringComparison.OrdinalIgnoreCase) || cols[0].StartsWith("---", StringComparison.Ordinal))
                    continue;
                checks.Add(new OpsValidationCheck(
                    Area: cols[0],
                    Check: cols[1],
                    Level: cols[2],
                    OpenCount: ParseLooseInt(cols[3]),
                    ReviewedCount: ParseLooseInt(cols[4])));
            }
        }
        return (ts, errors, warnings, reviewed, checks);
    }

    private static (string? Timestamp, int Read, int Ok, int NoReport, int NoFigures, IReadOnlyList<OpsAgreementRow> Matrix, IReadOnlyList<OpsDiscrepancyItem> Discrepancies)
        ParseEdgarCrossCheck(IReadOnlyList<string>? lines)
    {
        if (lines is null) return (null, 0, 0, 0, 0, [], []);

        string? ts = null;
        int read = 0, ok = 0, noRep = 0, noFig = 0;
        var matrix = new List<OpsAgreementRow>();
        var discrepancies = new List<OpsDiscrepancyItem>();
        var inDiscrepancySection = false;

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (ts is null && line.StartsWith("# EdgarTools cross-check", StringComparison.OrdinalIgnoreCase))
            {
                var dash = line.IndexOf('—');
                if (dash >= 0) ts = line[(dash + 1)..].Trim();
            }
            else if (line.StartsWith("- Companies read:", StringComparison.OrdinalIgnoreCase))
            {
                read = ExtractBoldInt(line);
                var m = CompaniesReadRegex().Match(line);
                if (m.Success)
                {
                    ok = ParseLooseInt(m.Groups[1].Value);
                    noRep = ParseLooseInt(m.Groups[2].Value);
                    noFig = ParseLooseInt(m.Groups[3].Value);
                }
            }
            else if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                inDiscrepancySection = line.Contains("more than 10% apart", StringComparison.OrdinalIgnoreCase);
            }
            else if (line.StartsWith('|'))
            {
                var cols = SplitMdRow(line);
                if (cols.Length == 5 && !inDiscrepancySection)
                {
                    if (cols[0].Equals("Measure", StringComparison.OrdinalIgnoreCase) || cols[0].StartsWith("---", StringComparison.Ordinal))
                        continue;
                    var compared = ParseLooseInt(cols[1]);
                    var within1 = ParseLooseInt(cols[2]);
                    var oneTo10 = ParseLooseInt(cols[3]);
                    var over10 = ParseLooseInt(cols[4]);
                    var pct = compared > 0 ? Math.Round((within1 * 100.0) / compared, 1) : 0;
                    matrix.Add(new OpsAgreementRow(cols[0], compared, within1, oneTo10, over10, pct));
                }
                else if (cols.Length >= 6 && inDiscrepancySection && discrepancies.Count < 30)
                {
                    if (cols[0].Equals("Company", StringComparison.OrdinalIgnoreCase) || cols[0].StartsWith("---", StringComparison.Ordinal))
                        continue;
                    discrepancies.Add(new OpsDiscrepancyItem(cols[0], cols[1], cols[2], cols[3], cols[4], cols[5]));
                }
            }
        }
        return (ts, read, ok, noRep, noFig, matrix, discrepancies);
    }

    private static IReadOnlyList<OpsWorklistItem> ParseWorklist(
        IReadOnlyList<string>? lines,
        Dictionary<string, OpsWorklistDecision> decisions)
    {
        if (lines is null) return [];
        var items = new List<OpsWorklistItem>();
        var first = true;
        foreach (var line in lines)
        {
            if (first) { first = false; continue; }
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = ParseCsvLine(line);
            if (cols.Count < 5) continue;
            var key = OpsStore.Sha256Hex($"{cols[0]}|{cols[1]}|{cols[3]}|{cols[4]}")[..16];
            decisions.TryGetValue(key, out var decision);
            items.Add(new OpsWorklistItem(
                ItemKey: key,
                Area: cols[0],
                Check: cols[1],
                Level: cols[2],
                CompanyId: cols[3],
                Finding: cols[4],
                Decision: decision));
        }
        return items;
    }

    private static string[] SplitMdRow(string line) =>
        line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();

    private static int ExtractBoldInt(string line)
    {
        var m = BoldNumberRegex().Match(line);
        return m.Success ? ParseLooseInt(m.Groups[1].Value) : 0;
    }

    private static int ParseLooseInt(string raw)
    {
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { fields.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        fields.Add(sb.ToString());
        return fields;
    }

    [GeneratedRegex(@"\*\*([\d,]+)\*\*")]
    private static partial Regex BoldNumberRegex();

    [GeneratedRegex(@"ok\s+([\d,]+),\s*no report\s+([\d,]+),\s*no figures\s+([\d,]+)", RegexOptions.IgnoreCase)]
    private static partial Regex CompaniesReadRegex();
}
