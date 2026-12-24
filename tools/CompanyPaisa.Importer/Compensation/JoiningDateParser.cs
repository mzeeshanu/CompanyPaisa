using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace CompanyPaisa.Importer.Compensation;

public sealed record ParsedJoining(int Year, DateOnly? On, string Evidence);

/// <summary>
/// Finds when an officer joined the company in the text of its proxy statement, with fixed rules, no AI (CP-153). The words
/// must be about this person and this company; when the text gives several dates the earliest counts, so someone who left
/// and came back, or was promoted, isn't taken for a newcomer.
/// </summary>
public static partial class JoiningDateParser
{
    /// <summary>How far after "joined" its date may stand.</summary>
    private const int MaxToDate = 110;

    /// <param name="text">The filing as plain text on one line (<see cref="OneLine"/>).</param>
    /// <param name="firstPaid">The first year the company reported paying them.</param>
    public static ParsedJoining? Find(string text, string name, string company, int firstPaid)
    {
        // Table cells leave bits behind: "Michael Quartieri (", "Mike Otworth .....".
        var surname = Suffix().Replace(name, "").TrimEnd('(', '|', '.', ' ') is { Length: > 0 } clean ? NewHireParser.Surname(clean) : "";
        if (surname.Length < 2 || !char.IsLetter(surname[0])) return null;
        // With its capitals: "May", "Alt" and "Fox" are ordinary words too.
        if (surname.Equals(surname.ToUpperInvariant(), StringComparison.Ordinal)) surname = surname[..1] + surname[1..].ToLowerInvariant();
        var own = HireBackgroundReader.OwnNames(company);
        var dated = new List<ParsedJoining>();
        ParsedJoining? undated = null;
        foreach (Match at in Regex.Matches(text, $@"\b(?:{Regex.Escape(surname)}|{Regex.Escape(surname.ToUpperInvariant())})\b"))
        {
            // Up to the next person: a biography, a footnote, a line of the letter agreements section.
            var start = at.Index + at.Length;
            var ahead = text[start..Math.Min(text.Length, start + 700)];
            if (NextPerson().Matches(ahead).FirstOrDefault(m => !m.Groups["surname"].Value.Equals(surname, StringComparison.OrdinalIgnoreCase)) is { } next)
                ahead = ahead[..next.Index];
            if (!Worth.Any(w => ahead.Contains(w, StringComparison.OrdinalIgnoreCase))) continue;
            foreach (Match m in Joined().Matches(ahead))
            {
                // "joined … May 2023": the date within the same clause, without a promotion or another job in between.
                var after = ahead[(m.Index + m.Length)..Math.Min(ahead.Length, m.Index + m.Length + MaxToDate)];
                if (ClauseEnd().Match(after) is { Success: true } stop) after = after[..stop.Index];
                if (FirstDate().Match(after) is not { Success: true } date || Date(date.Value) is not { } d) continue;
                // "hired after June 30, 2003" says when they weren't there yet, not when they came.
                if (Relative().IsMatch(after[..date.Index])) continue;
                // "Prior to joining us, Mr. Cheng was at Cenntro, an EV company. He joined the company in 2021": that company, not this one.
                if (LowerCaseCompany().IsMatch(after) && (d.Year < firstPaid - 1 || EarlierJob().IsMatch(text[Math.Max(0, at.Index - 200)..(start + m.Index)]))) continue;
                // "various roles at Alnylam since joining in 2006": the company just named.
                if (NoCompany().IsMatch(after) && AtCompany().Matches(ahead[..m.Index]).LastOrDefault() is { } at2 && own.Match(ahead, at2.Index) is not { Success: true }) continue;
                if (!About(ahead[..m.Index]) || OtherCompany(after, m.Value, own)) continue;
                dated.Add(new(d.Year, d.On, Around(text, at.Index, start + m.Index + m.Length + date.Index + date.Length)));
            }
            // "On May 3, 2023, Mr. Lee joined the Company": the date comes first.
            if (JoinedNow().Match(ahead) is { Success: true } now && !OtherCompany(ahead[now.Groups["verb"].Length..], now.Groups["verb"].Value, own)
                && DateBefore().Match(text[Math.Max(0, at.Index - 60)..at.Index]) is { Success: true } before && Date(before.Groups["date"].Value) is { } b)
                dated.Add(new(b.Year, b.On, Around(text, at.Index - before.Length, start + now.Length)));
            // A joining bonus or new-hire award in the first year they were paid.
            if (undated is null && NewHire().Match(ahead) is { Success: true, Index: <= MaxToDate } hire && !Elsewhere().IsMatch(ahead[..hire.Index]))
                undated = new(firstPaid, null, Around(text, at.Index, start + hire.Index + hire.Length));
        }
        return dated.Where(d => d.Year <= firstPaid + 1).OrderBy(d => d.Year).ThenBy(d => d.On ?? new DateOnly(d.Year, 12, 31)).FirstOrDefault() ?? undated;
    }

