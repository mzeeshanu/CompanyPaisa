using System.Text.Json;
using CompanyPaisa.Ingestion;

namespace CompanyPaisa.Agent.Setup;

/// <summary>What setup was told. Anything left out keeps its present value, so an update needs none of it.</summary>
/// <param name="ConnectionCode">From the ops console. Holds this PC's key.</param>
/// <param name="AccessClientId">The Cloudflare service token, when the code comes without it.</param>
/// <param name="ContactEmail">Sent to sec.gov only: the SEC wants to know who is downloading.</param>
/// <param name="Name">How the console shows this PC.</param>
/// <param name="ReplaceOldAgent">"true" to remove the agent of tools/install-agent.ps1 (<see cref="IOldAgent"/>).</param>
public sealed record SetupRequest(string? ConnectionCode = null, string? AccessClientId = null, string? AccessClientSecret = null,
    string? ContactEmail = null, string? DataFolder = null, string? Name = null,
    string? ReplaceOldAgent = null)
{
    public bool ReplacesOldAgent => bool.TryParse(ReplaceOldAgent, out var yes) && yes;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <exception cref="SetupException">It isn't JSON.</exception>
    public static SetupRequest Read(string json)
    {
        try { return string.IsNullOrWhiteSpace(json) ? new() : JsonSerializer.Deserialize<SetupRequest>(json, Json) ?? new(); }
        // Without the parser's message: it can quote a secret.
        catch (JsonException) { throw new SetupException("The settings can't be read: they must be JSON, such as { \"connectionCode\": \"cp1...\", \"contactEmail\": \"...\", \"dataFolder\": \"...\" }."); }
    }

    /// <summary>The settings as they will be: the present ones with the answers put in.</summary>
    /// <exception cref="SetupException">Something is missing or wrong; the message says what.</exception>
    public AgentOptions Apply(AgentOptions? present)
    {
        var options = new AgentOptions
        {
            AgentId = present?.AgentId ?? "", Name = present?.Name ?? "", ControlPlaneUrl = present?.ControlPlaneUrl ?? "", SigningKey = present?.SigningKey ?? "",
            CfAccessClientId = present?.CfAccessClientId ?? "", CfAccessClientSecret = present?.CfAccessClientSecret ?? "",
            SecUserAgent = present?.SecUserAgent ?? "", DataFolder = present?.DataFolder ?? "",
        };
        if (Given(ConnectionCode))
        {
            ConnectionCode code;
            try { code = Ingestion.ConnectionCode.Parse(ConnectionCode!); }
            catch (FormatException ex) { throw new SetupException(ex.Message); }
            (options.ControlPlaneUrl, options.AgentId, options.SigningKey) = (code.Address.TrimEnd('/'), code.AgentId, code.SigningKey);
            if (Given(code.AccessClientId)) (options.CfAccessClientId, options.CfAccessClientSecret) = (code.AccessClientId, code.AccessClientSecret);
        }
        if (Given(AccessClientId)) options.CfAccessClientId = AccessClientId!.Trim();
        if (Given(AccessClientSecret)) options.CfAccessClientSecret = AccessClientSecret!.Trim();
        if (Given(ContactEmail)) options.SecUserAgent = $"CompanyPaisa {Email(ContactEmail!.Trim())}";
        if (Given(DataFolder)) options.DataFolder = DataFolder!.Trim();
        if (Given(Name)) options.Name = Name!.Trim();
        if (!Given(options.Name)) options.Name = Environment.MachineName;

        if (!Given(options.SigningKey)) throw new SetupException("The connection code is missing. The ops console makes one for this PC.");
        if (!Given(options.SecUserAgent)) throw new SetupException("The contact email is missing. The SEC wants to know who is downloading.");
        if (!Given(options.DataFolder)) throw new SetupException("The data folder is missing.");
        return options;
    }

    private static bool Given(string? value) => !string.IsNullOrWhiteSpace(value);

    private static string Email(string text) => System.Net.Mail.MailAddress.TryCreate(text, out var address) && address.Address == text
        ? text : throw new SetupException("That contact email isn't an email address.");
}

/// <summary>Setup can't go on. The message is for the person installing.</summary>
public sealed class SetupException(string message, Exception? inner = null) : Exception(message, inner);
