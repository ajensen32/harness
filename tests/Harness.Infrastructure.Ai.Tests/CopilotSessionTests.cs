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
    [Trait("Category", "Live")]
    public async Task ReviewUsesStructuredFindingsWithNoExecutionClaims()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var agent = new AgentSessions();
        var inventory = await agent.InventoryAsync(null, timeout.Token);
        var model = inventory.Models.First(m => m.Id.Contains("haiku"));
        var result = await Harness.Application.Delivery.AI.Reviewer.IndependentReview.RunAsync(agent,
            new(model.Id, "Implement subtraction of two numbers in JavaScript.\n+ function difference(a,b){return a+b}",
                Account: inventory.Login), timeout.Token);
        Assert.StartsWith("### Static review", result);
        Assert.DoesNotContain("No findings reported.", result);
    }

    private sealed class SelectedBrokenServer : IAgentToolPreferences
    {
        public Task<AgentToolPreferences?> GetAsync(Guid projectId, string account, CancellationToken ct) =>
            Task.FromResult<AgentToolPreferences?>(new(["mcp:probe-unavailable"]));
        public Task SaveAsync(Guid projectId, string account, AgentToolPreferences preferences, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    [LiveFact]
    [Trait("Category","Live")]
    public async Task VerifySyntheticTurnWithCheapModel()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var agent = new AgentSessions();
        var inventory = await agent.InventoryAsync(null, timeout.Token);
        Assert.True(inventory.Copilot, inventory.Notice);
        var model = inventory.Models.First(m => m.Id.Contains("haiku"));
        var folder = Directory.CreateTempSubdirectory("harness-mcp-");
        try
        {
            var settings = folder.CreateSubdirectory(".vscode");
            await File.WriteAllTextAsync(Path.Combine(settings.FullName, "mcp.json"),
                """{"servers":{"probe-unavailable":{"command":"missing","type":"invalid"}}}""", timeout.Token);
            var turn = new ChatTurn();
            var selected = new AgentSessions(preferences: new SelectedBrokenServer());
            var answer = await selected.RunAsync(new(model.Id, "Return just the result of 17+25, using digits.",
                folder.FullName, Guid.NewGuid(), inventory.Login, Discovery: true, Turn: turn), timeout.Token);
            Assert.Contains("42", answer);
            Assert.Contains(turn.Trace, step => step.Kind == "warning" && step.Text.Contains("probe-unavailable"));
        }
        finally { folder.Delete(true); }
    }
}

internal sealed class LiveFactAttribute : FactAttribute
{
    public LiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("HARNESS_LIVE") != "1") Skip = "Requires an authorized live Copilot test.";
    }
}
