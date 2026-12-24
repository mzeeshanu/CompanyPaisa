using System.Text.RegularExpressions;
using CompanyPaisa.Contracts;

namespace CompanyPaisa.Importer.Compensation;

/// <summary>Where a newly appointed officer came from, as the announcement itself puts it.</summary>
/// <param name="PreviousEmployer">Their last job outside the company, as written; only for <see cref="HireOrigin.Outside"/>.</param>
/// <param name="Evidence">The sentence the answer was read from.</param>
public sealed record HireBackground(HireOrigin Origin, string? PreviousEmployer, string? Evidence)
{
    public static readonly HireBackground Unknown = new(HireOrigin.Unknown, null, null);
}

/// <summary>
/// Reads an appointed officer's background from an 8-K's Item 5.02 with fixed rules, no AI: did they come from outside, or
/// were they already at the company? Filings tell a career newest job first, so the first job named decides. Anything that
/// doesn't clearly say one or the other is Unknown rather than a guess (CP-154).
/// </summary>
public static partial class HireBackgroundReader
{
    private const int MaxEvidence = 400;

    /// <param name="company">The company's name, so its own name in the text ("joined Ball in 2019") isn't taken for another employer.</param>
    public static HireBackground Read(string html, string name, string company, DateOnly filed)
    {
        var section = NewHireParser.Item502(NewHireParser.PlainText(html));
        if (section is null) return HireBackground.Unknown;
        var surname = NewHireParser.Surname(name);
        var own = OwnNames(company);
        var sentences = Sentences(section);

        if (sentences.FirstOrDefault(s => Promotion(s, surname)) is { } promoted) return new(HireOrigin.Promoted, null, Short(promoted));

        var mine = About(sentences, surname);
        var past = false;      // they once worked here; whether they still do isn't clear
        var missed = false;    // a job was described that these rules couldn't place
        var unnamed = false;   // a job was described without saying where: usually one at this company
        HireBackground? outside = null;
        foreach (var s in mine)
        {
            if (Terms().IsMatch(s) || !Job().IsMatch(s)) continue;
            var here = AtCompany(s, own, surname, filed);
            // "…has served as the Company's Chief Accounting Officer since 2021", wherever it stands in the biography.
            if (here == Here.Current) return new(HireOrigin.Promoted, null, Short(s));
            if (outside is not null) continue;
            var employer = Employer(s, own, surname);
            if (here == Here.Past) { past = true; continue; }
            if (employer is not null || JoinsFrom().IsMatch(s))
                outside = past ? HireBackground.Unknown : (unnamed || missed && EarlierJob().IsMatch(s)) && !JoinsFrom().IsMatch(s) ? HireBackground.Unknown : new(HireOrigin.Outside, employer, Short(s));
            else
            {
                missed |= !BeforeJoining().IsMatch(s);
                unnamed |= Held().IsMatch(s) && !BeforeJoining().IsMatch(s) && !NotStaff().IsMatch(s) && !Appointing().IsMatch(s);
            }
        }
        return outside ?? HireBackground.Unknown;
    }

    /// <summary>The sentences about this person: those naming them, and the "he", "she" ones that follow.</summary>
    private static List<string> About(IReadOnlyList<string> sentences, string surname)
    {
        var mine = new List<string>();
        var on = false;
        var word = new Regex($@"\b{Regex.Escape(surname)}\b");
        foreach (var s in sentences)
        {
            var at = word.Match(s);
            var other = OtherPerson().Matches(s).FirstOrDefault(m => m.Groups["surname"].Value != surname);
            if (at.Success) on = other is null || at.Index < other.Index;
            else if (other is not null) on = false;
            if (on) mine.Add(s);
        }
        return mine;
    }

    private static bool Promotion(string s, string surname) =>
        Promoted().Matches(s).Any(m => Regex.IsMatch(s[m.Index..Math.Min(s.Length, m.Index + 90)], $@"\b{Regex.Escape(surname)}\b")) ||
        Regex.IsMatch(s, $@"\b{Regex.Escape(surname)}\b[^.;]{{0,60}}\b(?:has\s+been|was|is\s+being|will\s+be|been)\s+(?:internally\s+)?promoted\b");

