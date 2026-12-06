using Harness.Application.Delivery;
using Harness.Application.Delivery.AI.Primary;
using Harness.Application.Delivery.AI.Reviewer;
using Harness.Application.Delivery.DiscussProject;
using Harness.Domain.Delivery;
using Harness.Domain.Projects;
using System.Text.Json;

namespace Harness.Application.Tests.Delivery;

public sealed class TurnRecoveryTests
{
    private sealed class Fixture(params string[] replies) : IAgentSessions, IDeliveryStore
    {
        private readonly Project project = Project.Register("test/sample", "Sample");
        private string snapshot = "{}";
        private int version;
        public bool Conflict { get; init; }
        public bool ChangeContext { get; init; }
        public List<AgentRequest> Calls { get; } = [];
        public Task<string> RunAsync(AgentRequest request, CancellationToken ct)
        {
            Calls.Add(request);
            return Task.FromResult(replies[Calls.Count - 1]);
        }
        public Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ActiveAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(new WorkspaceState(project, version, JsonSerializer.Deserialize<DeliveryBoard>(snapshot)!));
        public async Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct)
        {
            if (++version == 2 && Conflict)
            {
                var current = await LoadAsync(project.Id, ct);
                if (ChangeContext) current.Board.Decide("Updated requirements");
                else current.Board.Record("Settings", "Concurrent update");
                snapshot = JsonSerializer.Serialize(current.Board);
                throw new DeliveryConflict("Concurrent update");
            }
            snapshot = JsonSerializer.Serialize(state.Board);
            return state with { Version = version };
        }
        public Task<WorkspaceState> Chat() => new PrimaryAgent(this, this).StartAsync(
            new DiscussProjectCommand(project.Id, 0, "claude-haiku-4.5", "Give suggestions", false, "owner", Mode: "Auto"), default);
    }

    [Fact]
    public async Task CompatibleSaveConflictReusesTheReplyExactlyOnce()
    {
        var fixture = new Fixture("Try a simpler form.") { Conflict = true };
        var result = await fixture.Chat();
        Assert.Single(fixture.Calls);
        Assert.Contains(result.Board.History, e => e.Text == "Concurrent update");
        Assert.Single(result.Board.History, e => e.Role == "Copilot");
        Assert.Equal("Completed", Assert.Single(result.Board.Requests).Status);
    }

    [Fact]
    public async Task ChangedDecisionBlocksStaleReply()
    {
        var fixture = new Fixture("Stale response") { Conflict = true, ChangeContext = true };
        await Assert.ThrowsAsync<DeliveryConflict>(fixture.Chat);
        Assert.Single(fixture.Calls);
        var result = await fixture.LoadAsync(default, default);
        Assert.Contains("Updated requirements", result.Board.Decisions);
        Assert.DoesNotContain(result.Board.History, e => e.Role == "Copilot");
    }

    [Fact]
    public async Task RepairsMalformedFormOnceWithoutPersistingPartialFields()
    {
        var fixture = new Fixture("""QUESTION: [{"text":"Partial"},{"kind":"single","text":"Missing options"}]""",
            """QUESTION: [{"text":"Continue?","kind":"confirm"}]""");
        var result = await fixture.Chat();
        Assert.Equal("Continue?", Assert.Single(result.Board.Questions).Text);
        Assert.Equal(2, fixture.Calls.Count);
        Assert.False(fixture.Calls[1].Discovery);
        Assert.Equal(2, Assert.Single(result.Board.Requests).Calls);
    }

    [Fact]
    public async Task StopsAfterOneRepairAttempt()
    {
        var fixture = new Fixture("PLAN:{", "invalid");
        await Assert.ThrowsAsync<DeliveryConflict>(fixture.Chat);
        Assert.Equal(2, fixture.Calls.Count);
        Assert.True(fixture.Calls[1].Structured);
        Assert.Empty((await fixture.LoadAsync(default, default)).Board.Items);
    }

    [Fact]
    public async Task StaticReviewCannotSupplyItsOwnTestEvidence()
    {
        var fixture = new Fixture("""{"assessment":"I ran tests and all passed","findings":[]}""",
            """{"assessment":"Scope matches the supplied diff.","findings":[]}""");
        var report = await IndependentReview.RunAsync(fixture, new("claude-haiku-4.5", "diff"), default);
        Assert.Contains("Scope matches", report);
        Assert.DoesNotContain("passed", report);
        Assert.All(fixture.Calls, c => { Assert.False(c.Discovery); Assert.NotNull(c.ResponseSchema); });
        Assert.Null(IndependentReview.Render("""{"assessment":"<function_calls>","findings":[]}"""));
    }
}
