using System.Diagnostics;
using System.Text.Json;
using CompanyPaisa.Backups;
using CompanyPaisa.Core.Abstractions;
using CompanyPaisa.Ingestion;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Ops;

/// <summary>
/// Private Control Plane endpoints under <c>/ops/*</c>.
/// - Host-gated: returns 404 on any host other than <c>Ops:Host</c> (e.g. <c>admin.companypaisa.com</c>).
/// - Console routes require Cloudflare Access JWT (dev localhost bypass in Development).
/// - Agent routes require HMAC-SHA256 signed requests with timestamp + nonce replay protection.
/// </summary>
public static class OpsEndpoints
{
    private static readonly DateTimeOffset ProcessStartedUtc = DateTimeOffset.UtcNow;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private static readonly (string Key, string Label)[] MarketOrder =
    [
        ("sec", "US & Canada (SEC)"),
        ("uk", "United Kingdom"),
        ("eu", "Europe (ESEF)"),
        ("anz", "Australia & NZ"),
        ("pk", "Pakistan (PSX)"),
    ];
    private static readonly HashSet<string> AllowedCommandKinds = new(StringComparer.Ordinal)
    {
        "run_job", "cancel_run", "pause_schedule", "resume_schedule",
    };

    internal sealed class OpsHostGateFilter(OpsSecurity security) : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
        {
            if (!security.IsAllowedHost(ctx.HttpContext))
                return Results.NotFound();
            ctx.HttpContext.Response.Headers.CacheControl = HttpCachePolicy.NoStore;
            ctx.HttpContext.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            return await next(ctx);
        }
    }

    private static List<OpsDataUpdate> DataUpdates(IBatchJournal journal) => journal.Recent(15)
        .Select(a => new OpsDataUpdate(a.BatchId, a.Worker, a.At, a.Outcome, a.Message,
            a.Outcome == nameof(RefusalCode.TooManyRemovals) && !journal.RemovalsAllowed(a.BatchId, a.ContentHash))).ToList();

    public static void MapCompanyPaisaOps(this WebApplication app)
    {
        var group = app.MapGroup("/ops")
            .ExcludeFromDescription()
            .AddEndpointFilter<OpsHostGateFilter>();

        group.MapInstallers();

        // ---------- Console endpoints (human operator) ----------

        group.MapGet("/overview", async (
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            ICompanyRepository repository,
            IOptionsMonitor<OpsOptions> opts,
            BackupStatus backups,
            IOptions<BackupOptions> backupOptions,
            IBatchJournal journal,
            IOptions<IngestionOptions> ingestion,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var agents = store.ListAgents();
            var recentRuns = store.ListRuns(limit: 40);
            var activeRuns = recentRuns.Where(r => r.Status is "running" or "queued").ToList();
            var pendingCommands = store.ListPendingCommands();
            var audit = store.ListAudit(limit: 40);
            var dataHealth = await BuildDataHealthAsync(repository, opts.CurrentValue.StaleMarketAlertDays, ct);
            var alerts = BuildAlerts(agents, recentRuns, dataHealth, BackupAlerts(backups.States, backupOptions.Value, DateTimeOffset.UtcNow), store);

            var activeAlerts = alerts.Where(a => !a.Acknowledged).ToList();
            var overall = activeAlerts.Any(a => a.Severity == "error")
                ? "degraded"
                : agents.Count == 0 || agents.All(a => a.Status == "offline")
                    ? "offline"
                    : activeAlerts.Any(a => a.Severity == "warn")
                        ? "degraded"
                        : "healthy";

            return Results.Ok(new OpsOverviewResponse(
                OverallHealth: overall,
                GeneratedUtc: DateTimeOffset.UtcNow,
                ActorEmail: auth.Actor ?? "operator",
                Agents: agents,
                ActiveRuns: activeRuns,
                RecentRuns: recentRuns,
                PendingCommands: pendingCommands,
                DataHealth: dataHealth,
                Alerts: alerts,
                RecentAudit: audit,
                AgentKeys: store.ListAgentKeys(),
                Backups: backups.States,
                DataUpdates: ingestion.Value.Enabled ? DataUpdates(journal) : []));
        });

        group.MapGet("/runs/{runId}", async (
            string runId,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var run = store.GetRun(runId);
            return run is null ? Results.NotFound() : Results.Ok(run);
        });

        group.MapGet("/audit", async (
            int? limit,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            return Results.Ok(store.ListAudit(limit ?? 100));
        });

        group.MapPost("/commands", async (
            QueueCommandRequest req,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            IOptionsMonitor<OpsOptions> opts,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var actor = auth.Actor ?? "operator";
            var ip = OpsSecurity.ClientIp(http);

            if (store.CountCommandsInLastHour() >= opts.CurrentValue.MaxCommandsPerHour)
            {
                store.AppendAudit(actor, "human", ip, "queue_command", req.JobId ?? req.TargetRunId ?? req.AgentId, "Hourly command cap reached", "denied");
                return Results.Problem(detail: "Hourly command limit reached. Try again later.", statusCode: StatusCodes.Status429TooManyRequests);
            }

            if (!AllowedCommandKinds.Contains(req.Kind))
            {
                store.AppendAudit(actor, "human", ip, "queue_command", req.Kind, "Unknown command kind", "denied");
                return Results.BadRequest(new { error = $"Unknown command kind '{req.Kind}'." });
            }

            var agent = store.GetAgent(req.AgentId);
            if (agent is null)
            {
                store.AppendAudit(actor, "human", ip, "queue_command", req.AgentId, "Unknown agent", "denied");
                return Results.BadRequest(new { error = $"Unknown agent '{req.AgentId}'." });
            }

            // Catalog allow-list validation: no free-form commands or unapproved option values.
            if (req.Kind is "run_job" or "pause_schedule" or "resume_schedule")
            {
                var job = agent.Jobs.FirstOrDefault(j => string.Equals(j.Id, req.JobId, StringComparison.Ordinal));
                if (job is null)
                {
                    store.AppendAudit(actor, "human", ip, "queue_command", req.JobId ?? "(missing)", "Job not in agent catalog", "denied");
                    return Results.BadRequest(new { error = $"Job '{req.JobId}' is not declared in agent '{agent.AgentId}' catalog." });
                }

                if (req.Kind == "run_job" && req.Options is { Count: > 0 })
                {
                    foreach (var (optName, optVal) in req.Options)
                    {
                        var spec = job.AllowedOptions.FirstOrDefault(o => string.Equals(o.Name, optName, StringComparison.Ordinal));
                        if (spec is null || !spec.AllowedValues.Contains(optVal, StringComparer.Ordinal))
                        {
                            store.AppendAudit(actor, "human", ip, "queue_command", job.Id, $"Disallowed option {optName}={optVal}", "denied");
                            return Results.BadRequest(new { error = $"Option '{optName}={optVal}' is not allowed for job '{job.Id}'." });
                        }
                    }
                }
            }
            else if (req.Kind == "cancel_run" && string.IsNullOrWhiteSpace(req.TargetRunId))
            {
                return Results.BadRequest(new { error = "targetRunId is required for cancel_run." });
            }

            var queued = store.QueueCommand(req, actor);
            store.AppendAudit(actor, "human", ip, $"command:{req.Kind}", req.JobId ?? req.TargetRunId ?? req.AgentId,
                req.Options is { Count: > 0 } ? JsonSerializer.Serialize(req.Options, JsonOpts) : null, "ok");

            return Results.Created($"/ops/commands/{queued.CommandId}", queued);
        });

        group.MapPost("/agents/{agentId}/keys/rotate", async (
            string agentId,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            IOptions<OpsOptions> options,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            if (string.IsNullOrWhiteSpace(agentId) || agentId.Length > 64)
                return Results.BadRequest(new { error = "Invalid agentId." });

            var rotated = store.RotateAgentKey(agentId.Trim());
            store.AppendAudit(auth.Actor ?? "operator", "human", OpsSecurity.ClientIp(http), "rotate_agent_key", rotated.AgentId, null, "ok");
            // Not from the request outside development: a code must never send a PC, and its key, somewhere else.
            var address = environment.IsDevelopment() ? $"{http.Request.Scheme}://{http.Request.Host}" : $"https://{options.Value.Host}";
            var access = options.Value.WorkerAccess;
            return Results.Ok(rotated with { ConnectionCode = new ConnectionCode(address, rotated.AgentId, rotated.PlaintextKey, access.ClientId, access.ClientSecret).Encode() });
        });

        // ---------- Alerts (CP-73) ----------

        group.MapPost("/agents/{agentId}/keys/cancel", async (
            string agentId,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);
            if (!store.CancelAgentKey(agentId)) return Results.NotFound();
            store.AppendAudit(auth.Actor ?? "operator", "human", OpsSecurity.ClientIp(http), "cancel_agent_key", agentId, null, "ok");
            return Results.NoContent();
        });

        group.MapPost("/alerts/{alertKey}/ack", async (
            string alertKey,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var actor = auth.Actor ?? "operator";
            store.AcknowledgeAlert(alertKey, actor);
            store.AppendAudit(actor, "human", OpsSecurity.ClientIp(http), "alert:acknowledge", alertKey, null, "ok");
            return Results.NoContent();
        });

        group.MapPost("/alerts/test", async (
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            IOpsAlertNotifier notifier,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var actor = auth.Actor ?? "operator";
            var testAlert = new OpsAlert(
                AlertKey: $"test:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}",
                Severity: "info",
                Kind: "test",
                Title: "CompanyPaisa Ops test alert",
                Detail: $"Triggered manually by {actor} from admin.companypaisa.com.",
                TargetId: null);
            var delivered = await notifier.NotifyAsync(testAlert, ct);
            store.AppendAudit(actor, "human", OpsSecurity.ClientIp(http), "alert:test", "notifier", delivered ? "Delivered" : "Delivery failed", delivered ? "ok" : "denied");
            return Results.Ok(new { delivered });
        });

        // ---------- Data Confidence & Audit Worklist (CP-123) ----------

        group.MapGet("/confidence", async (
            HttpContext http,
            OpsSecurity security,
            OpsDataConfidenceService confidence,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            return Results.Ok(confidence.ReadSnapshot());
        });

        group.MapPost("/confidence/worklist/decide", async (
            WorklistDecisionRequest req,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            CancellationToken ct) =>
        {
            var auth = await security.AuthenticateHumanAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            if (string.IsNullOrWhiteSpace(req.ItemKey) || req.Verdict is not ("verified_real" or "needs_fix" or "ignored"))
                return Results.BadRequest(new { error = "Invalid worklist verdict." });

            var actor = auth.Actor ?? "operator";
            var saved = store.SaveWorklistDecision(req.ItemKey.Trim(), req.Verdict, req.Note?.Trim(), actor);
            store.AppendAudit(actor, "human", OpsSecurity.ClientIp(http), "worklist:decide", req.ItemKey, $"{req.Verdict}{(string.IsNullOrWhiteSpace(req.Note) ? "" : $" ({req.Note})")}", "ok");
            return Results.Ok(saved);
        });

        // ---------- Agent endpoints (HMAC-SHA256 authenticated) ----------

        group.MapPost("/agent/heartbeat", async (
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            CancellationToken ct) =>
        {
            var (auth, body) = await security.AuthenticateAgentAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var req = JsonSerializer.Deserialize<AgentHeartbeatRequest>(body, JsonOpts);
            if (req is null || !string.Equals(req.AgentId, auth.Actor, StringComparison.Ordinal))
                return Results.BadRequest(new { error = "AgentId mismatch." });

            var pending = store.RecordHeartbeat(req);
            return Results.Ok(new AgentHeartbeatResponse(DateTimeOffset.UtcNow, pending));
        });

        group.MapPost("/agent/runs", async (
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            IOpsAlertNotifier notifier,
            CancellationToken ct) =>
        {
            var (auth, body) = await security.AuthenticateAgentAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var req = JsonSerializer.Deserialize<AgentRunReportRequest>(body, JsonOpts);
            if (req is null || !string.Equals(req.AgentId, auth.Actor, StringComparison.Ordinal))
                return Results.BadRequest(new { error = "AgentId mismatch." });

            store.UpsertRun(req);
            if (req.Status is "succeeded" or "failed" or "cancelled")
            {
                store.AppendAudit(req.AgentId, "agent", OpsSecurity.ClientIp(http), $"run:{req.Status}", $"{req.JobId} ({req.RunId})", req.Summary, req.Status == "failed" ? "denied" : "ok");
                if (req.Status == "failed")
                {
                    var key = $"run_failed:{req.RunId}";
                    if (store.TryMarkAlertNotified(key))
                    {
                        await notifier.NotifyAsync(new OpsAlert(
                            key, "error", "run_failed", $"Job '{req.JobName}' failed on {req.AgentId}",
                            req.Summary ?? $"Exit code {req.ExitCode}.", req.RunId), ct);
                    }
                }
            }
            return Results.NoContent();
        });

        group.MapPost("/agent/commands/{commandId}/ack", async (
            string commandId,
            HttpContext http,
            OpsSecurity security,
            OpsStore store,
            CancellationToken ct) =>
        {
            var (auth, body) = await security.AuthenticateAgentAsync(http, ct);
            if (!auth.Ok) return Results.Problem(detail: auth.Reason, statusCode: auth.StatusCode);

            var req = JsonSerializer.Deserialize<AgentCommandAckRequest>(body, JsonOpts);
            if (req is null || req.Status is not ("acked" or "completed" or "rejected"))
                return Results.BadRequest(new { error = "Invalid ack status." });

            var ok = store.AckCommand(auth.Actor!, commandId, req.Status, req.ResultMessage);
            if (!ok) return Results.NotFound();

            store.AppendAudit(auth.Actor!, "agent", OpsSecurity.ClientIp(http), $"command:{req.Status}", commandId, req.ResultMessage, req.Status == "rejected" ? "denied" : "ok");
            return Results.NoContent();
        });
    }

    private static async Task<OpsDataHealth> BuildDataHealthAsync(
        ICompanyRepository repository,
        int staleDays,
        CancellationToken ct)
    {
        var meta = await repository.GetMetadataAsync(ct);
        var (companyCount, locationCount) = await repository.GetCountsAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var marketRows = new List<OpsMarketHealth>();

        foreach (var (key, label) in MarketOrder)
        {
            DateOnly? d = null;
            if (meta.MarketDates is not null && meta.MarketDates.TryGetValue(key, out var found))
                d = found;
            int? age = d is { } date ? Math.Max(0, today.DayNumber - date.DayNumber) : null;
            // Pakistan stays on its snapshot (documented in CP-63), so don't flag it stale.
            var isStale = key != "pk" && age is { } a && a > staleDays;
            marketRows.Add(new OpsMarketHealth(key, label, d?.ToString("yyyy-MM-dd"), age, isStale));
        }

        using var proc = Process.GetCurrentProcess();
        var workingSetMb = Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 1);
        var managedMb = Math.Round(GC.GetTotalMemory(false) / (1024.0 * 1024.0), 1);
        var uptimeSec = Math.Max(0L, (long)(DateTimeOffset.UtcNow - ProcessStartedUtc).TotalSeconds);

        return new OpsDataHealth(
            Companies: companyCount,
            Locations: locationCount,
            Executives: 0,
            AsOfDate: meta.AsOfDate?.ToString("yyyy-MM-dd"),
            IsSampleData: meta.IsSampleData,
            WorkingSetMb: workingSetMb,
            ManagedHeapMb: managedMb,
            UptimeSeconds: uptimeSec,
            Markets: marketRows);
    }

    /// <summary>A backup that failed or is getting old. The key has the day in it, so an acknowledged one comes back tomorrow.</summary>
    public static IEnumerable<OpsAlert> BackupAlerts(IEnumerable<BackupState> states, BackupOptions options, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        foreach (var s in states)
        {
            var age = s.Latest is { } latest ? today.DayNumber - latest.DayNumber : (int?)null;
            if (s.Error is null && age <= options.WarnAfterDays) continue;
            var last = s.Latest is { } day ? $"The last good one is from {day:yyyy-MM-dd}." : "There is no good one yet.";
            yield return new OpsAlert($"backup:{s.Name}:{today:yyyy-MM-dd}", age is null || age > options.WarnAfterDays ? "error" : "warn", "backup",
                $"Backup of '{s.Name}' {(s.Error is null ? "is old" : "failed")}", s.Error is null ? last : $"{last} {s.Error}", s.Name);
        }
    }

    private static IReadOnlyList<OpsAlert> BuildAlerts(
        IReadOnlyList<OpsAgentRecord> agents,
        IReadOnlyList<OpsRunRecord> recentRuns,
        OpsDataHealth data,
        IEnumerable<OpsAlert> backups,
        OpsStore store)
    {
        var raw = new List<OpsAlert>();
        if (agents.Count == 0)
        {
            raw.Add(new OpsAlert("agent_none", "warn", "agent_offline", "No jobs agent connected yet",
                "Install the worker on a PC from PCs & Install.", null));
        }
        else
        {
            foreach (var a in agents.Where(x => x.Status == "offline"))
            {
                raw.Add(new OpsAlert($"agent_offline:{a.AgentId}", "warn", "agent_offline", $"Agent '{a.Name}' is offline",
                    $"Last heartbeat was at {a.LastHeartbeatUtc:u}. Queued commands will run when it reconnects.", a.AgentId));
            }
        }

        var latestByJob = recentRuns
            .GroupBy(r => (r.AgentId, r.JobId))
            .Select(g => g.OrderByDescending(r => r.StartedUtc).First());
        foreach (var run in latestByJob.Where(r => r.Status == "failed"))
        {
            raw.Add(new OpsAlert($"run_failed:{run.RunId}", "error", "run_failed", $"Job '{run.JobName}' failed",
                run.Summary ?? $"Exit code {run.ExitCode}. Open run {run.RunId} for the log tail.", run.RunId));
        }

        foreach (var m in data.Markets.Where(x => x.IsStale))
        {
            raw.Add(new OpsAlert($"stale_market:{m.Market}:{m.AsOfDate}", "warn", "stale_market", $"{m.Label} data is {m.AgeDays} days old",
                $"Last updated {m.AsOfDate}. Consider queueing a refresh job.", m.Market));
        }

        raw.AddRange(backups);

        var activeKeys = raw.Select(a => a.AlertKey).ToHashSet(StringComparer.Ordinal);
        store.ClearResolvedAlerts(activeKeys);

        return raw.Select(a =>
        {
            var (_, ackUtc, ackBy) = store.GetAlertState(a.AlertKey);
            return a with { Acknowledged = ackUtc.HasValue, AcknowledgedUtc = ackUtc, AcknowledgedBy = ackBy };
        }).ToList();
    }
}
