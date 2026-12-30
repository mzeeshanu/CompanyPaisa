namespace CompanyPaisa.Api.Ops;

/// <summary>
/// Settings for the private Ops Control Plane (<c>/ops/*</c>) and admin dashboard (<c>admin.companypaisa.com</c>).
/// See <c>docs/adr/0001-ops-control-plane.md</c>.
/// </summary>
public sealed class OpsOptions
{
    public const string SectionName = "Ops";

    /// <summary>Master switch for the control plane endpoints.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The only host on which <c>/ops/*</c> answers in production (default <c>admin.companypaisa.com</c>).
    /// Requests on any other host get 404 so public hosts never expose the ops surface.
    /// </summary>
    public string Host { get; set; } = "admin.companypaisa.com";

    /// <summary>Additional allowed ops hostnames (e.g. legacy <c>poweruser.companypaisa.com</c>).</summary>
    public string[] AdditionalHosts { get; set; } = [];

    /// <summary>When true in the Development environment, localhost / 127.0.0.1 are accepted without Cloudflare Access JWT.</summary>
    public bool AllowLocalhostInDevelopment { get; set; } = true;

    /// <summary>SQLite database file for agents, runs, commands, nonces, and the append-only audit log.</summary>
    public string DbPath { get; set; } = "../../data/ops/ops.db";

    /// <summary>Maximum allowed clock skew (seconds) for HMAC-signed agent requests.</summary>
    public int AgentSigningMaxSkewSeconds { get; set; } = 300;

    /// <summary>Maximum console commands an operator may queue per rolling hour.</summary>
    public int MaxCommandsPerHour { get; set; } = 60;

    /// <summary>Maximum log tail lines stored per run in the control plane (full logs stay in agent.db).</summary>
    public int MaxLogLinesPerRun { get; set; } = 200;

    /// <summary>Seconds without a heartbeat before an agent is considered offline.</summary>
    public int AgentOfflineAfterSeconds { get; set; } = 90;

    /// <summary>Days since a market's last data update before a stale-market alert is raised.</summary>
    public int StaleMarketAlertDays { get; set; } = 45;

    /// <summary>Outbound alert delivery settings (CP-73).</summary>
    public OpsAlertOptions Alerts { get; set; } = new();

    /// <summary>Directory containing data reports (validation-report.md, edgar-crosscheck.md, audit-worklist.csv).</summary>
    public string DataDirectory { get; set; } = "../../data";

    /// <summary>Cloudflare Access JWT verification settings for human console requests.</summary>
    public CloudflareAccessOptions CloudflareAccess { get; set; } = new();

    /// <summary>
    /// The Cloudflare service token the PCs pass Access with, put in each connection code. Blank: setup asks for it instead.
    /// Set it as a secret (<c>Ops__WorkerAccess__ClientId</c>, <c>Ops__WorkerAccess__ClientSecret</c>).
    /// </summary>
    public WorkerAccessOptions WorkerAccess { get; set; } = new();

    /// <summary>Optional bootstrap agent keys from environment variables (<c>Ops__BootstrapAgentKeys__zee-pc=...</c>).</summary>
    public Dictionary<string, string> BootstrapAgentKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool IsOpsHost(string? hostHeader, bool isDevelopment)
    {
        if (string.IsNullOrWhiteSpace(hostHeader)) return false;
        var hostOnly = StripPort(hostHeader);
        if (string.Equals(hostOnly, StripPort(Host), StringComparison.OrdinalIgnoreCase)) return true;
        foreach (var extra in AdditionalHosts)
        {
            if (!string.IsNullOrWhiteSpace(extra) &&
                string.Equals(hostOnly, StripPort(extra), StringComparison.OrdinalIgnoreCase))
                return true;
        }
        if (isDevelopment && AllowLocalhostInDevelopment &&
            (string.Equals(hostOnly, "localhost", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(hostOnly, "127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(hostOnly, "::1", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }
        return false;
    }

    private static string StripPort(string host)
    {
        var h = host.Trim();
        if (h.StartsWith('['))
        {
            var end = h.IndexOf(']');
            return end > 0 ? h[1..end] : h;
        }
        var colon = h.IndexOf(':');
        return colon > 0 ? h[..colon] : h;
    }
}

public sealed class WorkerAccessOptions
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
}

public sealed class CloudflareAccessOptions
{
    /// <summary>Your Cloudflare Zero Trust team domain, e.g. <c>gondallabs.cloudflareaccess.com</c>.</summary>
    public string TeamDomain { get; set; } = "";

    /// <summary>Application Audience (AUD) tag from the Cloudflare Access application.</summary>
    public string Audience { get; set; } = "";

    /// <summary>Email addresses allowed to access the ops console (case-insensitive).</summary>
    public string[] AllowedEmails { get; set; } = [];

    /// <summary>How long to cache Cloudflare's JWKS signing keys in memory.</summary>
    public int JwksCacheMinutes { get; set; } = 60;
}

public sealed class OpsAlertOptions
{
    /// <summary>Adapter name: <c>Log</c> (default) or <c>Webhook</c> (Slack/Discord/ntfy/Cloudflare email worker).</summary>
    public string Provider { get; set; } = "Log";

    /// <summary>Optional webhook endpoint URL when <see cref="Provider"/> is <c>Webhook</c>.</summary>
    public string WebhookUrl { get; set; } = "";

    /// <summary>Optional bearer token / Authorization header for the webhook.</summary>
    public string WebhookAuthHeader { get; set; } = "";

    /// <summary>Hours an agent must be offline before an outbound notification is sent (default 24h).</summary>
    public int OfflineNotifyHours { get; set; } = 24;
}
