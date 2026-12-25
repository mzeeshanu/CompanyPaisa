using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace CompanyPaisa.Ingestion.Client;

/// <summary>Who this PC is to the server: its key signs every request, and Cloudflare's token gets it past the edge.</summary>
public sealed record WorkerCredentials(string AgentId, string SigningKey, string CfAccessClientId = "", string CfAccessClientSecret = "")
{
    /// <summary>Signs a request over its method, path, time, a one-time number and its body's hash (ADR 0001).</summary>
    /// <param name="path">The path as the server sees it, without the query.</param>
    /// <param name="bodyHash">SHA-256 of the body's bytes in lowercase hex.</param>
    public void Sign(HttpRequestMessage request, string path, string bodyHash)
    {
        var time = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var nonce = Guid.NewGuid().ToString("N");
        var text = $"{request.Method.Method.ToUpperInvariant()}\n{path}\n{time}\n{nonce}\n{bodyHash}";
        request.Headers.Add("X-Agent-Id", AgentId);
        request.Headers.Add("X-Agent-Timestamp", time);
        request.Headers.Add("X-Agent-Nonce", nonce);
        request.Headers.Add("X-Agent-Signature",
            Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(SigningKey), Encoding.UTF8.GetBytes(text))));
        if (string.IsNullOrWhiteSpace(CfAccessClientId) || string.IsNullOrWhiteSpace(CfAccessClientSecret)) return;
        request.Headers.Add("CF-Access-Client-Id", CfAccessClientId);
        request.Headers.Add("CF-Access-Client-Secret", CfAccessClientSecret);
    }

    // A record prints its values; these mustn't end up in a log.
    public override string ToString() => $"WorkerCredentials {{ AgentId = {AgentId} }}";
}
