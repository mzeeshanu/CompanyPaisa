using System.Runtime.CompilerServices;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Core.Domain;

namespace CompanyPaisa.Core.Services;

/// <summary>
/// Something worked out once per data set: on first use, and again when the repository hands out a new company list (a data
/// reload). The result lives as long as that list does, so after a reload nothing here keeps the previous data in memory.
/// </summary>
public sealed class PerDataSet<T>(ICompanyRepository repository, Func<IReadOnlyList<Company>, CancellationToken, Task<T>> build) where T : class
{
    private readonly SemaphoreSlim _build = new(1, 1);
    private readonly ConditionalWeakTable<IReadOnlyList<Company>, T> _built = [];

    public async Task<T> GetAsync(CancellationToken ct = default)
    {
        var source = await repository.GetCompaniesAsync(ct);
        if (_built.TryGetValue(source, out var ready)) return ready;
        await _build.WaitAsync(ct);
        try
        {
            if (_built.TryGetValue(source, out var again)) return again;
            var result = await build(source, ct);
            _built.Add(source, result);
            return result;
        }
        finally { _build.Release(); }
    }
}
