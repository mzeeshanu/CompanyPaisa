using System.Globalization;
using System.IO.Compression;

namespace CompanyPaisa.Extraction.DataSets;

/// <summary>One amount of a statement line: its period (end and length in quarters) and value, as the SEC extracted it.</summary>
public sealed record DataSetValue(DateOnly End, int Quarters, string Unit, decimal Value);

/// <summary>One line of a primary statement as the SEC's data set presents it (pre.txt), with its amounts (num.txt).</summary>
/// <param name="Report">The statement's number in the filing (R2 = 2).</param>
/// <param name="Line">The line's position on the statement.</param>
/// <param name="Statement">IS (income), CI (comprehensive income), BS, CF, EQ…</param>
/// <param name="Tag">The XBRL element's local name (Revenues).</param>
/// <param name="Version">Its taxonomy (us-gaap/2024, ifrs/2024) or, for a company's own element, the accession.</param>
/// <param name="Label">The label the statement prints.</param>
/// <param name="Values">The line's consolidated amounts, one per period shown.</param>
public sealed record DataSetLine(int Report, int Line, string Statement, string Tag, string Version, string Label, IReadOnlyList<DataSetValue> Values);

/// <summary>A filing's primary income statements in a quarter's data set (sub.txt for the filing, its lines).</summary>
public sealed record DataSetFiling(string Accession, string Cik, string Form, DateOnly Filed, IReadOnlyList<DataSetLine> Lines);

/// <summary>
/// Reads one quarter of the SEC's Financial Statement Data Sets (a zip of tab-separated sub, pre and num files), keeping
/// only the wanted filings' income statement lines and their consolidated amounts in a currency. Columns are found by
/// their header names, so the 2024 reprocessing (which added "segments" to num.txt) and older files both read.
/// Streams num.txt, which runs to millions of rows a quarter.
/// </summary>
public static class StatementDataSet
{
    private static readonly HashSet<string> IncomeStatements = new(StringComparer.Ordinal) { "IS", "CI" };

    public static IReadOnlyList<DataSetFiling> Read(ZipArchive zip, IReadOnlySet<string> accessions)
    {
        var subs = new Dictionary<string, (string Cik, string Form, DateOnly Filed)>(StringComparer.Ordinal);
        foreach (var row in Rows(zip, "sub.txt"))
        {
            var adsh = row["adsh"];
            if (!accessions.Contains(adsh) || ParseDay(row["filed"]) is not { } filed) continue;
            subs[adsh] = (long.Parse(row["cik"], CultureInfo.InvariantCulture).ToString("D10"), row["form"], filed);
        }
        if (subs.Count == 0) return [];

        var lines = new Dictionary<string, List<(int Report, int Line, string Stmt, string Tag, string Version, string Label)>>(StringComparer.Ordinal);
        var wanted = new HashSet<(string, string, string)>();
        foreach (var row in Rows(zip, "pre.txt"))
        {
            var adsh = row["adsh"];
            if (!subs.ContainsKey(adsh) || !IncomeStatements.Contains(row["stmt"]) || row["inpth"] == "1") continue;
            var (tag, version) = (row["tag"], row["version"]);
            (lines.TryGetValue(adsh, out var list) ? list : lines[adsh] = []).Add(
                (Int(row["report"]), Int(row["line"]), row["stmt"], tag, version, row["plabel"]));
            wanted.Add((adsh, tag, version));
        }

        var values = new Dictionary<(string, string, string), List<DataSetValue>>();
        foreach (var row in Rows(zip, "num.txt"))
        {
            var key = (row["adsh"], row["tag"], row["version"]);
            if (!wanted.Contains(key)) continue;
            // The consolidated entity only: no segment (axis member) and no co-registrant.
            if (row.GetValueOrDefault("segments") is { Length: > 0 } || row.GetValueOrDefault("coreg") is { Length: > 0 }) continue;
            var unit = row["uom"];
            if (unit.Length != 3 || !unit.All(char.IsAsciiLetterUpper)) continue;
            if (ParseDay(row["ddate"]) is not { } end || !decimal.TryParse(row["value"], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;
            (values.TryGetValue(key, out var list) ? list : values[key] = []).Add(new DataSetValue(end, Int(row["qtrs"]), unit, value));
        }

        return lines.Select(kv =>
        {
            var sub = subs[kv.Key];
            var statementLines = kv.Value.OrderBy(l => l.Report).ThenBy(l => l.Line)
                .Select(l => new DataSetLine(l.Report, l.Line, l.Stmt, l.Tag, l.Version, l.Label,
                    values.TryGetValue((kv.Key, l.Tag, l.Version), out var v) ? v : []))
                .ToList();
            return new DataSetFiling(kv.Key, sub.Cik, sub.Form, sub.Filed, statementLines);
        }).ToList();
    }

    /// <summary>The rows of one tab-separated member, each as column → value.</summary>
    internal static IEnumerable<Dictionary<string, string>> Rows(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name) ?? throw new InvalidDataException($"The data set has no {name}");
        using var reader = new StreamReader(entry.Open());
        var header = reader.ReadLine()?.Split('\t') ?? throw new InvalidDataException($"{name} is empty");
        while (reader.ReadLine() is { } line)
        {
            var cells = line.Split('\t');
            var row = new Dictionary<string, string>(header.Length, StringComparer.Ordinal);
            for (var i = 0; i < header.Length; i++) row[header[i]] = i < cells.Length ? cells[i] : "";
            yield return row;
        }
    }

    private static int Int(string s) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;

    private static DateOnly? ParseDay(string s) =>
        DateOnly.TryParseExact(s, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
}
