using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Ops;

/// <summary>Swappable outbound alert delivery channel (CP-73).</summary>
public interface IOpsAlertNotifier
{
    Task<bool> NotifyAsync(OpsAlert alert, CancellationToken ct);
}

/// <summary>
/// Dispatches Ops alerts via the configured adapter (<c>Log</c> or <c>Webhook</c>).
/// Works with Discord, Slack, ntfy.sh, Pushover, or a Cloudflare Email Worker webhook.
/// </summary>
public sealed class OpsAlertNotifier(
    IOptionsMonitor<OpsOptions> options,
    IHttpClientFactory httpClientFactory,
    ILogger<OpsAlertNotifier> logger) : IOpsAlertNotifier
{
    public async Task<bool> NotifyAsync(OpsAlert alert, CancellationToken ct)
    {
        var cfg = options.CurrentValue.Alerts;
        logger.LogWarning("OPS ALERT [{Severity}] {Title}: {Detail}", alert.Severity.ToUpperInvariant(), alert.Title, alert.Detail);

        if (!string.Equals(cfg.Provider, "Webhook", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(cfg.WebhookUrl))
        {
            return true;
        }

        try
        {
            var client = httpClientFactory.CreateClient("ops-alerts");
            var text = $"[CompanyPaisa Ops · {alert.Severity.ToUpperInvariant()}] {alert.Title} — {alert.Detail}";
            var payload = JsonSerializer.Serialize(new
            {
                text,
                content = text, // Discord-compatible
                severity = alert.Severity,
                kind = alert.Kind,
                title = alert.Title,
                detail = alert.Detail,
                alertKey = alert.AlertKey,
                atUtc = DateTimeOffset.UtcNow,
            });

            using var req = new HttpRequestMessage(HttpMethod.Post, cfg.WebhookUrl)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json"),
            };
            if (!string.IsNullOrWhiteSpace(cfg.WebhookAuthHeader))
            {
                req.Headers.TryAddWithoutValidation("Authorization", cfg.WebhookAuthHeader);
            }
            using var res = await client.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                logger.LogWarning("Alert webhook returned {StatusCode}", (int)res.StatusCode);
                return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Alert webhook delivery failed for {AlertKey}", alert.AlertKey);
            return false;
        }
    }
}
