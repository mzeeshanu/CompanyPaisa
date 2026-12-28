using CompanyPaisa.Importer.Sec;

namespace CompanyPaisa.Core.Tests;

/// <summary>CP-206: a company that moves to a new SEC filer ID keeps its history.</summary>
public class SuccessorLinksTests
{
    private sealed class Edgar(Dictionary<string, long> tickers, params SecCompany[] companies) : IEdgarService
    {
        public Task<long?> FindCikByTickerAsync(string ticker, CancellationToken ct) => Task.FromResult(tickers.TryGetValue(ticker, out var cik) ? cik : (long?)null);
        public Task<SecCompany?> GetCompanyAsync(long cik, DateOnly filingsSince, CancellationToken ct, bool refresh = false) =>
            Task.FromResult(companies.FirstOrDefault(c => c.Cik == cik));
        public Task<string?> FindTickerAsync(long cik, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<long>> DiscoverFilerCiksAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<SecInsider>> GetInsidersAsync(long cik, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<SecInsider>>(cik == 1 ? [new(10, "Old Officer", null, ""), new(11, "Both", null, "")] : [new(11, "Both", null, "")]);
        public Task<string?> GetCompanyFactsAsync(long cik, CancellationToken ct, bool refresh = false) => throw new NotSupportedException();
        public Task<string?> GetDocumentAsync(string url, CancellationToken ct) => throw new NotSupportedException();
    }

    private static SecCompany Filer(long cik, params string[] forms) =>
        new(cik, "X", [], [], null, "", null, null, null, [.. forms.Select(f => new SecFiling(f, new DateOnly(2026, 12, 1), "1", "d"))]);

    private static Task<Dictionary<long, long>> Find(Edgar edgar, Dictionary<long, string> published, Dictionary<long, long>? byHand = null) =>
        SuccessorLinks.FindAsync(edgar, byHand ?? [], published, new DateOnly(2015, 1, 1), default);

    [Fact]
    public async Task Links_a_successor_that_filed_its_notice() =>
        Assert.Equal(new Dictionary<long, long> { [2134688] = 96021 },
            await Find(new Edgar(new() { ["SYY"] = 2134688, ["AAPL"] = 320193 }, Filer(2134688, "8-K", "8-K12B")), new() { [96021] = "SYY", [320193] = "AAPL" }));

    [Fact]
    public async Task A_ticker_that_went_to_another_company_is_no_successor() =>
        Assert.Empty(await Find(new Edgar(new() { ["ABC"] = 9 }, Filer(9, "10-K", "8-K")), new() { [5] = "ABC" }));

    [Fact]
    public async Task The_link_stays_once_the_new_filer_has_figures_of_its_own() =>
        Assert.Equal(5, (await Find(new Edgar(new() { ["ABC"] = 9 }, Filer(9, "10-Q", "8-K12G3/A")), new() { [3] = "ABC", [5] = "ABC", [9] = "ABC" }))[9]);

    [Fact]
    public async Task A_link_set_by_hand_wins() =>
        Assert.Equal(7, (await Find(new Edgar(new() { ["ABC"] = 9 }, Filer(9, "8-K12B")), new() { [5] = "ABC" }, new() { [9] = 7 }))[9]);

    [Fact]
    public async Task People_are_matched_with_both_filers_insiders()
    {
        var edgar = new Edgar([]);
        Assert.Equal([11L, 10L], (await CompanyPaisa.Importer.ImportPipeline.InsidersAsync(edgar, 2, 1, default)).Select(i => i.Cik));
        Assert.Equal([11L], (await CompanyPaisa.Importer.ImportPipeline.InsidersAsync(edgar, 2, null, default)).Select(i => i.Cik));
    }
}
