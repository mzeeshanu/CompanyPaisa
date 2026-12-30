using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace CompanyPaisa.Agent;

/// <summary>Turns a secret into text that is worth nothing elsewhere, and back.</summary>
public interface ISecretProtector
{
    string Protect(string secret);

    /// <exception cref="CryptographicException">It was protected elsewhere, or is damaged.</exception>
    string Unprotect(string text);
}

/// <summary>
/// Windows' own encryption (DPAPI) for the account the agent runs under: the same file is useless on another PC or to
/// another account. It doesn't keep a secret from other programs that run as this account; nothing on the PC could.
/// </summary>
/// <param name="wholePc">
/// For this PC instead of one account: setup writes the keys and the service, another account, reads them. Setup also lets
/// only administrators and the service read the file.
/// </param>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public sealed class WindowsSecretProtector(bool wholePc) : ISecretProtector
{
    public WindowsSecretProtector() : this(wholePc: false) { }

    public string Protect(string secret) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, wholePc ? DataProtectionScope.LocalMachine : DataProtectionScope.CurrentUser));

    public string Unprotect(string text)
    {
        // The text itself says which of the two it was made for; Windows ignores the scope here.
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text), null, DataProtectionScope.CurrentUser));
        }
        catch (FormatException ex)
        {
            throw new CryptographicException("The protected text is damaged.", ex);
        }
    }
}

/// <summary>
/// Keeps the agent's keys encrypted in its settings file (CP-171). A key typed in as plain text works, and is encrypted the
/// next time the agent starts, so setup, a hand edit and an older file all need nothing special.
/// </summary>
public sealed class ProtectedSettings(ISecretProtector? protector, ILogger<ProtectedSettings> logger) : IPostConfigureOptions<AgentOptions>
{
    public const string FileName = "appsettings.Local.json";
    public const string Prefix = "windows-protected:";

    private static readonly string[] Secrets = [nameof(AgentOptions.SigningKey), nameof(AgentOptions.CfAccessClientSecret)];

    public void PostConfigure(string? name, AgentOptions options)
    {
        options.SigningKey = Read(nameof(AgentOptions.SigningKey), options.SigningKey);
        options.CfAccessClientSecret = Read(nameof(AgentOptions.CfAccessClientSecret), options.CfAccessClientSecret);
    }

    /// <summary>Blank when it can't be read: the agent then runs its jobs without the console, rather than signing with nonsense.</summary>
    private string Read(string key, string value)
    {
        if (!value.StartsWith(Prefix, StringComparison.Ordinal)) return value;
        try
        {
            if (protector is not null) return protector.Unprotect(value[Prefix.Length..]);
        }
        catch (CryptographicException) { }
        logger.LogError("Agent:{Key} was encrypted on another PC or for another Windows account, so it can't be read here. " +
            "Get a new one (the signing key from the Ops Console, the Cloudflare secret from Cloudflare) and install it again with them (CompanyPaisaSetup.exe, or tools/install-agent.ps1).", key);
        return "";
    }

    /// <summary>
    /// Encrypts the keys that are still plain text in the file. Only the agent that will run may call this: another account's
    /// copy would encrypt them for itself. The file is replaced whole or not at all, and never with something unreadable.
    /// </summary>
    public void Protect(string path)
    {
        if (protector is null || !File.Exists(path)) return;
        var temp = path + ".new";
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(path), new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (root?[AgentOptions.SectionName] is not JsonObject agent) return;

            var done = new List<string>();
            foreach (var key in Secrets)
            {
                if (agent[key] is not JsonValue node || !node.TryGetValue<string>(out var secret)) continue;
                if (string.IsNullOrWhiteSpace(secret) || secret.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                var text = protector.Protect(secret);
                if (protector.Unprotect(text) != secret) throw new CryptographicException($"{key} didn't come back the same.");
                agent[key] = Prefix + text;
                done.Add(key);
            }
            if (done.Count == 0) return;

            File.WriteAllText(temp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, path, overwrite: true);
            logger.LogInformation("Encrypted {Keys} in {File} for this Windows account.", string.Join(" and ", done), path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or CryptographicException)
        {
            // The keys still work as they are, so this mustn't stop the jobs. The next start tries again.
            logger.LogWarning("The keys in {File} are still plain text: {Message}", path, ex.Message);
            try { File.Delete(temp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
