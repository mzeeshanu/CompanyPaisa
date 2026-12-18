using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Agent;

public sealed record ScheduleState(string JobId, bool Paused, DateTimeOffset? LastScheduledUtc);

/// <summary>
/// Local SQLite store (<c>%LOCALAPPDATA%\CompanyPaisa\agent.db</c>) for full run history,
/// full logs (source of truth on the PC), and persistent schedule pause/catch-up state (CP-64, CP-65).
/// </summary>
public sealed class AgentStore
{
    private readonly string _connectionString;
    private readonly object _gate = new();
    private bool _initialized;

    public AgentStore(IOptions<AgentOptions> options)
    {
        var path = options.Value.ResolveDbPath();
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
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
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                PRAGMA journal_mode = WAL;
                PRAGMA busy_timeout = 5000;

                CREATE TABLE IF NOT EXISTS agent_runs (
                    run_id TEXT PRIMARY KEY,
                    job_id TEXT NOT NULL,
                    job_name TEXT NOT NULL,
                    status TEXT NOT NULL,
                    trigger_kind TEXT NOT NULL,
                    started_utc TEXT NOT NULL,
                    finished_utc TEXT NULL,
                    exit_code INTEGER NULL,
                    summary TEXT NULL,
                    full_log TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS ix_agent_runs_started ON agent_runs(started_utc DESC);

                CREATE TABLE IF NOT EXISTS agent_schedules (
                    job_id TEXT PRIMARY KEY,
                    paused INTEGER NOT NULL DEFAULT 0,
                    last_scheduled_utc TEXT NULL
                );
                """;
            cmd.ExecuteNonQuery();
            _initialized = true;
        }
        return conn;
    }

    public ScheduleState GetScheduleState(string jobId)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT paused, last_scheduled_utc FROM agent_schedules WHERE job_id = $id";
            cmd.Parameters.AddWithValue("$id", jobId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return new ScheduleState(jobId, false, null);
            return new ScheduleState(
                jobId,
                r.GetInt32(0) != 0,
                r.IsDBNull(1) ? null : DateTimeOffset.Parse(r.GetString(1)));
        }
    }

    public void SetPaused(string jobId, bool paused)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO agent_schedules(job_id, paused, last_scheduled_utc)
                VALUES ($id, $p, NULL)
                ON CONFLICT(job_id) DO UPDATE SET paused = excluded.paused
                """;
            cmd.Parameters.AddWithValue("$id", jobId);
            cmd.Parameters.AddWithValue("$p", paused ? 1 : 0);
            cmd.ExecuteNonQuery();
        }
    }

    public void RecordScheduledRun(string jobId, DateTimeOffset atUtc)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO agent_schedules(job_id, paused, last_scheduled_utc)
                VALUES ($id, 0, $at)
                ON CONFLICT(job_id) DO UPDATE SET last_scheduled_utc = excluded.last_scheduled_utc
                """;
            cmd.Parameters.AddWithValue("$id", jobId);
            cmd.Parameters.AddWithValue("$at", atUtc.ToString("O"));
            cmd.ExecuteNonQuery();
        }
    }

    public void SaveRun(
        string runId, string jobId, string jobName, string status, string trigger,
        DateTimeOffset startedUtc, DateTimeOffset? finishedUtc, int? exitCode, string? summary, string fullLog)
    {
        lock (_gate)
        {
            using var conn = Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO agent_runs(run_id, job_id, job_name, status, trigger_kind, started_utc, finished_utc, exit_code, summary, full_log)
                VALUES ($id, $jid, $jname, $st, $tr, $start, $end, $code, $sum, $log)
                ON CONFLICT(run_id) DO UPDATE SET
                    status = excluded.status,
                    finished_utc = excluded.finished_utc,
                    exit_code = excluded.exit_code,
                    summary = excluded.summary,
                    full_log = excluded.full_log
                """;
            cmd.Parameters.AddWithValue("$id", runId);
            cmd.Parameters.AddWithValue("$jid", jobId);
            cmd.Parameters.AddWithValue("$jname", jobName);
            cmd.Parameters.AddWithValue("$st", status);
            cmd.Parameters.AddWithValue("$tr", trigger);
            cmd.Parameters.AddWithValue("$start", startedUtc.ToString("O"));
            cmd.Parameters.AddWithValue("$end", finishedUtc is { } f ? f.ToString("O") : DBNull.Value);
            cmd.Parameters.AddWithValue("$code", (object?)exitCode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$sum", (object?)summary ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$log", fullLog);
            cmd.ExecuteNonQuery();
        }
    }
}
