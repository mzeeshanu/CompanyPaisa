namespace CompanyPaisa.Agent.Tests;

public class SingleAgentTests
{
    // Never the real name: an agent may be running on the PC the tests run on.
    private readonly string _name = $@"Global\CompanyPaisaAgent-test-{Guid.NewGuid():N}";

    [Fact]
    public void A_second_agent_is_refused_while_the_first_runs()
    {
        using var first = SingleAgent.TryClaim(out var none, _name, isSystem: false);
        Assert.NotNull(first);
        Assert.Null(none);

        Assert.Null(SingleAgent.TryClaim(out var refusal, _name, isSystem: false));
        Assert.Contains("already running", refusal);
    }

    [Fact]
    public void The_next_agent_can_start_once_the_first_has_stopped()
    {
        SingleAgent.TryClaim(out _, _name, isSystem: false)!.Dispose();
        using var next = SingleAgent.TryClaim(out _, _name, isSystem: false);
        Assert.NotNull(next);
    }

    [Fact]
    public void Running_as_system_is_refused()
    {
        Assert.Null(SingleAgent.TryClaim(out var refusal, _name, isSystem: true));
        Assert.Contains("not run as SYSTEM", refusal);
    }
}
