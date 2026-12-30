namespace CompanyPaisa.Api.Ops;

public sealed record OpsJobOptionSpec(
    string Name,
    string Label,
    IReadOnlyList<string> AllowedValues,
    string? DefaultValue = null);

public sealed record OpsJobDefinition(
    string Id,
    string Name,
    string Description,
    string ConcurrencyGroup,
    string? DefaultSchedule,
    DateTimeOffset? NextRunUtc,
    bool Paused,
    int TimeoutSeconds,
    IReadOnlyList<OpsJobOptionSpec> AllowedOptions);

public sealed record OpsAgentRecord(
    string AgentId,
    string Name,
    string Version,
    string HostName,
    string Status,
    DateTimeOffset LastHeartbeatUtc,
    long? DiskFreeBytes,
    long? DiskTotalBytes,
    string CatalogHash,
    IReadOnlyList<OpsJobDefinition> Jobs);

public sealed record OpsRunCounts(
    int Companies,
    int FinancialPeriods,
    int ExecutiveRows,
    int SalaryRows);

public sealed record OpsRunRecord(
    string RunId,
    string AgentId,
    string JobId,
    string JobName,
    string Status,
    string Trigger,
    DateTimeOffset StartedUtc,
    DateTimeOffset? FinishedUtc,
    int? ExitCode,
    string? Summary,
    int WarningsCount,
    OpsRunCounts? CountsBefore,
    OpsRunCounts? CountsAfter,
    IReadOnlyList<string> LogTail);

public sealed record OpsCommandRecord(
    string CommandId,
    string AgentId,
    string Kind,
    string? JobId,
    string? TargetRunId,
    IReadOnlyDictionary<string, string>? Options,
    string RequestedBy,
    DateTimeOffset CreatedUtc,
    string Status,
    string? ResultMessage);

public sealed record OpsAuditEntry(
    long Id,
    DateTimeOffset AtUtc,
    string Actor,
    string ActorKind,
    string Ip,
    string Action,
    string Target,
    string? Detail,
    string Outcome);

public sealed record OpsMarketHealth(
    string Market,
    string Label,
    string? AsOfDate,
    int? AgeDays,
    bool IsStale);

public sealed record OpsDataHealth(
    int Companies,
    int Locations,
    int Executives,
    string? AsOfDate,
    bool IsSampleData,
    double WorkingSetMb,
    double ManagedHeapMb,
    long UptimeSeconds,
    IReadOnlyList<OpsMarketHealth> Markets);

public sealed record OpsAlert(
    string AlertKey,
    string Severity,
    string Kind,
    string Title,
    string Detail,
    string? TargetId,
    bool Acknowledged = false,
    DateTimeOffset? AcknowledgedUtc = null,
    string? AcknowledgedBy = null);

// ---------- Data Confidence & Audit Worklist (CP-123) ----------

public sealed record OpsValidationCheck(
    string Area,
    string Check,
    string Level,
    int OpenCount,
    int ReviewedCount);

public sealed record OpsAgreementRow(
    string Measure,
    int Compared,
    int Within1Pct,
    int OneToTenPct,
    int Over10Pct,
    double AgreementPct);

public sealed record OpsDiscrepancyItem(
    string Company,
    string FiscalYear,
    string Ours,
    string AnnualReport,
    string Gap,
    string Currency);

public sealed record OpsWorklistDecision(
    string ItemKey,
    string Verdict,
    string? Note,
    string DecidedBy,
    DateTimeOffset DecidedUtc);

public sealed record OpsWorklistItem(
    string ItemKey,
    string Area,
    string Check,
    string Level,
    string CompanyId,
    string Finding,
    OpsWorklistDecision? Decision);

public sealed record OpsDataConfidenceResponse(
    string? ValidationReportUtc,
    int ErrorsCount,
    int OpenWarningsCount,
    int ReviewedCount,
    IReadOnlyList<OpsValidationCheck> Checks,
    string? CrossCheckUtc,
    int CompaniesRead,
    int CompaniesOk,
    int CompaniesNoReport,
    int CompaniesNoFigures,
    IReadOnlyList<OpsAgreementRow> AgreementMatrix,
    IReadOnlyList<OpsDiscrepancyItem> TopDiscrepancies,
    IReadOnlyList<OpsWorklistItem> Worklist);

public sealed record WorklistDecisionRequest(
    string ItemKey,
    string Verdict,
    string? Note);

public sealed record OpsOverviewResponse(
    string OverallHealth,
    DateTimeOffset GeneratedUtc,
    string ActorEmail,
    IReadOnlyList<OpsAgentRecord> Agents,
    IReadOnlyList<OpsRunRecord> ActiveRuns,
    IReadOnlyList<OpsRunRecord> RecentRuns,
    IReadOnlyList<OpsCommandRecord> PendingCommands,
    OpsDataHealth DataHealth,
    IReadOnlyList<OpsAlert> Alerts,
    IReadOnlyList<OpsAuditEntry> RecentAudit,
    IReadOnlyList<OpsAgentKeyRecord> AgentKeys,
    IReadOnlyList<CompanyPaisa.Backups.BackupState> Backups,
    IReadOnlyList<OpsDataUpdate> DataUpdates);

/// <summary>One time a PC sent a batch to the ingestion API. <paramref name="NeedsOk"/>: refused only for removing a lot, and nobody has allowed it yet.</summary>
public sealed record OpsDataUpdate(string BatchId, string Worker, DateTimeOffset AtUtc, string Outcome, string? Message, bool NeedsOk);

/// <summary>A PC's key as the console may know it: whether it works, and since when.</summary>
public sealed record OpsAgentKeyRecord(string AgentId, bool Active, DateTimeOffset ChangedUtc);

// ---------- Inbound requests ----------

public sealed record AgentHeartbeatRequest(
    string AgentId,
    string Name,
    string Version,
    string HostName,
    long? DiskFreeBytes,
    long? DiskTotalBytes,
    string CatalogHash,
    IReadOnlyList<OpsJobDefinition>? Jobs);

public sealed record AgentHeartbeatResponse(
    DateTimeOffset ServerUtc,
    IReadOnlyList<OpsCommandRecord> Commands);

public sealed record AgentRunReportRequest(
    string RunId,
    string AgentId,
    string JobId,
    string JobName,
    string Status,
    string Trigger,
    DateTimeOffset StartedUtc,
    DateTimeOffset? FinishedUtc,
    int? ExitCode,
    string? Summary,
    int WarningsCount,
    OpsRunCounts? CountsBefore,
    OpsRunCounts? CountsAfter,
    IReadOnlyList<string>? LogTail);

public sealed record AgentCommandAckRequest(
    string Status,
    string? ResultMessage);

public sealed record QueueCommandRequest(
    string AgentId,
    string Kind,
    string? JobId,
    string? TargetRunId,
    Dictionary<string, string>? Options);

/// <param name="ConnectionCode">The key with everything else a new PC's setup asks for, as one text to paste (CP-172).</param>
public sealed record RotateAgentKeyResponse(
    string AgentId,
    string PlaintextKey,
    DateTimeOffset RotatedUtc,
    string? ConnectionCode = null);
