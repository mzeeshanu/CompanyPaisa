using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Api.Ops;

/// <summary>
/// Security helpers for the Ops Control Plane:
/// 1. Cloudflare Access RS256 JWT verification against team JWKS (<c>CP-76</c>).
/// 2. Agent HMAC-SHA256 request signing with timestamp skew + nonce replay protection (<c>CP-77</c>).
/// </summary>
public sealed class OpsSecurity(
    IOptionsMonitor<OpsOptions> options,
    IHostEnvironment env,
    IHttpClientFactory httpClientFactory,
    OpsStore store)
{
    private readonly SemaphoreSlim _jwksLock = new(1, 1);
    private Dictionary<string, RSAParameters> _jwks = new(StringComparer.Ordinal);
    private DateTimeOffset _jwksFetchedUtc = DateTimeOffset.MinValue;

    public sealed record AuthResult(bool Ok, string? Actor, int StatusCode, string? Reason);

    public bool IsAllowedHost(HttpContext http) =>
        options.CurrentValue.Enabled &&
        options.CurrentValue.IsOpsHost(http.Request.Host.Value, env.IsDevelopment());

    public static string ClientIp(HttpContext http) =>
        http.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
        ?? http.Connection.RemoteIpAddress?.ToString()
        ?? "unknown";

    /// <summary>Verifies a human console request via Cloudflare Access JWT (or localhost bypass in Development).</summary>
    public async Task<AuthResult> AuthenticateHumanAsync(HttpContext http, CancellationToken ct)
    {
        var opts = options.CurrentValue;
        var host = http.Request.Host.Value ?? "";
        var isLocalDev = env.IsDevelopment() && opts.AllowLocalhostInDevelopment &&
                         (host.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) ||
                          host.StartsWith("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                          host.StartsWith("[::1]", StringComparison.OrdinalIgnoreCase));

        var token = http.Request.Headers["Cf-Access-Jwt-Assertion"].FirstOrDefault()
                    ?? http.Request.Cookies["CF_Authorization"];

        if (string.IsNullOrWhiteSpace(token))
        {
            if (isLocalDev && string.IsNullOrWhiteSpace(opts.CloudflareAccess.Audience))
                return new AuthResult(true, "dev@localhost", StatusCodes.Status200OK, null);

            store.AppendAudit("anonymous", "human", ClientIp(http), "auth_check", http.Request.Path, "Missing Cf-Access-Jwt-Assertion", "denied");
            return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Cloudflare Access sign-in is required.");
        }

        var result = await VerifyCloudflareJwtAsync(token, opts.CloudflareAccess, ct);
        if (!result.Ok)
        {
            store.AppendAudit(result.Actor ?? "anonymous", "human", ClientIp(http), "auth_check", http.Request.Path, result.Reason, "denied");
        }
        return result;
    }

    /// <summary>Verifies an agent request signed with HMAC-SHA256 over method, path, timestamp, nonce, and body hash.</summary>
    public async Task<(AuthResult Auth, string BodyText)> AuthenticateAgentAsync(HttpContext http, CancellationToken ct)
    {
        http.Request.EnableBuffering();
        using var reader = new StreamReader(http.Request.Body, Encoding.UTF8, leaveOpen: true);
        var bodyText = await reader.ReadToEndAsync(ct);
        http.Request.Body.Position = 0;
        return (AuthenticateAgent(http, OpsStore.Sha256Hex(bodyText)), bodyText);
    }

    /// <summary>
    /// Verifies an agent request by its body's SHA-256, without reading the body: for large ones, which the caller must then
    /// check against that hash as they come in.
    /// </summary>
    public AuthResult AuthenticateAgent(HttpContext http, string bodyHash)
    {
        var agentId = http.Request.Headers["X-Agent-Id"].FirstOrDefault()?.Trim();
        var tsRaw = http.Request.Headers["X-Agent-Timestamp"].FirstOrDefault()?.Trim();
        var nonce = http.Request.Headers["X-Agent-Nonce"].FirstOrDefault()?.Trim();
        var sigHex = http.Request.Headers["X-Agent-Signature"].FirstOrDefault()?.Trim();

        if (string.IsNullOrWhiteSpace(agentId) || string.IsNullOrWhiteSpace(tsRaw) ||
            string.IsNullOrWhiteSpace(nonce) || string.IsNullOrWhiteSpace(sigHex))
        {
            store.AppendAudit(agentId ?? "unknown", "agent", ClientIp(http), "agent_auth", http.Request.Path, "Missing HMAC headers", "denied");
            return new AuthResult(false, agentId, StatusCodes.Status401Unauthorized, "Missing agent authentication headers.");
        }

        if (!long.TryParse(tsRaw, out var tsUnix))
        {
            store.AppendAudit(agentId, "agent", ClientIp(http), "agent_auth", http.Request.Path, "Invalid timestamp", "denied");
            return new AuthResult(false, agentId, StatusCodes.Status401Unauthorized, "Invalid timestamp.");
        }

        var now = DateTimeOffset.UtcNow;
        var skew = Math.Max(30, options.CurrentValue.AgentSigningMaxSkewSeconds);
        if (Math.Abs((now - DateTimeOffset.FromUnixTimeSeconds(tsUnix)).TotalSeconds) > skew)
        {
            store.AppendAudit(agentId, "agent", ClientIp(http), "agent_auth", http.Request.Path, "Timestamp outside allowed skew", "denied");
            return new AuthResult(false, agentId, StatusCodes.Status401Unauthorized, "Request timestamp expired.");
        }

        var secret = store.GetAgentSigningSecret(agentId);
        if (string.IsNullOrWhiteSpace(secret))
        {
            store.AppendAudit(agentId, "agent", ClientIp(http), "agent_auth", http.Request.Path, "Unknown agent key", "denied");
            return new AuthResult(false, agentId, StatusCodes.Status403Forbidden, "Unknown or unprovisioned agent.");
        }

        var expectedHex = SignatureHex(secret, http.Request.Method, http.Request.Path.Value ?? "/", tsRaw, nonce, bodyHash);
        var sigBytes = Encoding.UTF8.GetBytes(sigHex.ToLowerInvariant());
        var expBytes = Encoding.UTF8.GetBytes(expectedHex);
        if (sigBytes.Length != expBytes.Length || !CryptographicOperations.FixedTimeEquals(sigBytes, expBytes))
        {
            store.AppendAudit(agentId, "agent", ClientIp(http), "agent_auth", http.Request.Path, "Invalid HMAC signature", "denied");
            return new AuthResult(false, agentId, StatusCodes.Status403Forbidden, "Invalid signature.");
        }

        if (!store.TryConsumeNonce($"{agentId}:{nonce}", now, skew))
        {
            store.AppendAudit(agentId, "agent", ClientIp(http), "agent_auth", http.Request.Path, "Replayed nonce", "denied");
            return new AuthResult(false, agentId, StatusCodes.Status403Forbidden, "Replayed request nonce.");
        }

        return new AuthResult(true, agentId, StatusCodes.Status200OK, null);
    }

    public static string ComputeAgentSignatureHex(
        string secret, string method, string path, string timestampUnix, string nonce, string body) =>
        SignatureHex(secret, method, path, timestampUnix, nonce, OpsStore.Sha256Hex(body));

    /// <param name="bodyHash">SHA-256 of the body's bytes, in lowercase hex.</param>
    public static string SignatureHex(
        string secret, string method, string path, string timestampUnix, string nonce, string bodyHash)
    {
        var canonical = $"{method.ToUpperInvariant()}\n{path}\n{timestampUnix}\n{nonce}\n{bodyHash}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical)));
    }

    private async Task<AuthResult> VerifyCloudflareJwtAsync(string jwt, CloudflareAccessOptions cf, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(cf.TeamDomain) || string.IsNullOrWhiteSpace(cf.Audience))
            return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Cloudflare Access is not configured on the server.");

        var parts = jwt.Split('.');
        if (parts.Length != 3)
            return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Malformed Access token.");

        try
        {
            using var headerDoc = JsonDocument.Parse(Base64UrlDecode(parts[0]));
            using var payloadDoc = JsonDocument.Parse(Base64UrlDecode(parts[1]));
            var alg = headerDoc.RootElement.TryGetProperty("alg", out var a) ? a.GetString() : null;
            var kid = headerDoc.RootElement.TryGetProperty("kid", out var k) ? k.GetString() : null;
            if (!string.Equals(alg, "RS256", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(kid))
                return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Unsupported token algorithm.");

            var key = await GetCloudflareKeyAsync(cf, kid, ct);
            if (key is null)
                return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Unknown Cloudflare signing key.");

            using var rsa = RSA.Create();
            rsa.ImportParameters(key.Value);
            var signedBytes = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
            var sigBytes = Base64UrlDecode(parts[2]);
            if (!rsa.VerifyData(signedBytes, sigBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Invalid token signature.");

            var payload = payloadDoc.RootElement;
            var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!payload.TryGetProperty("exp", out var expEl) || expEl.GetInt64() <= nowUnix)
                return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Access token expired.");

            if (!AudienceMatches(payload, cf.Audience))
                return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Token audience mismatch.");

            var email = payload.TryGetProperty("email", out var em) ? em.GetString() : null;
            if (string.IsNullOrWhiteSpace(email))
                return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Token missing email claim.");

            if (cf.AllowedEmails.Length > 0 &&
                !cf.AllowedEmails.Any(e => string.Equals(e.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                return new AuthResult(false, email, StatusCodes.Status403Forbidden, "Email is not authorized for ops console.");
            }

            return new AuthResult(true, email, StatusCodes.Status200OK, null);
        }
        catch
        {
            return new AuthResult(false, null, StatusCodes.Status403Forbidden, "Failed to verify Access token.");
        }
    }

    private async Task<RSAParameters?> GetCloudflareKeyAsync(CloudflareAccessOptions cf, string kid, CancellationToken ct)
    {
        if (_jwks.TryGetValue(kid, out var cached) &&
            (DateTimeOffset.UtcNow - _jwksFetchedUtc).TotalMinutes < Math.Max(5, cf.JwksCacheMinutes))
            return cached;

        await _jwksLock.WaitAsync(ct);
        try
        {
            if (_jwks.TryGetValue(kid, out cached) &&
                (DateTimeOffset.UtcNow - _jwksFetchedUtc).TotalMinutes < Math.Max(5, cf.JwksCacheMinutes))
                return cached;

            var domain = cf.TeamDomain.Trim().TrimEnd('/');
            var url = domain.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? $"{domain}/cdn-cgi/access/certs"
                : $"https://{domain}/cdn-cgi/access/certs";

            var client = httpClientFactory.CreateClient("ops-jwks");
            using var res = await client.GetAsync(url, ct);
            if (!res.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            if (!doc.RootElement.TryGetProperty("keys", out var keysEl) || keysEl.ValueKind != JsonValueKind.Array)
                return null;

            var next = new Dictionary<string, RSAParameters>(StringComparer.Ordinal);
            foreach (var jwk in keysEl.EnumerateArray())
            {
                if (!jwk.TryGetProperty("kid", out var kEl) || !jwk.TryGetProperty("n", out var nEl) || !jwk.TryGetProperty("e", out var eEl))
                    continue;
                var id = kEl.GetString();
                if (string.IsNullOrWhiteSpace(id)) continue;
                next[id] = new RSAParameters
                {
                    Modulus = Base64UrlDecode(nEl.GetString()!),
                    Exponent = Base64UrlDecode(eEl.GetString()!),
                };
            }
            _jwks = next;
            _jwksFetchedUtc = DateTimeOffset.UtcNow;
            return _jwks.TryGetValue(kid, out var found) ? found : null;
        }
        finally
        {
            _jwksLock.Release();
        }
    }

    private static bool AudienceMatches(JsonElement payload, string expectedAud)
    {
        if (!payload.TryGetProperty("aud", out var audEl)) return false;
        if (audEl.ValueKind == JsonValueKind.String)
            return string.Equals(audEl.GetString(), expectedAud, StringComparison.Ordinal);
        if (audEl.ValueKind == JsonValueKind.Array)
            return audEl.EnumerateArray().Any(x => x.ValueKind == JsonValueKind.String &&
                                                   string.Equals(x.GetString(), expectedAud, StringComparison.Ordinal));
        return false;
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}
