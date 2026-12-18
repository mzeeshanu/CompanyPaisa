using System.Reflection;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Agent;

/// <summary>
/// Main background worker for <c>CompanyPaisa.Agent</c>:
/// - Sends outbound HMAC-signed heartbeats every 20 seconds and executes queued commands.
/// - Evaluates local cron schedules (including missed-run catch-up after the PC was off).
/// </summary>
public sealed class AgentWorker(
    IOptions<AgentOptions> options,
    JobCatalog catalog,
    AgentStore store,
    JobRunner runner,
    ControlPlaneClient controlPlane,
    ILogger<AgentWorker> logger) : BackgroundService
{
    private readonly string _version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
    private readonly Dictionary<string, CronSchedule> _schedules = catalog.All
        .Where(j => !string.IsNullOrWhiteSpace(j.DefaultSchedule))
        .ToDictionary(j => j.Id, j => CronSchedule.Parse(j.DefaultSchedule!), StringComparer.Ordinal);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        logger.LogInformation("CompanyPaisa.Agent v{Version} starting (AgentId={AgentId}, ControlPlane={Url}, Repo={Repo})",
            _version, opts.AgentId, opts.ControlPlaneUrl, opts.ResolveRepoRoot());

        if (!controlPlane.IsConfigured)
        {
            logger.LogWarning("Agent:SigningKey is empty — running in local-only mode until a key from the Ops Console is configured.");
        }

        var heartbeatLoop = RunHeartbeatLoopAsync(stoppingToken);
        var schedulerLoop = RunSchedulerLoopAsync(stoppingToken);
        await Task.WhenAll(heartbeatLoop, schedulerLoop);
    }

    private async Task RunHeartbeatLoopAsync(CancellationToken ct)
    {
        var interval = TimeSpan.FromSeconds(Math.Clamp(options.Value.HeartbeatIntervalSeconds, 5, 120));
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (controlPlane.IsConfigured)
                {
                    var reply = await controlPlane.SendHeartbeatAsync(BuildHeartbeatPayload(), ct);
                    if (reply?.Commands is { Count: > 0 })
                    {
                        foreach (var cmd in reply.Commands)
                        {
                            await HandleCommandAsync(cmd, ct);
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Heartbeat loop iteration failed.");
            }

            try { await Task.Delay(interval, ct); } catch (OperationCanceledException) { break; }
        }
    }

    private async Task RunSchedulerLoopAsync(CancellationToken ct)
    {
        if (!options.Value.EnableScheduler) return;

        // Small initial delay so startup heartbeats go out first.
        try { await Task.Delay(TimeSpan.FromSeconds(5), ct); } catch (OperationCanceledException) { return; }

        while (!ct.IsCancellationRequested)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var job in catalog.All)
            {
                if (!_schedules.TryGetValue(job.Id, out var cron)) continue;
                var state = store.GetScheduleState(job.Id);
                if (state.Paused || runner.IsJobRunning(job.Id)) continue;

                // Missed-run catch-up: if lastScheduledUtc is recorded and the next occurrence after it is <= now, run once.
                var anchor = state.LastScheduledUtc ?? now;
                var due = cron.GetNextOccurrence(anchor);
                if (due is { } d && d <= now)
                {
                    logger.LogInformation("Scheduled job {JobId} is due (scheduled {DueUtc:u}); starting.", job.Id, d);
                    if (catalog.TryValidateOptions(job, null, out var defaults, out _))
                    {
                        var (started, _, _) = runner.TryStart(job, defaults, "schedule", ct);
                        if (started) store.RecordScheduledRun(job.Id, now);
                    }
                }
                else if (state.LastScheduledUtc is null)
                {
                    // First boot: initialize anchor so we don't fire every monthly job immediately on day 1.
                    store.RecordScheduledRun(job.Id, now);
                }
            }

            try { await Task.Delay(TimeSpan.FromSeconds(30), ct); } catch (OperationCanceledException) { break; }
        }
    }

    private async Task HandleCommandAsync(InboundCommand cmd, CancellationToken ct)
    {
        logger.LogInformation("Received command {CommandId}: {Kind} (job={JobId}, run={RunId})",
            cmd.CommandId, cmd.Kind, cmd.JobId, cmd.TargetRunId);

        switch (cmd.Kind)
        {
            case "run_job":
                if (!catalog.TryGet(cmd.JobId, out var job))
                {
                    await controlPlane.AckCommandAsync(cmd.CommandId, "rejected", $"Unknown job '{cmd.JobId}'.", ct);
                    return;
                }
                if (!catalog.TryValidateOptions(job, cmd.Options, out var validated, out var err))
                {
                    await controlPlane.AckCommandAsync(cmd.CommandId, "rejected", err, ct);
                    return;
                }
                var (started, runId, reason) = runner.TryStart(job, validated, "manual", ct);
                await controlPlane.AckCommandAsync(cmd.CommandId, started ? "completed" : "rejected",
                    started ? $"Started {runId}" : reason, ct);
                break;

            case "cancel_run":
                var cancelled = !string.IsNullOrWhiteSpace(cmd.TargetRunId) && runner.TryCancelRun(cmd.TargetRunId);
                await controlPlane.AckCommandAsync(cmd.CommandId, cancelled ? "completed" : "rejected",
                    cancelled ? $"Cancellation signalled for {cmd.TargetRunId}" : "Run not active on this agent.", ct);
                break;

            case "pause_schedule":
            case "resume_schedule":
                if (!catalog.TryGet(cmd.JobId, out var schedJob))
                {
                    await controlPlane.AckCommandAsync(cmd.CommandId, "rejected", $"Unknown job '{cmd.JobId}'.", ct);
                    return;
                }
                var pause = cmd.Kind == "pause_schedule";
                store.SetPaused(schedJob.Id, pause);
                await controlPlane.AckCommandAsync(cmd.CommandId, "completed", pause ? "Schedule paused." : "Schedule resumed.", ct);
                break;

            default:
                await controlPlane.AckCommandAsync(cmd.CommandId, "rejected", $"Unsupported command kind '{cmd.Kind}'.", ct);
                break;
        }
    }

    private object BuildHeartbeatPayload()
    {
        var opts = options.Value;
        long? freeBytes = null, totalBytes = null;
        try
        {
            var root = Path.GetPathRoot(opts.ResolveRepoRoot());
            if (!string.IsNullOrEmpty(root))
            {
                var drive = new DriveInfo(root);
                if (drive.IsReady) { freeBytes = drive.AvailableFreeSpace; totalBytes = drive.TotalSize; }
            }
        }
        catch { /* non-fatal */ }

        var now = DateTimeOffset.UtcNow;
        var jobs = catalog.All.Select(j =>
        {
            var state = store.GetScheduleState(j.Id);
            DateTimeOffset? next = !state.Paused && _schedules.TryGetValue(j.Id, out var cron)
                ? cron.GetNextOccurrence(now)
                : null;
            return new
            {
                id = j.Id,
                name = j.Name,
                description = j.Description,
                concurrencyGroup = j.ConcurrencyGroup,
                defaultSchedule = j.DefaultSchedule,
                nextRunUtc = next,
                paused = state.Paused,
                timeoutSeconds = j.TimeoutSeconds,
                allowedOptions = j.AllowedOptions,
            };
        }).ToList();

        return new
        {
            agentId = opts.AgentId,
            name = opts.Name,
            version = _version,
            hostName = Environment.MachineName,
            diskFreeBytes = freeBytes,
            diskTotalBytes = totalBytes,
            catalogHash = catalog.CatalogHash,
            jobs,
        };
    }
}