    /// <summary>Whether the person named closest before this point is another one ("to succeed Tim Adams, who has served as…").</summary>
    private static bool OfSomeoneElse(string s, int at, string surname)
    {
        var last = Named().Matches(s[..at]).LastOrDefault();
        return last is not null && last.Groups["surname"].Value != surname && !last.Value.Contains(surname, StringComparison.Ordinal);
    }

    private enum Here { No, Past, Current }

    /// <summary>
    /// Whether the sentence puts them at this company already. A seat on its board, consulting for it, and the job being
    /// announced don't count.
    /// </summary>
    private static Here AtCompany(string s, Regex own, string surname, DateOnly filed)
    {
        if (JoinedOwn(own).Match(s) is { Success: true } joined)
        {
            // "Prior to joining the Company, he…" says nothing; "…in 2019" says they were here then.
            var year = Year().Match(s[joined.Index..Math.Min(s.Length, joined.Index + joined.Length + 40)]);
            if (year.Success && int.Parse(year.Value) < filed.Year && !Regex.IsMatch(s[..joined.Index], @"\bwill\b|\bto\s+$"))
                return Regex.IsMatch(s, @"\buntil\b") ? Here.Past : Here.Current;
        }
        foreach (Match m in OwnJob(own).Matches(s))
        {
            var text = m.Value;
            if (OfSomeoneElse(s, m.Index, surname) || NotStaff().IsMatch(text) || Appointing().IsMatch(s[..(m.Index + m.Length)])) continue;
            var after = text + s[(m.Index + m.Length)..Math.Min(s.Length, m.Index + m.Length + 160)];
            return Since().IsMatch(after) || Since().IsMatch(s[..m.Index]) || Now().IsMatch(text) ? Here.Current : Here.Past;
        }
        return Here.No;
    }

    /// <summary>
    /// The employer named in a sentence about a job: "served as Vice President of Finance at Amazon", "Chief Accounting
    /// Officer of Superior Industries International, Inc." The words after "of" can be part of the title, so a name counts
    /// only when something marks it as one: "at" or "joins from" before it, a company ending, a ticker, a date or a
    /// description after it.
    /// </summary>
    private static string? Employer(string s, Regex own, string surname)
    {
        var from = JoinsFrom().Match(s) is { Success: true } joins ? Math.Min(joins.Index, Job().Match(s).Index) : Job().Match(s).Index;
        foreach (Match m in Place().Matches(s, from))
        {
            var name = m.Groups["name"].Value.Trim(' ', ',', '&');
            if (OfSomeoneElse(s, m.Index, surname) || own.IsMatch(name) || NotAnEmployer().IsMatch(name) || Months().IsMatch(name)) continue;
            var after = s[(m.Index + m.Length)..];
            var marked = m.Groups["at"].Value.ToLowerInvariant() is "at" or "with" or "joining" or "joined" or "joins from" or "employed by" || CompanyEnding().IsMatch(name) || Marked().IsMatch(after);
            if (!marked) continue;
            // "member of the Board of Directors of Fastly, Inc.", "Dana's Off-Highway Drive and Motion Systems"
            if (Department().IsMatch(name) && name.LastIndexOf(" of ", StringComparison.Ordinal) is > 0 and var of) name = name[(of + 4)..];
            if (Regex.Match(name, @"^(?<owner>[A-Z][\w&\-]+)'s\s+(?<rest>.+)") is { Success: true } owned && Department().IsMatch(owned.Groups["rest"].Value)) name = owned.Groups["owner"].Value;
            name = Regex.Replace(name, @"\s*,?\s+(?:from|since|and|where|a|an|the)$", "").Trim(' ', ',');
            name = Regex.Replace(name, @"(?<=\w{4})'s$|\s+[A-Z]$", "");
            if (PlaceName().IsMatch(name)) continue;
            return name.Length is >= 2 and <= 80 ? name : null;
        }
        return null;
    }

