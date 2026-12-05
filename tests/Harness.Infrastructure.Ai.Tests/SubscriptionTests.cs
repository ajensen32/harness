using Harness.Application.Delivery;
using Harness.Infrastructure.Ai;

namespace Harness.Infrastructure.Ai.Tests;

public class SubscriptionTests
{
    [Fact]
    public async Task DoesNotFallbackToDifferentProvider()
    {
        var agent = new AgentSessions();
        await Assert.ThrowsAsync<Harness.Application.Workspace.WorkspaceException>(() =>
            agent.RunAsync(new("unknown", "Nothing", "sample/fixture"), _ => Task.CompletedTask, default));
    }

    [LiveFact]
    [Trait("Category", "Live")]
    public async Task PlanWithLocalChatGptSignIn()
    {
        Assert.Equal("1", Environment.GetEnvironmentVariable("HARNESS_LIVE"));
        var folder = Directory.CreateTempSubdirectory("harness-live-");
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            var sessions = new AgentSessions();
            Assert.True((await sessions.InventoryAsync(folder.FullName, timeout.Token)).Codex);
            var answer = await sessions.RunAsync(new("codex", AgentBrief.Planning +
                "\nFor a fabricated sample calculator, plan just one task to add integer subtraction. No tools.",
                "sample/fixture", folder.FullName), _ => Task.CompletedTask, timeout.Token);
            Assert.Single(AgentBrief.Parse(answer.Text).Tasks);
            Assert.Empty(folder.GetFiles());
        }
        finally { folder.Delete(true); }
    }
}

internal sealed class LiveFactAttribute : FactAttribute
{
    public LiveFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("HARNESS_LIVE") != "1")
            Skip = "Live subscription calls require HARNESS_LIVE=1.";
    }
}
