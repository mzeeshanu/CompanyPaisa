namespace CompanyPaisa.Extraction;

/// <summary>The figures the audit checks. More measures are added here, each read by every reader that can.</summary>
public enum Measure { Revenue, NetIncome }

/// <summary>
/// One figure as one reader saw it in one filing, with everything needed to find it again: the company, the filing,
/// the period, the XBRL concept and the line's printed label.
/// </summary>
/// <param name="Reader">Which reader: "A" company facts as filed, "B" the statement as presented, "C" EdgarTools.</param>
/// <param name="Cik">The company the figure is for (10 digits). For a joint filing, each company gets its own readings.</param>
/// <param name="Accession">The filing the figure comes from.</param>
/// <param name="Form">The filing's form (10-K, 20-F, …).</param>
/// <param name="Filed">The day it was filed.</param>
/// <param name="Measure">Which figure.</param>
/// <param name="Start">The period's first day (null if the source gives only its end).</param>
/// <param name="End">The period's last day: the fiscal year end.</param>
/// <param name="Value">In units of <paramref name="Unit"/>, unscaled (dollars, not millions).</param>
/// <param name="Unit">The currency (ISO code).</param>
/// <param name="Concept">The XBRL concept with its prefix, e.g. us-gaap:Revenues.</param>
/// <param name="Label">The line's label as printed, when the reader sees one.</param>
/// <param name="Headline">True for the reader's choice of the figure for this measure and period; false for an
/// alternative it also saw (another revenue concept in the same filing, say).</param>
/// <param name="Note">How the reader got there, when that isn't obvious (e.g. "value from the R page; not in the instance").</param>
public sealed record Reading(string Reader, string Cik, string Accession, string Form, DateOnly Filed, Measure Measure,
    DateOnly? Start, DateOnly End, decimal Value, string Unit, string Concept, string? Label, bool Headline, string? Note = null);

/// <summary>What a reader is given: one archived filing, read for one company.</summary>
/// <param name="Cik">The company (10 digits). Usually the filing's own; another company's for a joint filing.</param>
/// <param name="Accession">The filing.</param>
/// <param name="Form">10-K, 20-F, ….</param>
/// <param name="Filed">The day it was filed.</param>
/// <param name="Documents">The filing's archived files.</param>
/// <param name="CompanyFacts">The company's newest company-facts snapshot, parsed once per company (null if none).</param>
public sealed record FilingInput(string Cik, string Accession, string Form, DateOnly Filed, IFilingDocuments Documents,
    CompanyFacts? CompanyFacts);

/// <summary>A filing's archived files, by their names in the filing folder (e.g. R3.htm). Bytes are as the SEC sent them.</summary>
public interface IFilingDocuments
{
    IReadOnlyList<string> Names { get; }
    byte[]? Read(string name);
}

/// <summary>Turns one filing into readings. A pure function of its input: no files, network or clock.</summary>
public interface IFactReader
{
    /// <summary>"A", "B" or "C".</summary>
    string Name { get; }

    IReadOnlyList<Reading> Read(FilingInput filing);
}
