using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace CompanyPaisa.Archiver;

/// <summary>A company the site publishes, with the SEC CIK its figures come from.</summary>
public sealed record SecCompany(string CompanyId, string Cik);

/// <summary>Which companies to archive: every SEC company in the published database (data/companypaisa.db), with the CIK
/// of the filing its newest figures cite (as tools/edgar/extract.py does).</summary>
public static partial class PublishedSecCompanies
{
    public static IReadOnlyList<SecCompany> Read(string databaseFile)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databaseFile, Mode = SqliteOpenMode.ReadOnly }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        // SQLite takes the bare f.url from the row holding max(fiscal_year).
        cmd.CommandText = """
            SELECT c.company_id, f.url, max(x.fiscal_year)
            FROM companies c
            JOIN financials x ON x.company_id = c.company_id AND x.market = c.market
            JOIN filings f ON f.id = x.filing_id
            WHERE c.market = 'sec'
            GROUP BY c.company_id
            """;
        using var r = cmd.ExecuteReader();
        var list = new List<SecCompany>();
        while (r.Read())
            if (CikOf(r.IsDBNull(1) ? null : r.GetString(1)) is { } cik)
                list.Add(new SecCompany(r.GetString(0), cik));
        return list.OrderBy(c => c.CompanyId, StringComparer.Ordinal).ToList();
    }

    /// <summary>The CIK in a filing link: "~sec/320193/…" or ".../edgar/data/320193/…".</summary>
    public static string? CikOf(string? url) => url is not null && CikInUrl().Match(url) is { Success: true } m ? m.Groups[1].Value : null;

    [GeneratedRegex(@"(?:~sec/|/edgar/data/)(\d+)/")]
    private static partial Regex CikInUrl();
}