    /// <summary>
    /// A filing's text on one line, without tags or invisible characters. One pass: proxies run to several megabytes and
    /// thousands are read. Inline tags vanish (they can split a word); any other tag separates words.
    /// </summary>
    public static string OneLine(string html)
    {
        var plain = new StringBuilder(html.Length / 3);
        for (var i = 0; i < html.Length; i++)
        {
            if (html[i] != '<') { plain.Append(html[i]); continue; }
            var end = html.IndexOf('>', i);
            if (end < 0) break;
            var tag = html.AsSpan(i + 1, end - i - 1).TrimStart('/');
            if (tag.StartsWith("style", StringComparison.OrdinalIgnoreCase) && html[i + 1] != '/' && html.IndexOf("</style", end, StringComparison.OrdinalIgnoreCase) is > 0 and var close)
                end = html.IndexOf('>', close) is > 0 and var e ? e : close;
            else if (!Inline.Any(t => IsTag(html.AsSpan(i + 1, end - i - 1).TrimStart('/'), t))) plain.Append(' ');
            i = end;
        }
        var text = WebUtility.HtmlDecode(plain.ToString());
        plain.Clear();
        foreach (var c in text)
        {
            if (c is '\u200B' or '\u200C' or '\u200D' or '\uFEFF') continue;
            if (!char.IsWhiteSpace(c)) plain.Append(c is '\u2019' ? '\'' : c);
            else if (plain.Length > 0 && plain[^1] != ' ') plain.Append(' ');
        }
        return plain.ToString();
    }

    private static readonly string[] Inline = ["span", "font", "b", "i", "u", "em", "strong", "a", "ix:nonnumeric", "ix:nonfraction", "ix:continuation"];

    private static bool IsTag(ReadOnlySpan<char> tag, string name) =>
        tag.StartsWith(name, StringComparison.OrdinalIgnoreCase) && (tag.Length == name.Length || char.IsWhiteSpace(tag[name.Length]));

    /// <summary>Without one of these words there is nothing to find (checked first because it is much quicker).</summary>
    private static readonly string[] Worth = ["join", "hire", "employment", "start date", "sign", "inducement", "whole", "buy"];

    /// <summary>
    /// Whether what stands between the name and "joined" keeps them its subject: the same sentence without another verb of
    /// its own ("Mr. Lee, 52, ..."), or later in their biography with "he", "she" ("He joined the Company in…").
    /// </summary>
    private static bool About(string between)
    {
        var sentence = between.LastIndexOf(". ", StringComparison.Ordinal);
        return sentence < 0 ? between.Length <= 160 && !between.Contains("which", StringComparison.Ordinal) : Pronoun().IsMatch(between[(sentence + 2)..]);
    }

    /// <summary>"joined Spirit AeroSystems in 2006" and "joined our Board in 2015" aren't joining this company.</summary>
    private static bool OtherCompany(string after, string verb, Regex own)
    {
        after = after.TrimStart();
        if (BoardSeat().IsMatch(after)) return true;
        if (!verb.StartsWith("join", StringComparison.OrdinalIgnoreCase))
            return With().Match(after) is { Success: true } with && !(own.Match(after, with.Index) is { Success: true } o && o.Index <= with.Index + with.Length + 4);
        return !(own.Match(after) is { Success: true, Index: < 5 } || Here().IsMatch(after));
    }

