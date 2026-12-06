using Harness.Application.Delivery;
using Harness.Application.Workspace;
using Harness.Infrastructure.Ai;

namespace Harness.Infrastructure.Ai.Tests;

public class CopilotSessionTests
{
    [Fact]
    public async Task NoAutomaticModelRouting()
    {
        var agent = new AgentSessions();
        await Assert.ThrowsAsync<WorkspaceException>(() => agent.RunAsync(new("auto","test"),default));
    }

    [LiveFact]
    [Trait("Category","Live")]
    public async Task VerifySyntheticTurnWithCheapModel()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var agent = new AgentSessions();
        var inventory = await agent.InventoryAsync(null, timeout.Token);
        Assert.True(inventory.Copilot, inventory.Notice);
        var model = inventory.Models.First(m => m.Id.Contains("haiku") || m.Id.Contains("flash"));
        var answer = await agent.RunAsync(new(model.Id, "Return just the result of 17+25, using digits.", Account: inventory.Login), timeout.Token);
        Assert.Contains("42", answer);
    }
}

internal sealed class LiveFactAttribute : FactAttribute
{
    public LiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("HARNESS_LIVE") != "1") Skip = "Requires an authorized live Copilot test.";
    }
}
