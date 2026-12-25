using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using CompanyPaisa.Core.Domain;
using CompanyPaisa.Contracts;
using CompanyPaisa.Data;

namespace CompanyPaisa.Importer.Postings;

/// <summary>
/// The openings feed other systems read (first: AnyJobHere). The format is docs/openings-feed.md; its version is in the
/// file names. Files appear only when finished: a run that stops half way leaves the previous ones in place.
/// </summary>
public sealed class OpeningsFeed : IDisposable
{
    public const string OpeningsFile = "openings-v1.jsonl.gz", CompaniesFile = "companies-v1.jsonl.gz", HistoryFile = "history-v1.jsonl.gz";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // ads are full of quotes and dashes; this file is never put in a page
    };

    private readonly string _path;
    private readonly StreamWriter _writer;
    private readonly Lock _gate = new();
    private int _boards, _incomplete, _openings;

    private OpeningsFeed(string path)
    {
        _path = path;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _writer = new StreamWriter(new GZipStream(File.Create(path + ".part"), CompressionLevel.Optimal));
    }

    public static OpeningsFeed Start(string folder, DateTimeOffset now)
    {
        var feed = new OpeningsFeed(Path.Combine(folder, OpeningsFile));
        feed.Line(new { Type = "run", StartedAt = now });
        return feed;
    }

    /// <summary>One board's read. Only ads read in this run come with details; the rest are in "listed" alone.</summary>
    public void Board(JobBoard board, Company company, DateTimeOffset readAt, BoardRead read, IReadOnlyDictionary<string, Posting> known)
    {
        var fresh = read.Open.Where(p => !(known.TryGetValue(p.Id, out var old) && ReferenceEquals(old, p))).DistinctBy(p => p.Id).ToList();
        lock (_gate)
        {
            _boards++;
            _openings += fresh.Count;
            if (read.Problem is not null) _incomplete++;
            Line(new
            {
                Type = "board", board.System, board.Board, board.Host, company.CompanyId, Company = company.Name, ReadAt = readAt,
                read.Problem, Listed = read.Listed.Distinct(StringComparer.Ordinal),
                Openings = fresh.Select(p => new
                {
                    p.Id, p.Title, Places = p.Location.Split("; ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(),
                    p.Url, PayFrom = p.Pay?.Min, PayTo = p.Pay?.Max, p.PostedAt, p.WorkMode, p.Text
                })
            });
        }
    }

    /// <summary>Ends the file and puts it in place. A file without this last line was cut short.</summary>
    public void Finish(DateTimeOffset now)
    {
        Line(new { Type = "end", FinishedAt = now, BoardCount = _boards, IncompleteBoardCount = _incomplete, OpeningCount = _openings });
        _writer.Dispose();
        File.Move(_path + ".part", _path, overwrite: true);
    }

    /// <summary>What we know about each US-listed company: where it is, what it earns and what it pays.</summary>
    /// <param name="boardOf">The company's job board, if one was found.</param>
    public static void WriteCompanies(string folder, CompanyData data, IReadOnlyCollection<Company> companies, Func<string, JobBoard?> boardOf)
    {
        var headquarters = data.Locations.Where(l => l.Type == LocationType.Headquarters).DistinctBy(l => l.CompanyId).ToDictionary(l => l.CompanyId);
        var years = data.Financials.Where(f => f.PeriodType == PeriodType.Annual).ToLookup(f => f.CompanyId);
        var workers = data.WorkerPays.ToLookup(w => w.CompanyId);
        var salaries = data.JobSalaries.ToLookup(s => s.CompanyId);
        // First, so that a reader knows them before it meets the salaries.
        var sources = data.SalarySources.Select(s => (object)new { Type = "salarySource", Source = s.Kind, s.From, s.To, Name = s.Source });
        WriteAll(Path.Combine(folder, CompaniesFile), sources.Concat(companies.Select(c => (object)new
        {
            Type = "company", c.CompanyId, c.Name, c.Ticker, c.Exchange, c.Website, c.CareersUrl, c.Sector, c.Industry, c.Employees,
            JobBoard = boardOf(c.CompanyId) is { } board ? new { board.System, board.Board, board.Host } : null,
            Headquarters = headquarters.TryGetValue(c.CompanyId, out var hq) ? new { hq.City, hq.State, hq.PostalCode } : null,
            c.Currency,
            Years = years[c.CompanyId].OrderByDescending(y => y.FiscalYear).Select(y => new { y.FiscalYear, y.Revenue, y.NetIncome }),
            MedianEmployeePay = workers[c.CompanyId].OrderByDescending(w => w.Year).Select(w => new { w.Year, Amount = w.MedianEmployeePay }),
            Salaries = salaries[c.CompanyId].Select(s => new { s.Source, s.Title, s.City, s.State, Count = s.Filings, s.Low, s.Median, s.High })
        })));
    }

    /// <summary>Every ad ever seen, with its first and last day: a head start for a reader that begins today.</summary>
    public static void WriteHistory(string folder, IEnumerable<SeenPosting> seen) =>
        WriteAll(Path.Combine(folder, HistoryFile), seen.Select(s => (object)new
        {
            Type = "seen", s.System, s.Board, s.CompanyId, s.Posting.Id, s.Posting.Title,
            Places = s.Posting.Location.Split("; ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(),
            s.Posting.Url, PayFrom = s.Posting.Pay?.Min, PayTo = s.Posting.Pay?.Max, s.FirstSeen, s.LastSeen
        }));

    private static void WriteAll(string path, IEnumerable<object> lines)
    {
        using var feed = new OpeningsFeed(path);
        var count = 0;
        foreach (var line in lines)
        {
            feed.Line(line);
            count++;
        }
        feed.Line(new { Type = "end", Lines = count });
        feed._writer.Dispose();
        File.Move(path + ".part", path, overwrite: true);
    }

    private void Line(object line) => _writer.Write(JsonSerializer.Serialize(line, Json) + "\n");

    public void Dispose() => _writer.Dispose();
}
