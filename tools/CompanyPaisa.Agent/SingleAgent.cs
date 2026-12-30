using System.Security.Principal;

namespace CompanyPaisa.Agent;

/// <summary>
/// Lets one agent run per PC, and never as SYSTEM (CP-146). Each account has its own agent.db, so two copies can't see
/// each other's runs or the "one SEC client at a time" lock: on 2026-12-22 a SYSTEM service and a sign-in task were both
/// due to run the monthly refresh at the same minute.
/// </summary>
public sealed class SingleAgent : IDisposable
{
    /// <summary>Visible to every account and session on the PC.</summary>
    public const string DefaultName = @"Global\CompanyPaisaAgent";

    /// <param name="instance"><see cref="AgentOptions.Instance"/>.</param>
    public static string NameFor(string instance) => instance.Length == 0 ? DefaultName : $"{DefaultName}-{instance}";

    // The mutex existing is the claim; nobody waits on it. Windows removes it when the process ends, however it ends.
    private readonly Mutex _claim;

    private SingleAgent(Mutex claim) => _claim = claim;

    /// <summary>The claim to hold while the agent runs, or null with the reason this copy mustn't start.</summary>
    public static SingleAgent? TryClaim(out string? refusal, string name = DefaultName, bool? isSystem = null)
    {
        if (isSystem ?? RunsAsSystem())
        {
            refusal = "The agent must not run as SYSTEM (ADR 0001). Install it with CompanyPaisaSetup.exe or tools/install-agent.ps1.";
            return null;
        }

        Mutex? claim = null;
        bool first;
        try
        {
            claim = new Mutex(initiallyOwned: false, name, out first);
        }
        catch (UnauthorizedAccessException)
        {
            first = false;   // another account's agent holds it
        }

        if (!first)
        {
            claim?.Dispose();
            refusal = "Another CompanyPaisa agent is already running on this PC; this copy is stopping.";
            return null;
        }
        refusal = null;
        return new SingleAgent(claim!);
    }

    public void Dispose() => _claim.Dispose();

    private static bool RunsAsSystem()
    {
        if (!OperatingSystem.IsWindows()) return false;
        using var identity = WindowsIdentity.GetCurrent();
        return identity.IsSystem;
    }
}
