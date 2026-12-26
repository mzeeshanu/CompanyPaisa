using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CompanyPaisa.Agent;

public sealed record JobOptionSpec(
    string Name,
    string Label,
    IReadOnlyList<string> AllowedValues,
    string? DefaultValue = null);

public sealed record JobCommandSpec(string FileName, IReadOnlyList<string> Arguments);

/// <param name="Folder">The folder the agent works in: the repository or, without one, the data folder.</param>
/// <param name="Options">Checked against the job's allow-list, defaults filled in.</param>
/// <param name="Log">Gets a line for each step.</param>
/// <param name="Due">The scheduled time the run is for; null when a person started it.</param>
public sealed record JobContext(string Folder, IReadOnlyDictionary<string, string> Options, Action<string> Log, DateTimeOffset? Due = null);

public sealed class CatalogJob
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string ConcurrencyGroup { get; init; }
    public string? DefaultSchedule { get; init; }
    public int TimeoutSeconds { get; init; } = 3600;
    public IReadOnlyList<JobOptionSpec> AllowedOptions { get; init; } = [];
    /// <summary>The command to run, for a job that is one.</summary>
    public Func<IReadOnlyDictionary<string, string>, string, JobCommandSpec>? BuildCommand { get; init; }
    /// <summary>What the job does when it isn't one command. Returns a one-line summary; throws if it failed.</summary>
    public Func<JobContext, CancellationToken, Task<string>>? BuiltInAction { get; init; }
}

/// <summary>
/// Declarative Job Catalog (CP-63). Which jobs: <see cref="RepositoryJobs"/> or <see cref="WorkerJobs"/>.
/// The agent ONLY executes jobs declared here and validates every option against its allow-list.
/// No free-form commands or arbitrary shell strings are ever accepted.
/// </summary>
public sealed class JobCatalog
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private readonly IReadOnlyList<CatalogJob> _jobs;
    private readonly Dictionary<string, CatalogJob> _byId;

    public string CatalogHash { get; }
    public IReadOnlyList<CatalogJob> All => _jobs;

    public JobCatalog(IReadOnlyList<CatalogJob> jobs)
    {
        _jobs = jobs;
        _byId = _jobs.ToDictionary(j => j.Id, StringComparer.Ordinal);
        var signaturePayload = JsonSerializer.Serialize(
            _jobs.Select(j => new { j.Id, j.Name, j.ConcurrencyGroup, j.DefaultSchedule, j.AllowedOptions }), JsonOpts);
        CatalogHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(signaturePayload)))[..16];
    }

    public bool TryGet(string? jobId, out CatalogJob job)
    {
        if (string.IsNullOrWhiteSpace(jobId))
        {
            job = null!;
            return false;
        }
        return _byId.TryGetValue(jobId, out job!);
    }

    /// <summary>Validates that every supplied option exists in the job's allow-list and fills defaults.</summary>
    public bool TryValidateOptions(
        CatalogJob job,
        IReadOnlyDictionary<string, string>? requested,
        out Dictionary<string, string> normalized,
        out string? error)
    {
        normalized = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var spec in job.AllowedOptions)
        {
            if (spec.DefaultValue is not null) normalized[spec.Name] = spec.DefaultValue;
        }

        if (requested is not null)
        {
            foreach (var (k, v) in requested)
            {
                var spec = job.AllowedOptions.FirstOrDefault(o => string.Equals(o.Name, k, StringComparison.Ordinal));
                if (spec is null || !spec.AllowedValues.Contains(v, StringComparer.Ordinal))
                {
                    error = $"Option '{k}={v}' is not allowed for job '{job.Id}'.";
                    return false;
                }
                normalized[k] = v;
            }
        }

        error = null;
        return true;
    }
}
