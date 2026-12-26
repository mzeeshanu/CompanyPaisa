namespace CompanyPaisa.Ingestion;

/// <summary>A worker asks for its turn, and asks again while its job runs (ADR 0003): two PCs never run a kind of job together.</summary>
/// <param name="Token">Made up for one run, so two PCs with the same settings by mistake still take turns.</param>
/// <param name="Job">The job, such as daily-sec-feed.</param>
/// <param name="Due">The scheduled time this run is for; null when a person started it.</param>
public sealed record LeaseRequest(string Token, string Job, DateTimeOffset? Due);

/// <summary>The run is over.</summary>
/// <param name="Succeeded">False lets another PC do the same scheduled run.</param>
public sealed record LeaseRelease(string Token, string Job, DateTimeOffset? Due, bool Succeeded);

/// <summary>The answer. Neither granted nor already done: another run has the turn, ask again later.</summary>
/// <param name="AlreadyDone">Another PC finished this scheduled run: nothing left to do.</param>
/// <param name="Worker">Who has the turn, or who did the run.</param>
/// <param name="Job">What that one is running, or ran.</param>
/// <param name="At">When the turn ends unless it is asked for again, or when the run finished.</param>
public sealed record Lease(bool Granted, bool AlreadyDone, string Worker, string Job, DateTimeOffset At);

/// <summary>Whose turn it is, kept by the server.</summary>
public interface ILeases
{
    /// <summary>Gives the turn, or more time to the run that has it.</summary>
    Lease Take(string group, string worker, LeaseRequest request);

    /// <summary>Ends the turn if this run still has it, and remembers a scheduled run that succeeded.</summary>
    void Release(string group, string worker, LeaseRelease release);
}

/// <summary>The turns as a worker sees them.</summary>
public interface IServerLeases
{
    Task<Lease> TakeLeaseAsync(string group, LeaseRequest request, CancellationToken ct = default);
    Task ReleaseLeaseAsync(string group, LeaseRelease release, CancellationToken ct = default);
}
