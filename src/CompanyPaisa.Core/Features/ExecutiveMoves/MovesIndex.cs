using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;

namespace CompanyPaisa.Core.Features.ExecutiveMoves;

/// <summary>
/// Everyone's moves, worked out once per data set: it takes about a second, and every filter and page starts from the same
/// careers. Built on first use and rebuilt when the repository hands out a new company list (a data reload).
/// </summary>
public sealed class MovesIndex(ICompanyRepository repository)
{
    private readonly SemaphoreSlim _build = new(1, 1);
    private volatile Built? _built;

    private sealed record Built(IReadOnlyList<Company> Source, MovesData Data);

    internal async Task<MovesData> GetAsync(CancellationToken ct)
    {
        var source = await repository.GetCompaniesAsync(ct);
        if (_built is { } b && ReferenceEquals(b.Source, source)) return b.Data;
        await _build.WaitAsync(ct);
        try
        {
            if (_built is { } again && ReferenceEquals(again.Source, source)) return again.Data;
            var data = await MovesData.LoadAsync(repository, ct);
            _built = new Built(source, data);
            return data;
        }
        finally { _build.Release(); }
    }
}
