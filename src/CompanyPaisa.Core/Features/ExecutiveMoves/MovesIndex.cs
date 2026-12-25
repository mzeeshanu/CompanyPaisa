using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Services;

namespace CompanyPaisa.Core.Features.ExecutiveMoves;

/// <summary>
/// Everyone's moves, worked out once per data set: it takes about a second, and every filter and page starts from the same
/// careers. Built on first use and rebuilt when the repository hands out a new company list (a data reload).
/// </summary>
public sealed class MovesIndex(ICompanyRepository repository)
{
    private readonly PerDataSet<MovesData> _moves = new(repository, (_, ct) => MovesData.LoadAsync(repository, ct));

    internal Task<MovesData> GetAsync(CancellationToken ct) => _moves.GetAsync(ct);
}
