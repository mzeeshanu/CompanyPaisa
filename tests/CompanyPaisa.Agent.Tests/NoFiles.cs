using CompanyPaisa.Ingestion.Client;

namespace CompanyPaisa.Agent.Tests;

/// <summary>Remembers what a job asked for; the exchange itself is tested with the API.</summary>
internal sealed class NoFiles : IWorkerFiles
{
    public List<string> Fetched { get; } = [];
    public List<(string[] Names, bool ThisPcIsRight)> Saved { get; } = [];
    public Action? OnFetch;

    public Task FetchAsync(IReadOnlyList<WorkerFile> files, Action<string> log, CancellationToken ct = default)
    {
        Fetched.AddRange(files.Select(f => f.Name));
        OnFetch?.Invoke();
        return Task.CompletedTask;
    }

    public Task SaveAsync(IReadOnlyList<WorkerFile> files, Action<string> log, bool thisPcIsRight = false, CancellationToken ct = default)
    {
        Saved.Add(([.. files.Select(f => f.Name)], thisPcIsRight));
        return Task.CompletedTask;
    }
}