    /// <summary>The company as the filing calls it: "the Company", its full name, its first distinctive word.</summary>
    internal static Regex OwnNames(string company)
    {
        var words = company.Split([' ', ',', '/'], StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim('.')).Where(w => w.Length > 0).ToList();
        while (words.Count > 1 && CompanyWord().IsMatch(words[^1])) words.RemoveAt(words.Count - 1);
        var first = words.FirstOrDefault(w => !w.Equals("The", StringComparison.OrdinalIgnoreCase)) ?? company;
        var names = new List<string> { @"[Tt]he\s+(?:Company|Bank|Corporation|Registrant|Partnership|Trust|Firm)", "(?i:" + string.Join(@"\W+", words.Select(Regex.Escape)) + ")" };
        // A common word ("First", "American") would match other companies' names too.
        if (words.Count == 1 || first.Length >= 5 && !CommonWord().IsMatch(first)) names.Add("(?i:" + Regex.Escape(first) + ")");
        return new Regex($@"\b(?:{string.Join('|', names)})\b(?!\s+(?:of\s+New\s+York|of\s+America))");
    }

    /// <summary>"joined the Company", "his return to Tyson", "been with the Company".</summary>
    private static Regex JoinedOwn(Regex own) => new($@"\b(?:joined|joining|employed\s+(?:by|with)|return(?:ed)?\s+to|been\s+with)\s+{own}");

    /// <summary>"served as the Company's X", "X of the Company", "roles at the Company".</summary>
    private static Regex OwnJob(Regex own) => new(
        $@"\b(?:serv(?:ed|es|ing)|been|was|is|held|holds|worked|works|employed)\b[^.;]{{0,140}}?(?:{own}(?:'s|')\s+[^,.;]{{0,60}}|\b(?:of|at|with|for|by|within)\s+{own}|\bas\s+our\s)");

    private static List<string> Sentences(string section) =>
        SentenceEnd().Split(section).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

    private static string Short(string s) => s.Length <= MaxEvidence ? s : s[..MaxEvidence].TrimEnd() + "…";

    // ---------- Patterns ----------

    [GeneratedRegex(@"\b[Pp]romot(?:ed|ion|e|es)\b")]
    private static partial Regex Promoted();

    [GeneratedRegex(@"\b(?:serv(?:ed|es|ing)|has\s+been|had\s+been|was|worked|works|held|holds|spent|joins|joined|joining|employed|led|is\s+(?:currently\s+)?(?:the|a|an)\b|is\s+currently)")]
    private static partial Regex Job();

