using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Ops;

/// <summary>
/// Thread-safe SQLite backing store (<c>ops.db</c>) for the Ops Control Plane.
/// Stores agents, reported job catalogs, runs with capped log tails, pending commands,
/// replay-protection nonces, agent keys, and an append-only audit log. The keys themselves are kept, because checking a
/// signature needs them (ADR 0003): the file must stay private to the server.
/// </summary>
public sealed class OpsStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private readonly string _connectionString;
    private readonly IOptionsMonitor<OpsOptions> _options;
    private readonly object _gate = new();
    private bool _initialized;

    public OpsStore(IOptionsMonitor<OpsOptions> options, IHostEnvironment env)
    {
        _options = options;
        var rawPath = options.CurrentValue.DbPath;
        var fullPath = Path.IsPathRooted(rawPath)
            ? rawPath
            : Path.GetFullPath(Path.Combine(env.ContentRootPath, rawPath));
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
        }.ToString();
    }

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        if (!_initialized)
        {
            EnsureSchema(conn);
            SeedBootstrapKeys(conn);
            _initialized = true;
        }
        return conn;
    }

    private static void EnsureSchema(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA busy_timeout = 5000;

            CREATE TABLE IF NOT EXISTS ops_agents (
                agent_id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                version TEXT NOT NULL,
                host_name TEXT NOT NULL,
                last_heartbeat_utc TEXT NOT NULL,
                disk_free_bytes INTEGER NULL,
                disk_total_bytes INTEGER NULL,
                catalog_hash TEXT NOT NULL,
                jobs_json TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ops_agent_keys (
                agent_id TEXT PRIMARY KEY,
                key_hash TEXT NOT NULL,
                key_ciphertext TEXT NOT NULL,
                rotated_utc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ops_runs (
                run_id TEXT PRIMARY KEY,
                agent_id TEXT NOT NULL,
                job_id TEXT NOT NULL,
                job_name TEXT NOT NULL,
                status TEXT NOT NULL,
                trigger_kind TEXT NOT NULL,
                started_utc TEXT NOT NULL,
                finished_utc TEXT NULL,
                exit_code INTEGER NULL,
                summary TEXT NULL,
                warnings_count INTEGER NOT NULL DEFAULT 0,
                counts_before_json TEXT NULL,
                counts_after_json TEXT NULL,
                log_tail_json TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_ops_runs_started ON ops_runs(started_utc DESC);
            CREATE INDEX IF NOT EXISTS ix_ops_runs_status ON ops_runs(status);

            CREATE TABLE IF NOT EXISTS ops_commands (
                command_id TEXT PRIMARY KEY,
                agent_id TEXT NOT NULL,
                kind TEXT NOT NULL,
                job_id TEXT NULL,
                target_run_id TEXT NULL,
                options_json TEXT NULL,
                requested_by TEXT NOT NULL,
                created_utc TEXT NOT NULL,
                status TEXT NOT NULL,
                result_message TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_ops_commands_agent_status ON ops_commands(agent_id, status);

            CREATE TABLE IF NOT EXISTS ops_audit (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                at_utc TEXT NOT NULL,
                actor TEXT NOT NULL,
                actor_kind TEXT NOT NULL,
                ip TEXT NOT NULL,
                action TEXT NOT NULL,
                target TEXT NOT NULL,
                detail TEXT NULL,
                outcome TEXT NOT NULL
            );
            CREATE INDEX IF NOT EXISTS ix_ops_audit_at ON ops_audit(at_utc DESC);

            CREATE TABLE IF NOT EXISTS ops_nonces (
                nonce TEXT PRIMARY KEY,
                expires_utc TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ops_alert_state (
                alert_key TEXT PRIMARY KEY,
                notified_utc TEXT NULL,
                acknowledged_utc TEXT NULL,
                acknowledged_by TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS ops_worklist_decisions (
                item_key TEXT PRIMARY KEY,
                verdict TEXT NOT NULL,
                note TEXT NULL,
                decided_by TEXT NOT NULL,
                decided_utc TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    private void SeedBootstrapKeys(SqliteConnection conn)
    {
        var bootstrap = _options.CurrentValue.BootstrapAgentKeys;
        if (bootstrap is null || bootstrap.Count == 0) return;
        foreach (var (agentId, secret) in bootstrap)
        {
            if (string.IsNullOrWhiteSpace(agentId) || string.IsNullOrWhiteSpace(secret)) continue;
            using var check = conn.CreateCommand();
            check.CommandText = "SELECT 1 FROM ops_agent_keys WHERE agent_id = $id";
            check.Parameters.AddWithValue("$id", agentId.Trim());
            if (check.ExecuteScalar() is not null) continue;   // a cancelled key has a row too, so it doesn't come back

            using var ins = conn.CreateCommand();
            ins.CommandText = """
                INSERT INTO ops_agent_keys(agent_id, key_hash, key_ciphertext, rotated_utc)
                VALUES ($id, $hash, $secret, $now)
                """;
            ins.Parameters.AddWithValue("$id", agentId.Trim());
            ins.Parameters.AddWithValue("$hash", Sha256Hex(secret));
            ins.Parameters.AddWithValue("$secret", secret);
            ins.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            ins.ExecuteNonQuery();
        }
    }

    public string? GetAgentSigningSecret(string agentId)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT key_ciphertext FROM ops_agent_keys WHERE agent_id = $id";
            cmd.Parameters.AddWithValue("$id", agentId);
            return cmd.ExecuteScalar() as string;
        }
    }

    public RotateAgentKeyResponse RotateAgentKey(string agentId)
    {
        var keyBytes = RandomNumberGenerator.GetBytes(32);
        var plaintext = Convert.ToBase64String(keyBytes)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var now = DateTimeOffset.UtcNow;

        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO ops_agent_keys(agent_id, key_hash, key_ciphertext, rotated_utc)
                VALUES ($id, $hash, $secret, $now)
                ON CONFLICT(agent_id) DO UPDATE SET
                    key_hash = excluded.key_hash,
                    key_ciphertext = excluded.key_ciphertext,
                    rotated_utc = excluded.rotated_utc
                """;
            cmd.Parameters.AddWithValue("$id", agentId);
            cmd.Parameters.AddWithValue("$hash", Sha256Hex(plaintext));
            cmd.Parameters.AddWithValue("$secret", plaintext);
            cmd.Parameters.AddWithValue("$now", now.ToString("O"));
            cmd.ExecuteNonQuery();
        }
        return new RotateAgentKeyResponse(agentId, plaintext, now);
    }

    /// <summary>
    /// Takes the PC's key away: its next request is refused. The row stays, empty, so a key from the settings doesn't bring
    /// it back at the next start. A new key lets the PC in again. False when it has no key to cancel.
    /// </summary>
    public bool CancelAgentKey(string agentId)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE ops_agent_keys SET key_hash = '', key_ciphertext = '', rotated_utc = $now WHERE agent_id = $id AND key_ciphertext <> ''";
            cmd.Parameters.AddWithValue("$id", agentId);
            cmd.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            return cmd.ExecuteNonQuery() == 1;
        }
    }

    /// <summary>Every PC that has or had a key. Never the key.</summary>
    public IReadOnlyList<OpsAgentKeyRecord> ListAgentKeys()
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT agent_id, key_ciphertext <> '', rotated_utc FROM ops_agent_keys ORDER BY agent_id";
            using var r = cmd.ExecuteReader();
            var list = new List<OpsAgentKeyRecord>();
            while (r.Read()) list.Add(new OpsAgentKeyRecord(r.GetString(0), r.GetInt64(1) != 0, DateTimeOffset.Parse(r.GetString(2))));
            return list;
        }
    }

    public bool TryConsumeNonce(string nonce, DateTimeOffset nowUtc, int skewSeconds)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var prune = conn.CreateCommand();
            prune.CommandText = "DELETE FROM ops_nonces WHERE expires_utc < $now";
            prune.Parameters.AddWithValue("$now", nowUtc.ToString("O"));
            prune.ExecuteNonQuery();

            using var ins = conn.CreateCommand();
            ins.CommandText = "INSERT OR IGNORE INTO ops_nonces(nonce, expires_utc) VALUES ($n, $exp)";
            ins.Parameters.AddWithValue("$n", nonce);
            ins.Parameters.AddWithValue("$exp", nowUtc.AddSeconds(Math.Max(60, skewSeconds * 2)).ToString("O"));
            return ins.ExecuteNonQuery() == 1;
        }
    }

    public IReadOnlyList<OpsCommandRecord> RecordHeartbeat(AgentHeartbeatRequest req)
    {
        var now = DateTimeOffset.UtcNow;
        var jobsJson = JsonSerializer.Serialize(req.Jobs ?? [], JsonOpts);

        lock (_gate)
        {
            using var conn = Open();
            using var up = conn.CreateCommand();
            up.CommandText = """
                INSERT INTO ops_agents(agent_id, name, version, host_name, last_heartbeat_utc, disk_free_bytes, disk_total_bytes, catalog_hash, jobs_json)
                VALUES ($id, $name, $ver, $host, $now, $df, $dt, $hash, $jobs)
                ON CONFLICT(agent_id) DO UPDATE SET
                    name = excluded.name,
                    version = excluded.version,
                    host_name = excluded.host_name,
                    last_heartbeat_utc = excluded.last_heartbeat_utc,
                    disk_free_bytes = excluded.disk_free_bytes,
                    disk_total_bytes = excluded.disk_total_bytes,
                    catalog_hash = excluded.catalog_hash,
                    jobs_json = CASE WHEN excluded.jobs_json = '[]' AND ops_agents.catalog_hash = excluded.catalog_hash
                                     THEN ops_agents.jobs_json ELSE excluded.jobs_json END
                """;
            up.Parameters.AddWithValue("$id", req.AgentId);
            up.Parameters.AddWithValue("$name", req.Name);
            up.Parameters.AddWithValue("$ver", req.Version);
            up.Parameters.AddWithValue("$host", req.HostName);
            up.Parameters.AddWithValue("$now", now.ToString("O"));
            up.Parameters.AddWithValue("$df", (object?)req.DiskFreeBytes ?? DBNull.Value);
            up.Parameters.AddWithValue("$dt", (object?)req.DiskTotalBytes ?? DBNull.Value);
            up.Parameters.AddWithValue("$hash", req.CatalogHash);
            up.Parameters.AddWithValue("$jobs", jobsJson);
            up.ExecuteNonQuery();

            return ReadPendingCommands(conn, req.AgentId);
        }
    }

    public void UpsertRun(AgentRunReportRequest req)
    {
        var maxLines = Math.Max(20, _options.CurrentValue.MaxLogLinesPerRun);
        var tail = req.LogTail is { Count: > 0 }
            ? (req.LogTail.Count > maxLines ? req.LogTail.Skip(req.LogTail.Count - maxLines).ToList() : req.LogTail.ToList())
            : new List<string>();

        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO ops_runs(
                    run_id, agent_id, job_id, job_name, status, trigger_kind,
                    started_utc, finished_utc, exit_code, summary, warnings_count,
                    counts_before_json, counts_after_json, log_tail_json)
                VALUES (
                    $runId, $agentId, $jobId, $jobName, $status, $trigger,
                    $started, $finished, $exitCode, $summary, $warnings,
                    $before, $after, $logs)
                ON CONFLICT(run_id) DO UPDATE SET
                    status = excluded.status,
                    finished_utc = excluded.finished_utc,
                    exit_code = excluded.exit_code,
                    summary = excluded.summary,
                    warnings_count = excluded.warnings_count,
                    counts_before_json = COALESCE(excluded.counts_before_json, ops_runs.counts_before_json),
                    counts_after_json = COALESCE(excluded.counts_after_json, ops_runs.counts_after_json),
                    log_tail_json = CASE WHEN excluded.log_tail_json = '[]' THEN ops_runs.log_tail_json ELSE excluded.log_tail_json END
                """;
            cmd.Parameters.AddWithValue("$runId", req.RunId);
            cmd.Parameters.AddWithValue("$agentId", req.AgentId);
            cmd.Parameters.AddWithValue("$jobId", req.JobId);
            cmd.Parameters.AddWithValue("$jobName", req.JobName);
            cmd.Parameters.AddWithValue("$status", req.Status);
            cmd.Parameters.AddWithValue("$trigger", req.Trigger);
            cmd.Parameters.AddWithValue("$started", req.StartedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("$finished", req.FinishedUtc is { } f ? f.ToString("O") : DBNull.Value);
            cmd.Parameters.AddWithValue("$exitCode", (object?)req.ExitCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$summary", (object?)req.Summary ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$warnings", req.WarningsCount);
            cmd.Parameters.AddWithValue("$before", req.CountsBefore is not null ? JsonSerializer.Serialize(req.CountsBefore, JsonOpts) : DBNull.Value);
            cmd.Parameters.AddWithValue("$after", req.CountsAfter is not null ? JsonSerializer.Serialize(req.CountsAfter, JsonOpts) : DBNull.Value);
            cmd.Parameters.AddWithValue("$logs", JsonSerializer.Serialize(tail, JsonOpts));
            cmd.ExecuteNonQuery();
        }
    }

    public bool AckCommand(string agentId, string commandId, string status, string? resultMessage)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE ops_commands
                SET status = $status, result_message = $msg
                WHERE command_id = $cid AND agent_id = $aid
                """;
            cmd.Parameters.AddWithValue("$status", status);
            cmd.Parameters.AddWithValue("$msg", (object?)resultMessage ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$cid", commandId);
            cmd.Parameters.AddWithValue("$aid", agentId);
            return cmd.ExecuteNonQuery() == 1;
        }
    }

    public int CountCommandsInLastHour()
    {
        var cutoff = DateTimeOffset.UtcNow.AddHours(-1).ToString("O");
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM ops_commands WHERE created_utc >= $cutoff";
            cmd.Parameters.AddWithValue("$cutoff", cutoff);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
    }

    public OpsCommandRecord QueueCommand(QueueCommandRequest req, string requestedBy)
    {
        var command = new OpsCommandRecord(
            CommandId: $"cmd_{Guid.NewGuid():N}"[..16],
            AgentId: req.AgentId,
            Kind: req.Kind,
            JobId: req.JobId,
            TargetRunId: req.TargetRunId,
            Options: req.Options,
            RequestedBy: requestedBy,
            CreatedUtc: DateTimeOffset.UtcNow,
            Status: "pending",
            ResultMessage: null);

        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO ops_commands(command_id, agent_id, kind, job_id, target_run_id, options_json, requested_by, created_utc, status, result_message)
                VALUES ($cid, $aid, $kind, $jid, $rid, $opts, $by, $at, $status, NULL)
                """;
            cmd.Parameters.AddWithValue("$cid", command.CommandId);
            cmd.Parameters.AddWithValue("$aid", command.AgentId);
            cmd.Parameters.AddWithValue("$kind", command.Kind);
            cmd.Parameters.AddWithValue("$jid", (object?)command.JobId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$rid", (object?)command.TargetRunId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$opts", command.Options is not null ? JsonSerializer.Serialize(command.Options, JsonOpts) : DBNull.Value);
            cmd.Parameters.AddWithValue("$by", command.RequestedBy);
            cmd.Parameters.AddWithValue("$at", command.CreatedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("$status", command.Status);
            cmd.ExecuteNonQuery();
        }
        return command;
    }

    public void AppendAudit(string actor, string actorKind, string ip, string action, string target, string? detail, string outcome)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO ops_audit(at_utc, actor, actor_kind, ip, action, target, detail, outcome)
                VALUES ($at, $actor, $kind, $ip, $action, $target, $detail, $outcome)
                """;
            cmd.Parameters.AddWithValue("$at", DateTimeOffset.UtcNow.ToString("O"));
            cmd.Parameters.AddWithValue("$actor", actor);
            cmd.Parameters.AddWithValue("$kind", actorKind);
            cmd.Parameters.AddWithValue("$ip", ip);
            cmd.Parameters.AddWithValue("$action", action);
            cmd.Parameters.AddWithValue("$target", target);
            cmd.Parameters.AddWithValue("$detail", (object?)detail ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$outcome", outcome);
            cmd.ExecuteNonQuery();
        }
    }

    public IReadOnlyList<OpsAgentRecord> ListAgents()
    {
        var now = DateTimeOffset.UtcNow;
        var offlineAfter = TimeSpan.FromSeconds(Math.Max(30, _options.CurrentValue.AgentOfflineAfterSeconds));
        var list = new List<OpsAgentRecord>();

        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT agent_id, name, version, host_name, last_heartbeat_utc, disk_free_bytes, disk_total_bytes, catalog_hash, jobs_json
                FROM ops_agents ORDER BY agent_id
                """;
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var lastHb = DateTimeOffset.Parse(r.GetString(4));
                var jobs = JsonSerializer.Deserialize<List<OpsJobDefinition>>(r.GetString(8), JsonOpts) ?? [];
                var status = (now - lastHb) <= offlineAfter ? "online" : "offline";
                list.Add(new OpsAgentRecord(
                    AgentId: r.GetString(0),
                    Name: r.GetString(1),
                    Version: r.GetString(2),
                    HostName: r.GetString(3),
                    Status: status,
                    LastHeartbeatUtc: lastHb,
                    DiskFreeBytes: r.IsDBNull(5) ? null : r.GetInt64(5),
                    DiskTotalBytes: r.IsDBNull(6) ? null : r.GetInt64(6),
                    CatalogHash: r.GetString(7),
                    Jobs: jobs));
            }
        }
        return list;
    }

    public OpsAgentRecord? GetAgent(string agentId) =>
        ListAgents().FirstOrDefault(a => string.Equals(a.AgentId, agentId, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<OpsRunRecord> ListRuns(int limit = 40, string? status = null)
    {
        var list = new List<OpsRunRecord>();
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = status is null
                ? """
                  SELECT run_id, agent_id, job_id, job_name, status, trigger_kind, started_utc, finished_utc, exit_code, summary, warnings_count, counts_before_json, counts_after_json, log_tail_json
                  FROM ops_runs ORDER BY started_utc DESC LIMIT $lim
                  """
                : """
                  SELECT run_id, agent_id, job_id, job_name, status, trigger_kind, started_utc, finished_utc, exit_code, summary, warnings_count, counts_before_json, counts_after_json, log_tail_json
                  FROM ops_runs WHERE status = $st ORDER BY started_utc DESC LIMIT $lim
                  """;
            if (status is not null) cmd.Parameters.AddWithValue("$st", status);
            cmd.Parameters.AddWithValue("$lim", Math.Clamp(limit, 1, 200));
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(ReadRun(r));
        }
        return list;
    }

    public OpsRunRecord? GetRun(string runId)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT run_id, agent_id, job_id, job_name, status, trigger_kind, started_utc, finished_utc, exit_code, summary, warnings_count, counts_before_json, counts_after_json, log_tail_json
                FROM ops_runs WHERE run_id = $id
                """;
            cmd.Parameters.AddWithValue("$id", runId);
            using var r = cmd.ExecuteReader();
            return r.Read() ? ReadRun(r) : null;
        }
    }

    public IReadOnlyList<OpsCommandRecord> ListPendingCommands(string? agentId = null)
    {
        lock (_gate)
        {
            using var conn = Open();
            return ReadPendingCommands(conn, agentId);
        }
    }

    public IReadOnlyList<OpsAuditEntry> ListAudit(int limit = 50)
    {
        var list = new List<OpsAuditEntry>();
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT id, at_utc, actor, actor_kind, ip, action, target, detail, outcome
                FROM ops_audit ORDER BY id DESC LIMIT $lim
                """;
            cmd.Parameters.AddWithValue("$lim", Math.Clamp(limit, 1, 500));
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new OpsAuditEntry(
                    Id: r.GetInt64(0),
                    AtUtc: DateTimeOffset.Parse(r.GetString(1)),
                    Actor: r.GetString(2),
                    ActorKind: r.GetString(3),
                    Ip: r.GetString(4),
                    Action: r.GetString(5),
                    Target: r.GetString(6),
                    Detail: r.IsDBNull(7) ? null : r.GetString(7),
                    Outcome: r.GetString(8)));
            }
        }
        return list;
    }

    private static IReadOnlyList<OpsCommandRecord> ReadPendingCommands(SqliteConnection conn, string? agentId)
    {
        var list = new List<OpsCommandRecord>();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = agentId is null
            ? """
              SELECT command_id, agent_id, kind, job_id, target_run_id, options_json, requested_by, created_utc, status, result_message
              FROM ops_commands WHERE status = 'pending' ORDER BY created_utc ASC LIMIT 50
              """
            : """
              SELECT command_id, agent_id, kind, job_id, target_run_id, options_json, requested_by, created_utc, status, result_message
              FROM ops_commands WHERE agent_id = $aid AND status = 'pending' ORDER BY created_utc ASC LIMIT 50
              """;
        if (agentId is not null) cmd.Parameters.AddWithValue("$aid", agentId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var opts = r.IsDBNull(5)
                ? null
                : JsonSerializer.Deserialize<Dictionary<string, string>>(r.GetString(5), JsonOpts);
            list.Add(new OpsCommandRecord(
                CommandId: r.GetString(0),
                AgentId: r.GetString(1),
                Kind: r.GetString(2),
                JobId: r.IsDBNull(3) ? null : r.GetString(3),
                TargetRunId: r.IsDBNull(4) ? null : r.GetString(4),
                Options: opts,
                RequestedBy: r.GetString(6),
                CreatedUtc: DateTimeOffset.Parse(r.GetString(7)),
                Status: r.GetString(8),
                ResultMessage: r.IsDBNull(9) ? null : r.GetString(9)));
        }
        return list;
    }

    private static OpsRunRecord ReadRun(SqliteDataReader r) => new(
        RunId: r.GetString(0),
        AgentId: r.GetString(1),
        JobId: r.GetString(2),
        JobName: r.GetString(3),
        Status: r.GetString(4),
        Trigger: r.GetString(5),
        StartedUtc: DateTimeOffset.Parse(r.GetString(6)),
        FinishedUtc: r.IsDBNull(7) ? null : DateTimeOffset.Parse(r.GetString(7)),
        ExitCode: r.IsDBNull(8) ? null : r.GetInt32(8),
        Summary: r.IsDBNull(9) ? null : r.GetString(9),
        WarningsCount: r.GetInt32(10),
        CountsBefore: r.IsDBNull(11) ? null : JsonSerializer.Deserialize<OpsRunCounts>(r.GetString(11), JsonOpts),
        CountsAfter: r.IsDBNull(12) ? null : JsonSerializer.Deserialize<OpsRunCounts>(r.GetString(12), JsonOpts),
        LogTail: JsonSerializer.Deserialize<List<string>>(r.GetString(13), JsonOpts) ?? []);

    public (bool Notified, DateTimeOffset? AckUtc, string? AckBy) GetAlertState(string alertKey)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT notified_utc, acknowledged_utc, acknowledged_by FROM ops_alert_state WHERE alert_key = $k";
            cmd.Parameters.AddWithValue("$k", alertKey);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return (false, null, null);
            return (
                !r.IsDBNull(0),
                r.IsDBNull(1) ? null : DateTimeOffset.Parse(r.GetString(1)),
                r.IsDBNull(2) ? null : r.GetString(2));
        }
    }

    public bool TryMarkAlertNotified(string alertKey)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var check = conn.CreateCommand();
            check.CommandText = "SELECT notified_utc FROM ops_alert_state WHERE alert_key = $k";
            check.Parameters.AddWithValue("$k", alertKey);
            var existing = check.ExecuteScalar();
            if (existing is string s && !string.IsNullOrEmpty(s)) return false;

            using var up = conn.CreateCommand();
            up.CommandText = """
                INSERT INTO ops_alert_state(alert_key, notified_utc, acknowledged_utc, acknowledged_by)
                VALUES ($k, $now, NULL, NULL)
                ON CONFLICT(alert_key) DO UPDATE SET notified_utc = excluded.notified_utc
                """;
            up.Parameters.AddWithValue("$k", alertKey);
            up.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            up.ExecuteNonQuery();
            return true;
        }
    }

    public void AcknowledgeAlert(string alertKey, string actor)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var up = conn.CreateCommand();
            up.CommandText = """
                INSERT INTO ops_alert_state(alert_key, notified_utc, acknowledged_utc, acknowledged_by)
                VALUES ($k, NULL, $now, $by)
                ON CONFLICT(alert_key) DO UPDATE SET
                    acknowledged_utc = excluded.acknowledged_utc,
                    acknowledged_by = excluded.acknowledged_by
                """;
            up.Parameters.AddWithValue("$k", alertKey);
            up.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
            up.Parameters.AddWithValue("$by", actor);
            up.ExecuteNonQuery();
        }
    }

    public void ClearResolvedAlerts(IReadOnlySet<string> activeKeys)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var sel = conn.CreateCommand();
            sel.CommandText = "SELECT alert_key FROM ops_alert_state";
            var stale = new List<string>();
            using (var r = sel.ExecuteReader())
            {
                while (r.Read())
                {
                    var key = r.GetString(0);
                    if (!activeKeys.Contains(key)) stale.Add(key);
                }
            }
            foreach (var k in stale)
            {
                using var del = conn.CreateCommand();
                del.CommandText = "DELETE FROM ops_alert_state WHERE alert_key = $k";
                del.Parameters.AddWithValue("$k", k);
                del.ExecuteNonQuery();
            }
        }
    }

    public Dictionary<string, OpsWorklistDecision> ListWorklistDecisions()
    {
        var map = new Dictionary<string, OpsWorklistDecision>(StringComparer.Ordinal);
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT item_key, verdict, note, decided_by, decided_utc FROM ops_worklist_decisions";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var d = new OpsWorklistDecision(
                    ItemKey: r.GetString(0),
                    Verdict: r.GetString(1),
                    Note: r.IsDBNull(2) ? null : r.GetString(2),
                    DecidedBy: r.GetString(3),
                    DecidedUtc: DateTimeOffset.Parse(r.GetString(4)));
                map[d.ItemKey] = d;
            }
        }
        return map;
    }

    public OpsWorklistDecision SaveWorklistDecision(string itemKey, string verdict, string? note, string actor)
    {
        var decision = new OpsWorklistDecision(itemKey, verdict, note, actor, DateTimeOffset.UtcNow);
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO ops_worklist_decisions(item_key, verdict, note, decided_by, decided_utc)
                VALUES ($k, $v, $n, $by, $at)
                ON CONFLICT(item_key) DO UPDATE SET
                    verdict = excluded.verdict,
                    note = excluded.note,
                    decided_by = excluded.decided_by,
                    decided_utc = excluded.decided_utc
                """;
            cmd.Parameters.AddWithValue("$k", decision.ItemKey);
            cmd.Parameters.AddWithValue("$v", decision.Verdict);
            cmd.Parameters.AddWithValue("$n", (object?)decision.Note ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$by", decision.DecidedBy);
            cmd.Parameters.AddWithValue("$at", decision.DecidedUtc.ToString("O"));
            cmd.ExecuteNonQuery();
        }
        return decision;
    }

    public static string Sha256Hex(string input) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    public void Dispose() { /* connections are opened & disposed per operation */ }
}
