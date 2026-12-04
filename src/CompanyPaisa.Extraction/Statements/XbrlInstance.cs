using System.Globalization;
using System.Xml;

namespace CompanyPaisa.Extraction.Statements;

/// <summary>A monetary fact in an XBRL instance, for the consolidated entity (no dimensions).</summary>
public sealed record InstanceFact(string Concept, DateOnly? Start, DateOnly End, decimal Value, string Unit);

/// <summary>
/// An XBRL instance document (the filing's "_htm.xml" or "-yyyymmdd.xml"), read for its monetary facts without
/// dimensions: the consolidated figures. Concepts are named prefix:Name with the standard prefixes (us-gaap, ifrs-full,
/// dei) whatever prefix the file itself declares; a company's own extension concepts keep the file's prefix.
/// </summary>
public sealed class XbrlInstance
{
    private readonly Dictionary<string, List<InstanceFact>> _byConcept;

    private XbrlInstance(Dictionary<string, List<InstanceFact>> byConcept) => _byConcept = byConcept;

    public IReadOnlyList<InstanceFact> Facts(string concept) => _byConcept.TryGetValue(concept, out var f) ? f : [];

    /// <summary>The fact for the concept and period (ends within 3 days of each other, as 52/53-week years do).</summary>
    public InstanceFact? Find(string concept, DateOnly? start, DateOnly end) =>
        Facts(concept).Where(f => Math.Abs(f.End.DayNumber - end.DayNumber) <= 3
                                  && (start is null || f.Start is null || Math.Abs(f.Start.Value.DayNumber - start.Value.DayNumber) <= 3))
            .OrderBy(f => Math.Abs(f.End.DayNumber - end.DayNumber)).FirstOrDefault();

    public static XbrlInstance Parse(Stream xml)
    {
        var contexts = new Dictionary<string, (DateOnly? Start, DateOnly End)>(StringComparer.Ordinal);
        var units = new Dictionary<string, string>(StringComparer.Ordinal);
        var raw = new List<(string Concept, string Context, string Unit, string Text)>();
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, IgnoreComments = true };
        using var r = XmlReader.Create(xml, settings);
        // Each branch leaves the reader on the node after the element it handled (minified files have no whitespace
        // between facts, so an extra Read() would skip every other one).
        r.MoveToContent();
        r.Read();
        while (!r.EOF)
        {
            if (r.NodeType != XmlNodeType.Element || r.Depth != 1) { r.Read(); continue; }
            switch (r.LocalName)
            {
                case "context":
                    if (ReadContext(r) is { } c) contexts[c.Id] = (c.Start, c.End);
                    r.Read();
                    break;
                case "unit":
                    if (ReadUnit(r) is { } u) units[u.Id] = u.Measure;
                    r.Read();
                    break;
                default:
                    var context = r.GetAttribute("contextRef");
                    var unit = r.GetAttribute("unitRef");
                    if (context is null || unit is null || r.IsEmptyElement) { r.Skip(); break; }
                    var concept = $"{Prefix(r.NamespaceURI, r.Prefix)}:{r.LocalName}";
                    var isNil = r.GetAttribute("nil", "http://www.w3.org/2001/XMLSchema-instance") == "true";
                    var text = r.ReadElementContentAsString();
                    if (!isNil) raw.Add((concept, context, unit, text));
                    break;
            }
        }

        var byConcept = new Dictionary<string, List<InstanceFact>>(StringComparer.Ordinal);
        foreach (var (concept, context, unit, text) in raw)
        {
            if (!contexts.TryGetValue(context, out var period)) continue;   // a dimensional context: not consolidated
            if (!units.TryGetValue(unit, out var measure) || !CompanyFacts.IsCurrency(measure)) continue;
            if (!decimal.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;
            if (!byConcept.TryGetValue(concept, out var list)) byConcept[concept] = list = [];
            if (!list.Any(f => f.Start == period.Start && f.End == period.End && f.Unit == measure))
                list.Add(new InstanceFact(concept, period.Start, period.End, value, measure));
        }
        return new XbrlInstance(byConcept);
    }

    /// <summary>A context with a period and no segment or scenario (dimensions); null for any other.</summary>
    private static (string Id, DateOnly? Start, DateOnly End)? ReadContext(XmlReader r)
    {
        var id = r.GetAttribute("id") ?? "";
        DateOnly? start = null, end = null, instant = null;
        var dimensional = false;
        using var sub = r.ReadSubtree();
        while (sub.Read())
        {
            if (sub.NodeType != XmlNodeType.Element) continue;
            switch (sub.LocalName)
            {
                case "segment" or "scenario": dimensional = true; break;
                case "startDate": start = Date(sub.ReadElementContentAsString()); break;
                case "endDate": end = Date(sub.ReadElementContentAsString()); break;
                case "instant": instant = Date(sub.ReadElementContentAsString()); break;
            }
        }
        if (dimensional) return null;
        if (end is { } e) return (id, start, e);
        return instant is { } i ? (id, null, i) : null;
    }

    private static (string Id, string Measure)? ReadUnit(XmlReader r)
    {
        var id = r.GetAttribute("id") ?? "";
        var measures = new List<string>();
        var divide = false;
        using var sub = r.ReadSubtree();
        while (sub.Read())
        {
            if (sub.NodeType != XmlNodeType.Element) continue;
            if (sub.LocalName == "divide") divide = true;
            else if (sub.LocalName == "measure") measures.Add(sub.ReadElementContentAsString().Trim());
        }
        if (divide || measures.Count != 1) return null;   // USD per share and the like
        var m = measures[0];
        return (id, m[(m.IndexOf(':') + 1)..]);
    }

    private static string Prefix(string ns, string declared)
    {
        if (ns.Contains("fasb.org/us-gaap", StringComparison.OrdinalIgnoreCase)) return "us-gaap";
        if (ns.Contains("ifrs.org", StringComparison.OrdinalIgnoreCase) && ns.Contains("ifrs-full", StringComparison.OrdinalIgnoreCase)) return "ifrs-full";
        if (ns.Contains("xbrl.sec.gov/dei", StringComparison.OrdinalIgnoreCase)) return "dei";
        if (ns.Contains("fasb.org/srt", StringComparison.OrdinalIgnoreCase)) return "srt";
        return declared.Length > 0 ? declared : "ext";
    }

    private static DateOnly? Date(string s) =>
        DateOnly.TryParseExact(s.Trim()[..Math.Min(10, s.Trim().Length)], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
}
