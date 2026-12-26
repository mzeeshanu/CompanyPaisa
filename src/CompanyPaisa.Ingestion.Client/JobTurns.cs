using CompanyPaisa.Ingestion;

namespace CompanyPaisa.Ingestion.Client;

/// <summary>Runs work while no other PC runs the same kind.</summary>
public interface IJobTurns
{
    /// <param name="due">The scheduled time the run is for; null when a person started it.</param>
    /// <returns>The work's summary, or who had already done this scheduled run.</returns>
    Task<string> RunAsync(string group, string job, DateTimeOffset? due, Func<CancellationToken, Task<string>> work, Action<string> log, CancellationToken ct = default);
}

/// <param name="Ask">How often to ask while another PC has the turn.</param>
/// <param name="Keep">How often to say this PC is still busy; well under the server's Ingestion:LeaseMinutes.</param>
/// <param name="Retries">How long to wait before each new try when the server can't be reached.</param>
public sealed record TurnTimes(TimeSpan Ask, TimeSpan Keep, IReadOnlyList<TimeSpan> Retries)
{
    public static readonly TurnTimes Default = new(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2),
        [TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2)]);
}

/// <summary>
/// The turns the server gives out (<see cref="ILeases"/>). A PC that goes silent loses its turn after a few minutes. Should it
/// come back after another PC took over, it stops; and if both did run for a moment, the check on the revision
/// still protects the data.
/// </summary>
public sealed class JobTurns(IServerLeases server, TurnTimes times) : IJobTurns
{
    public async Task<string> RunAsync(string group, string job, DateTimeOffset? due, Func<CancellationToken, Task<string>> work, Action<string> log, CancellationToken ct = default)
    {
        var request = new LeaseRequest(Guid.NewGuid().ToString("N"), job, due);
        using var finished = new CancellationTokenSource();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        Task<Lease?> keeping = Task.FromResult<Lease?>(null);
        bool succeeded = false, askedInVain = false;
        try
        {
            for (string? waitingFor = null; ;)
            {
                var turn = await Retry.RunAsync(() => server.TakeLeaseAsync(group, request, ct), times.Retries, log, ct);
                if (turn.AlreadyDone)
                {
                    askedInVain = true;
                    return $"Nothing to do: {turn.Worker} finished this run on {turn.At:yyyy-MM-dd HH:mm} UTC.";
                }
                if (turn.Granted) break;
                if (waitingFor != turn.Worker + turn.Job) log($"{turn.Worker} is running {turn.Job}; waiting for it to finish.");
                waitingFor = turn.Worker + turn.Job;
                await Task.Delay(times.Ask, ct);
            }

            keeping = KeepAsync(group, request, stop, log, finished.Token);
            var summary = await work(stop.Token);
            succeeded = true;
            return summary;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            var other = await keeping;
            throw new InvalidOperationException($"Stopped: the server didn't hear from this PC for too long, and {other?.Worker} is running {other?.Job} now.");
        }
        finally
        {
            await finished.CancelAsync();
            await keeping;
            if (!askedInVain) await ReleaseAsync(group, new LeaseRelease(request.Token, job, due, succeeded), log);
        }
    }

    /// <summary>Asks for more time until the work is finished. When another run has the turn, stops the work and returns that one.</summary>
    private async Task<Lease?> KeepAsync(string group, LeaseRequest request, CancellationTokenSource work, Action<string> log, CancellationToken finished)
    {
        while (true)
        {
            try
            {
                await Task.Delay(times.Keep, finished);
                var turn = await server.TakeLeaseAsync(group, request, finished);
                if (turn.Granted) continue;
                await work.CancelAsync();
                return turn;
            }
            catch (OperationCanceledException) when (finished.IsCancellationRequested) { return null; }
            // Not a reason to stop: the turn lasts longer than one missed call, and the next one tells.
            catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException) { log($"Couldn't tell the server this job is still running: {ex.Message}"); }
        }
    }

    /// <summary>Whatever goes wrong here, the turn runs out by itself; the job's own result stands.</summary>
    private async Task ReleaseAsync(string group, LeaseRelease release, Action<string> log)
    {
        // Also after a cancelled job, so not its token. Only a success is worth trying again: it saves another PC the work.
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            await Retry.RunAsync(async () => { await server.ReleaseLeaseAsync(group, release, limit.Token); return true; }, release.Succeeded ? times.Retries : [], log, limit.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException) { log($"Couldn't tell the server this job has ended: {ex.Message}"); }
    }
}
