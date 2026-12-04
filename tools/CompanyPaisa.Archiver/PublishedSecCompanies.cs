using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Archiver;

/// <summary>A company the site publishes, with an SEC CIK its figures come from.</summary>
public sealed record SecCompany(string CompanyId, string Cik);

/// <summary>
/// Which companies to archive and read: every SEC company in the published database (data/companypaisa.db), once for
/// each CIK its figures cite. Usually one; a company that reorganised under a new holding company has two (ExxonMobil:
/// 34088, then ExxonMobil Holdings 2115436), and its earlier annual reports are filed under the old one.
/// </summary>
public static partial class PublishedSecCompanies
{
    public static IReadOnlyList<SecCompany> Read(string databaseFile)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databaseFile, Mode = SqliteOpenMode.ReadOnly }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            SELECT DISTINCT c.company_id, f.url
            FROM companies c
            JOIN financials x ON x.company_id = c.company_id AND x.market = c.market
            JOIN filings f ON f.id = x.filing_id
            WHERE c.market = 'sec'
            """;
        using var r = cmd.ExecuteReader();
        var set = new HashSet<SecCompany>();
        while (r.Read())
            if (CikOf(r.IsDBNull(1) ? null : r.GetString(1)) is { } cik)
                set.Add(new SecCompany(r.GetString(0), cik));
        return set.OrderBy(c => c.CompanyId, StringComparer.Ordinal).ThenBy(c => long.Parse(c.Cik)).ToList();
    }

    /// <summary>The CIK in a filing link: "~sec/320193/…" or ".../edgar/data/320193/…".</summary>
    public static string? CikOf(string? url) => url is not null && CikInUrl().Match(url) is { Success: true } m ? m.Groups[1].Value : null;

    [GeneratedRegex(@"(?:~sec/|/edgar/data/)(\d+)/")]
    private static partial Regex CikInUrl();
}
