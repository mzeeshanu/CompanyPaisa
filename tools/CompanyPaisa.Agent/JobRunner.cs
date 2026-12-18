using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Agent;

/// <summary>
/// Executes catalogued jobs with per-concurrency-group locking, per-job single-run guards,
/// live log streaming to the control plane, full log persistence to <c>agent.db</c>, and cancellation.
/// </summary>
public sealed class JobRunner(
    IOptions<AgentOptions> options,
    AgentStore store,
    ControlPlaneClient controlPlane,
    ILogger<JobRunner> logger)
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _groupLocks = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _runningByJob = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _activeRuns = new(StringComparer.Ordinal);

    public bool IsJobRunning(string jobId) => _runningByJob.ContainsKey(jobId);

    public bool TryCancelRun(string runId)
    {
        if (!_activeRuns.TryGetValue(runId, out var cts)) return false;
        try { cts.Cancel(); } catch { }
        return true;
    }

    public (bool Started, string? RunId, string? Reason) TryStart(
        CatalogJob job,
        IReadOnlyDictionary<string, string> validatedOptions,
        string trigger,
        CancellationToken hostStopping)
    {
        var runId = $"run_{DateTimeOffset.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}"[..24];
        if (!_runningByJob.TryAdd(job.Id, runId))
            return (false, null, $"Job '{job.Id}' is already running.");

        var runCts = CancellationTokenSource.CreateLinkedTokenSource(hostStopping);
        runCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(30, job.TimeoutSeconds)));
        _activeRuns[runId] = runCts;

        _ = Task.Run(() => ExecuteAsync(runId, job, validatedOptions, trigger, runCts), CancellationToken.None);
        return (true, runId, null);
    }

    private async Task ExecuteAsync(
        string runId,
        CatalogJob job,
        IReadOnlyDictionary<string, string> validatedOptions,
        string trigger,
        CancellationTokenSource runCts)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var repoRoot = options.Value.ResolveRepoRoot();
        var logLines = new List<string>();
        var logGate = new object();
        var warnings = 0;

        void AppendLine(string line)
        {
            var stamped = $"[{DateTimeOffset.UtcNow:HH:mm:ss}] {line}";
            lock (logGate)
            {
                logLines.Add(stamped);
                if (line.Contains("warning:", StringComparison.OrdinalIgnoreCase) || line.Contains("[warn", StringComparison.OrdinalIgnoreCase)) warnings++;
            }
        }

        List<string> SnapshotTail()
        {
            lock (logGate)
            {
                return logLines.Count <= 200 ? [.. logLines] : logLines.Skip(logLines.Count - 200).ToList();
            }
        }

        string SnapshotFull()
        {
            lock (logGate) return string.Join('\n', logLines);
        }

        var groupLock = _groupLocks.GetOrAdd(job.ConcurrencyGroup, _ => new SemaphoreSlim(1, 1));
        var lockAcquired = false;

        try
        {
            AppendLine($"Queued '{job.Name}' (group={job.ConcurrencyGroup}, trigger={trigger})");
            store.SaveRun(runId, job.Id, job.Name, "queued", trigger, startedUtc, null, null, "Waiting for concurrency group slot…", SnapshotFull());
            await PushReportAsync(runId, job, "queued", trigger, startedUtc, null, null, "Waiting for concurrency group slot…", warnings, SnapshotTail(), CancellationToken.None);

            await groupLock.WaitAsync(runCts.Token);
            lockAcquired = true;

            AppendLine($"Started '{job.Name}' in {repoRoot}");
            store.SaveRun(runId, job.Id, job.Name, "running", trigger, startedUtc, null, null, "Running…", SnapshotFull());
            await PushReportAsync(runId, job, "running", trigger, startedUtc, null, null, "Running…", warnings, SnapshotTail(), CancellationToken.None);

            using var flusherCts = CancellationTokenSource.CreateLinkedTokenSource(runCts.Token);
            var flushTask = Task.Run(async () =>
            {
                var interval = TimeSpan.FromSeconds(Math.Max(2, options.Value.LogFlushIntervalSeconds));
                while (!flusherCts.IsCancellationRequested)
                {
                    try { await Task.Delay(interval, flusherCts.Token); } catch { break; }
                    await PushReportAsync(runId, job, "running", trigger, startedUtc, null, null, "Running…", warnings, SnapshotTail(), CancellationToken.None);
                }
            }, CancellationToken.None);

            int exitCode;
            string summary;

            if (job.BuiltInAction is not null)
            {
                summary = await job.BuiltInAction(repoRoot, AppendLine, runCts.Token);
                exitCode = 0;
            }
            else
            {
                var spec = job.BuildCommand(validatedOptions, repoRoot)
                           ?? throw new InvalidOperationException($"Job '{job.Id}' produced no command.");
                AppendLine($"Executing: {spec.FileName} {string.Join(' ', spec.Arguments)}");
                exitCode = await RunChildProcessAsync(spec, repoRoot, AppendLine, runCts.Token);
                summary = exitCode == 0 ? "Completed successfully." : $"Exited with code {exitCode}.";
            }

            flusherCts.Cancel();
            try { await flushTask; } catch { }

            var finished = DateTimeOffset.UtcNow;
            var status = exitCode == 0 ? "succeeded" : "failed";
            AppendLine($"Finished with status={status}, exitCode={exitCode}");
            store.SaveRun(runId, job.Id, job.Name, status, trigger, startedUtc, finished, exitCode, summary, SnapshotFull());
            await PushReportAsync(runId, job, status, trigger, startedUtc, finished, exitCode, summary, warnings, SnapshotTail(), CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            var finished = DateTimeOffset.UtcNow;
            AppendLine("Run cancelled or timed out.");
            store.SaveRun(runId, job.Id, job.Name, "cancelled", trigger, startedUtc, finished, -1, "Cancelled or timed out.", SnapshotFull());
            await PushReportAsync(runId, job, "cancelled", trigger, startedUtc, finished, -1, "Cancelled or timed out.", warnings, SnapshotTail(), CancellationToken.None);
        }
        catch (Exception ex)
        {
            var finished = DateTimeOffset.UtcNow;
            logger.LogError(ex, "Job {JobId} ({RunId}) failed with exception", job.Id, runId);
            AppendLine($"ERROR: {ex.Message}");
            store.SaveRun(runId, job.Id, job.Name, "failed", trigger, startedUtc, finished, -1, ex.Message, SnapshotFull());
            await PushReportAsync(runId, job, "failed", trigger, startedUtc, finished, -1, ex.Message, warnings, SnapshotTail(), CancellationToken.None);
        }
        finally
        {
            if (lockAcquired) groupLock.Release();
            _runningByJob.TryRemove(job.Id, out _);
            _activeRuns.TryRemove(runId, out _);
            runCts.Dispose();
        }
    }

    private static async Task<int> RunChildProcessAsync(
        JobCommandSpec spec,
        string workingDir,
        Action<string> onLine,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = spec.FileName,
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in spec.Arguments) psi.ArgumentList.Add(arg);

        using var proc = new Process { StartInfo = psi };
        proc.OutputDataReceived += (_, e) => { if (e.Data is not null) onLine(e.Data); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data is not null) onLine($"[stderr] {e.Data}"); };

        if (!proc.Start()) throw new InvalidOperationException($"Failed to start '{spec.FileName}'.");
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        try
        {
            await proc.WaitForExitAsync(ct);
            return proc.ExitCode;
        }
        catch (OperationCanceledException)
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
            throw;
        }
    }

    private Task PushReportAsync(
        string runId,
        CatalogJob job,
        string status,
        string trigger,
        DateTimeOffset startedUtc,
        DateTimeOffset? finishedUtc,
        int? exitCode,
        string? summary,
        int warningsCount,
        IReadOnlyList<string> logTail,
        CancellationToken ct) =>
        controlPlane.ReportRunAsync(new
        {
            runId,
            agentId = options.Value.AgentId,
            jobId = job.Id,
            jobName = job.Name,
            status,
            trigger,
            startedUtc,
            finishedUtc,
            exitCode,
            summary,
            warningsCount,
            logTail,
        }, ct);
}