    private static (int Year, DateOnly? On)? Date(string s)
    {
        s = Spaces().Replace(s.Replace(",", " "), " ").Replace(" of ", " ").Trim();
        if (s.Length == 4) return (int.Parse(s, CultureInfo.InvariantCulture), null);
        if (DateOnly.TryParseExact(s, ["MMMM d yyyy", "MMMM yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return (d.Year, d);
        return null;
    }

    private static string Around(string text, int from, int to)
    {
        from = Math.Max(0, from);
        var s = text[from..Math.Min(text.Length, to)].Trim();
        return s.Length <= 300 ? s : "…" + s[^300..];
    }

    private const string DatePattern = @"(?:(?:January|February|March|April|May|June|July|August|September|October|November|December)\s+(?:\d{1,2}\s*,?\s+)?(?:of\s+)?(?:19|20)\d\d|(?:19|20)\d\d)\b";
    private const string Verb = @"(?<verb>joined|joining|rejoined|re-joined|commenced\s+(?:his\s+|her\s+)?employment|began\s+(?:his\s+|her\s+)?employment|was\s+hired|were\s+hired|hire\s+date|start\s+date|commencement\s+of\s+(?:his\s+|her\s+)?employment|employment\s+(?:commenced|began|start(?:ed)?(?:\s+date)?))";

    [GeneratedRegex(@"\b" + Verb + @"\b", RegexOptions.IgnoreCase)]
    private static partial Regex Joined();

    [GeneratedRegex(@"\b" + DatePattern)]
    private static partial Regex FirstDate();

    [GeneratedRegex(@"\b(?:after|before|prior\s+to)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Relative();

    /// <summary>Another sentence, footnote or table row between a name and a joining bonus: it may be someone else's.</summary>
    [GeneratedRegex(@"\.\s|\(\w\)|\d,\d{3}\s+\$?\s*\d|\b(?:which|recognize|attract)\b")]
    private static partial Regex Elsewhere();

    [GeneratedRegex(@"[;.]|\b(?:promoted|appointed|became|elected|named|resign\w*|left|terminat\w*|where|until)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ClauseEnd();

    [GeneratedRegex(@"^\s*(?<verb>joined|commenced\s+(?:his\s+|her\s+)?employment|began\s+(?:his\s+|her\s+)?employment|was\s+hired)\b", RegexOptions.IgnoreCase)]
    private static partial Regex JoinedNow();

    [GeneratedRegex(@"\b(?:On|In|Effective(?:\s+as\s+of)?|Since)\s+(?<date>" + DatePattern + @")\s*,\s*(?:(?:Mr|Ms|Mrs|Dr)\.\s*)?(?:[A-Z][\w.\-]*\s+){0,3}$")]
    private static partial Regex DateBefore();

    [GeneratedRegex(@"\b(?:sign-?\s?on|signing\s+bonus|new[\s-]hire\s+(?:equity|award|grant|bonus|RSU|PSU|option|stock)\w*|inducement\s+(?:grant|award|equity)|make-?whole|buy-?out\s+award)", RegexOptions.IgnoreCase)]
    private static partial Regex NewHire();

    [GeneratedRegex(@"\b(?:Mr|Ms|Mrs|Dr|Messrs)\.\s+(?<surname>[A-Z][\w'\-]+)")]
    private static partial Regex NextPerson();

    [GeneratedRegex(@"^(?:\S+\s+){0,4}?(?:[Hh]e|[Ss]he|[Hh]is|[Hh]er|who)\b|^\s*(?:Prior\s+to|Before|Since)\b")]
    private static partial Regex Pronoun();

    [GeneratedRegex(@"^\s*(?:in|on)\b")]
    private static partial Regex NoCompany();

    [GeneratedRegex(@"\b(?:at|with|for)\s+(?=[A-Z][a-z])(?!the\b|January|February|March|April|May|June|July|August|September|October|November|December)")]
    private static partial Regex AtCompany();

    [GeneratedRegex(@"^\s*the\s+(?:company|firm|bank|organization)\b")]
    private static partial Regex LowerCaseCompany();

    [GeneratedRegex(@"\b(?:prior\s+to|before|previously|formerly)\b", RegexOptions.IgnoreCase)]
    private static partial Regex EarlierJob();

    [GeneratedRegex(@"^(?:our|the|its)?\s*(?:Company's\s+|\w+'s\s+)?(?:Board|board)\b")]
    private static partial Regex BoardSeat();

    [GeneratedRegex(@"\bwith\s+(?=[A-Z])")]
    private static partial Regex With();

    [GeneratedRegex(@"^(?:us\b|our\b|in\b|on\b|as\b|effective\b|during\b|the\s+(?:[Cc]ompany|[Bb]ank|[Ff]irm|[Oo]rganization|executive|leadership)\b)")]
    private static partial Regex Here();

    [GeneratedRegex(@"\s*\([^)]*(?:\)|$)|,?\s+(?:M\.?D\.?|Ph\.?\s?D\.?|SCE|CPA|Esq\.?)\s*$")]
    private static partial Regex Suffix();

    [GeneratedRegex(@"[\s\u200B-\u200D\uFEFF\u00A0]+")]
    private static partial Regex Spaces();
}