    /// <summary>Pay terms, legal boilerplate and what will happen, not their career so far.</summary>
    [GeneratedRegex(@"\b(?:severance|terminat\w+|Item\s+40\d|family\s+relationship|Employment\s+Agreement|Offer\s+Letter|salary|bonus|RSUs?|PSUs?|vest\w*|granted|awards?|eligible|entitled|arrangements?|indemnif\w+|Exhibit|press\s+release|Metrics?|stockholder|shareholder|(?:step)?son|(?:step)?daughter|brother|sister|spouse|husband|wife|nephew|niece|in-law|so\s+long\s+as|determined\s+that|also\s+serves\s+as\s+the\s+principal|as\s+long\s+as)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Terms();

    /// <summary>The announcement itself or the person being replaced, not a job already held.</summary>
    [GeneratedRegex(@"\b(?:appoint(?:ed|s|ing)?|named|elected|succeed(?:s|ed|ing)?|replac(?:e|es|ed|ing)|will|to\s+serve)\b")]
    private static partial Regex Appointing();

    [GeneratedRegex(@"\b(?:serv(?:ed|es|ing)|held|holds)\b")]
    private static partial Regex Held();

    [GeneratedRegex(@"\bjoins\s+(?:the\s+Company\s+|[A-Z][\w&.\-]*\s+(?:[A-Z][\w&.\-]*\s+){0,3})?from\b|\bjoin(?:s|ing)?\s+(?:the\s+Company|[A-Z][\w&.\-]*)\s+(?:from|after)\b|(?:[Pp]rior\s+to|[Bb]efore)\s+(?:joining\s+the\s+Company|his\s+appointment|her\s+appointment|this\s+appointment)")]
    private static partial Regex JoinsFrom();

    [GeneratedRegex(@"(?:[Pp]rior\s+to|[Bb]efore)\s+(?:joining|that|this|his|her)")]
    private static partial Regex BeforeJoining();

    [GeneratedRegex(@"\b(?:Dr|Mr|Ms|Mrs)\.\s+(?<surname>[A-Z][A-Za-z'\-]+)")]
    private static partial Regex OtherPerson();

    [GeneratedRegex(@"\b(?:(?:Dr|Mr|Ms|Mrs)\.\s+(?<surname>[A-Z][A-Za-z'\-]+)|[A-Z][a-z]+\s+(?:[A-Z]\.\s+)?(?<surname>[A-Z][A-Za-z'\-]+)(?=(?:,\s+(?:Jr\.|Sr\.|II|III|IV))?,?\s+(?:who|age|aged|\d\d|notified|has|had|resigned|retired|informed|stepped|the\s+Company's|as)\b))")]
    private static partial Regex Named();

    [GeneratedRegex(@"^(?:Prior\s+(?:to\s+(?:that|this|his|her|these)|thereto)|Before\s+that|Earlier|Previously)|^(?:He|She)\s+also\b")]
    private static partial Regex EarlierJob();

    [GeneratedRegex(@"\b(?:board|committee|director(?!\s+of\b)|trustee|consult\w*|advis\w+|contractor|fractional|observer)\b", RegexOptions.IgnoreCase)]
    private static partial Regex NotStaff();

    [GeneratedRegex(@"\b(?:since|to\s+(?:the\s+)?present|until\s+(?:the\s+)?(?:present|his|her)|currently)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Since();

    [GeneratedRegex(@"^(?:is|serves|holds|works)\b|\bcurrent(?:ly)?\b")]
    private static partial Regex Now();

    [GeneratedRegex(@"\b(?:19|20)\d\d\b")]
    private static partial Regex Year();

    private const string Word = @"(?:[A-Z][\w&'\-]*(?:\.(?:com|ai|io))?|[a-z]+[A-Z]\w*|lululemon|onsemi|\d+[A-Z]\w*|&|of(?=\s+[A-Z])|the(?=\s+[A-Z])|and(?=\s+[A-Z][\w\-]+,?\s+(?:Inc|LLC|Co|Corp|Company|LLP)))";

    [GeneratedRegex(@"\b(?<at>[Aa]t|[Ww]ith|served|founded|[Oo]f|[Ff]or|[Jj]oining|[Jj]oined|joins\s+from|employed\s+by|from)\s+(?:the\s+)?(?<name>" + Word + @"(?:\s+" + Word + @"){0,7}(?:,?\s+(?:Inc|LLC|L\.L\.C|Ltd|LLP|LP|L\.P|Corp|Co|N\.A|plc|PLC|S\.A)\b\.?)?)")]
    private static partial Regex Place();

    [GeneratedRegex(@"\b(?:Inc|LLC|L\.L\.C|Ltd|LLP|LP|L\.P|Corp|Corporation|Co|Company|plc|PLC|N\.A|S\.A|Group|Holdings|Partners|Bank|University|Technologies|Pharmaceuticals|Therapeutics)\.?$")]
    private static partial Regex CompanyEnding();

    /// <summary>What follows a company's name rather than a department's: a ticker or short name, a description, dates.</summary>
    [GeneratedRegex(@"^\s*(?:\(|,?\s*(?:an?|the)\s+[a-z]|,?\s*(?:from|since|until|where|which|between|beginning)\b|,?\s+(?:and\s+)?(?:its|a)\s+)")]
    private static partial Regex Marked();

    [GeneratedRegex(@"^(?:Finance|Financial|Defense|Technical|Audience|Consumer|Network|Companies|Registrant|Regenerative|Project|Separation|Transition|Effective|Wholesale|Institutional|Enterprise|Security|Services|Operations?|Sales|Marketing|Human|Business|Corporate|Strateg\w+|Accounting|Technology|Information|Investor|Legal|Product\w*|Engineering|Commercial|Supply|Global|North\s+America|Americas?|EMEA|Europe|Asia|International|Research|Clinical|Medical|Development|Regulatory|Treasury|Tax|Internal|External|Real\s+Estate|Capital\s+Markets|Digital|Data|Risk|Compliance|Customer|People|Talent|Retail|Manufacturing|Investments?|Board|Directors?|Chief|President|Vice|Senior|Executive|Officer|The\s+Board|Audit|Compensation|Item|Form|SEC|Securities|Nasdaq|NASDAQ|NYSE|Mr|Ms|Dr|Mrs|He|She|Company|M&A|FP&A|Strategic|Government|Public|Planning|Growth|Revenue|Merchandising|Stores?|Brand|Quality|Section|US|U|United\s+States|Fortune)\b")]
    private static partial Regex Department();

    [GeneratedRegex(@"^(?:Finance|Financial|Defense|Technical|Audience|Consumer|Network|Companies|Registrant|Regenerative|Project|Separation|Transition|Effective|Wholesale|Institutional|Enterprise|Security|Services|Operations?|Sales|Marketing|Human|Business|Corporate|Strateg\w+|Accounting|Technology|Information|Investor|Legal|Product\w*|Engineering|Commercial|Supply|Global|North\s+America|Americas?|EMEA|Europe|Asia|International|Research|Clinical|Medical|Development|Regulatory|Treasury|Tax|Internal|External|Real\s+Estate|Capital\s+Markets|Digital|Data|Risk|Compliance|Customer|People|Talent|Retail|Manufacturing|Investments?|Board|Directors?|Chief|President|Vice|Senior|Executive|Officer|The\s+Board|Audit|Compensation|Item|Form|SEC|Securities|Nasdaq|NASDAQ|NYSE|Mr|Ms|Dr|Mrs|He|She|Company|M&A|FP&A|Strategic|Government|Public|Planning|Growth|Revenue|Merchandising|Stores?|Brand|Quality|Section|US|U|United\s+States|Fortune)\b(?!.*\b(?:Inc|LLC|Ltd|LLP|Corp|Corporation|Company|Co|plc|Group|Holdings|Bank|Partners)\b)")]
    private static partial Regex NotAnEmployer();

    [GeneratedRegex(@"^(?:(?:North|South|Latin)\s+America|America|Asia|Europe|London|Washington|Austin|New\s+York|Texas|California|Canada|China|India)$")]
    private static partial Regex PlaceName();

    [GeneratedRegex(@"^(?:January|February|March|April|May|June|July|August|September|October|November|December|Q[1-4]|Fiscal)\b")]
    private static partial Regex Months();

    [GeneratedRegex(@"^(?:Inc|Corp|Corporation|Co|Company|LLC|Ltd|Limited|PLC|Plc|plc|Holdings?|Group|Trust|LP|L\.P|N\.A|DE|NEW|MD|NY|NV|VA|DEL|Delaware|The|/.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex CompanyWord();

    [GeneratedRegex(@"^(?:First|American|National|United|General|International|Global|Southern|Northern|Western|Eastern|Pacific|Atlantic|Capital|Community|Central|Health|Healthcare|Energy|Financial|Bank|Advanced|Applied|Digital|Universal|Standard|Texas|California|Great|Green|Royal|Union)$", RegexOptions.IgnoreCase)]
    private static partial Regex CommonWord();

    /// <summary>As <see cref="NewHireParser"/>'s, but company endings and "N.A." don't end a sentence.</summary>
    [GeneratedRegex(@"(?<!\b(?:Mr|Ms|Mrs|Dr|Inc|Co|Corp|Ltd|Jr|Sr|No|St|U\.S|N\.A|S\.A|L\.P|[A-Z]))[.;]\s+(?=[A-Z""(])|(?<=\b(?:Inc|Corp|Ltd|Co|N\.A|L\.P)\.)\s+(?=(?:Prior|Previously|Before|From|He|She|Mr\.|Ms\.|Dr\.|In\s|Earlier|There|Pursuant|On\s))")]
    private static partial Regex SentenceEnd();
}
