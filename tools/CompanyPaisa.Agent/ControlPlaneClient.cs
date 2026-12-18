using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Agent;

public sealed record InboundCommand(
    string CommandId,
    string AgentId,
    string Kind,
    string? JobId,
    string? TargetRunId,
    Dictionary<string, string>? Options);

public sealed record HeartbeatReply(
    DateTimeOffset ServerUtc,
    IReadOnlyList<InboundCommand> Commands);

/// <summary>
/// Outbound-only HTTPS client talking to <c>/ops/agent/*</c> on the Control Plane.
/// Signs every request with HMAC-SHA256 over method, path, timestamp, nonce, and body SHA-256.
/// </summary>
public sealed class ControlPlaneClient(
    IHttpClientFactory httpClientFactory,
    IOptions<AgentOptions> options,
    ILogger<ControlPlaneClient> logger)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(options.Value.ControlPlaneUrl) &&
        !string.IsNullOrWhiteSpace(options.Value.SigningKey);

    public async Task<HeartbeatReply?> SendHeartbeatAsync(object payload, CancellationToken ct)
    {
        using var res = await SendSignedAsync("/ops/agent/heartbeat", payload, ct);
        if (res is null || !res.IsSuccessStatusCode) return null;
        var text = await res.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<HeartbeatReply>(text, JsonOpts);
    }

    public async Task ReportRunAsync(object payload, CancellationToken ct)
    {
        using var _ = await SendSignedAsync("/ops/agent/runs", payload, ct);
    }

    public async Task AckCommandAsync(string commandId, string status, string? message, CancellationToken ct)
    {
        using var _ = await SendSignedAsync(
            $"/ops/agent/commands/{Uri.EscapeDataString(commandId)}/ack",
            new { status, resultMessage = message },
            ct);
    }

    private async Task<HttpResponseMessage?> SendSignedAsync(string path, object payload, CancellationToken ct)
    {
        var opts = options.Value;
        if (!IsConfigured) return null;

        var baseUrl = opts.ControlPlaneUrl.TrimEnd('/');
        var body = JsonSerializer.Serialize(payload, JsonOpts);
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var nonce = Guid.NewGuid().ToString("N");
        var sig = Sign(opts.SigningKey, "POST", path, ts, nonce, body);

        using var req = new HttpRequestMessage(HttpMethod.Post, baseUrl + path)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        req.Headers.Add("X-Agent-Id", opts.AgentId);
        req.Headers.Add("X-Agent-Timestamp", ts);
        req.Headers.Add("X-Agent-Nonce", nonce);
        req.Headers.Add("X-Agent-Signature", sig);

        if (!string.IsNullOrWhiteSpace(opts.CfAccessClientId) && !string.IsNullOrWhiteSpace(opts.CfAccessClientSecret))
        {
            req.Headers.Add("CF-Access-Client-Id", opts.CfAccessClientId);
            req.Headers.Add("CF-Access-Client-Secret", opts.CfAccessClientSecret);
        }

        try
        {
            var client = httpClientFactory.CreateClient("control-plane");
            var res = await client.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                logger.LogWarning("Control plane {Path} returned {StatusCode}", path, (int)res.StatusCode);
            }
            return res;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Control plane unreachable for {Path}: {Message}", path, ex.Message);
            return null;
        }
    }

    public static string Sign(string secret, string method, string path, string timestampUnix, string nonce, string body)
    {
        var bodyHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
        var canonical = $"{method.ToUpperInvariant()}\n{path}\n{timestampUnix}\n{nonce}\n{bodyHash}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical)));
    }
}
