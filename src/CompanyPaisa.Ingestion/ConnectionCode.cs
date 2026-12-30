using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text.Json;

namespace CompanyPaisa.Ingestion;

/// <summary>
/// Everything a new PC needs to reach the console, as one text to paste (ADR 0003, decision 4). It holds the PC's key, so it
/// is a secret: shown once, never logged.
/// </summary>
/// <param name="Address">The console's address, such as https://admin.companypaisa.com.</param>
/// <param name="AccessClientId">The Cloudflare service token; blank when the server doesn't know it, and setup then asks.</param>
public sealed record ConnectionCode(string Address, string AgentId, string SigningKey, string AccessClientId = "", string AccessClientSecret = "")
{
    private const string Start = "cp1.";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string Encode()
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(this, Json);
        return $"{Start}{Base64Url.EncodeToString(bytes)}.{Checksum(bytes)}";
    }

    /// <summary>Spaces and line breaks from copying are ignored.</summary>
    /// <exception cref="FormatException">With what to do about it. Never contains the code.</exception>
    public static ConnectionCode Parse(string text)
    {
        text = string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
        if (!text.StartsWith(Start, StringComparison.Ordinal)) throw new FormatException("This isn't a connection code: it starts with \"cp1.\". Copy it from the ops console.");
        var parts = text[Start.Length..].Split('.');
        ConnectionCode? code = null;
        try
        {
            if (parts.Length == 2 && Base64Url.DecodeFromChars(parts[0]) is var bytes && Checksum(bytes) == parts[1])
                code = JsonSerializer.Deserialize<ConnectionCode>(bytes, Json);
        }
        catch (Exception ex) when (ex is FormatException or JsonException) { }
        if (code is null || string.IsNullOrWhiteSpace(code.AgentId) || string.IsNullOrWhiteSpace(code.SigningKey))
            throw new FormatException("The connection code is damaged or incomplete. Copy all of it again.");
        // The key signs requests and the Cloudflare secret travels with them: never over plain HTTP, except on this PC.
        if (!Uri.TryCreate(code.Address, UriKind.Absolute, out var uri) || !(uri.Scheme == Uri.UriSchemeHttps || uri is { Scheme: "http", IsLoopback: true }))
            throw new FormatException("The connection code's address isn't an https address.");
        return code;
    }

    /// <summary>Without the secrets, so one written to a log by accident gives nothing away.</summary>
    public override string ToString() => $"{AgentId} at {Address}";

    private static string Checksum(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes))[..8];
}
