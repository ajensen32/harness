using Harness.Application.Delivery;
using Harness.Application.Delivery.AI.Primary;
using Harness.Application.Delivery.AI.DeveloperProxy;
using Harness.Domain.Delivery;
using Harness.Domain.Projects;

namespace Harness.Application.Tests.Delivery;

public sealed class ConversationTests
{
    private static WorkspaceState State(out WorkRequest request)
    {
        var state = new WorkspaceState(Project.Register("org/product", "Offline tools"), 1, new());
        request = new() { Text = "Original immutable brief", Model = "claude-haiku-4.5", Account = "owner" };
        state.Board.Requests.Add(request);
        return state;
    }

    [Fact]
    public void LargeRequestsCarryEveryRequirementAcrossBatches()
    {
        var state = State(out var request);
        var requirements = Enumerable.Range(1, 50).Select(n => new Requirement("R" + n, "Feature " + n)).ToArray();
        foreach (var batch in requirements.Chunk(12))
        {
            var parent = state.Board.Items.LastOrDefault();
            var plans = batch.Select(r => new Proposal(r.Text, "Details", "Checks", [], Files: [r.Id + ".html"],
                RequirementIds: [r.Id], Prerequisites: parent == null ? [] : [parent.Id])).ToArray();
            new PlanBatch("Build", requirements, plans).Apply(state, request, []);
            if (state.Board.Items.Count < 50)
            {
                Assert.Equal("Planning", request.Status);
                Assert.Throws<DeliveryConflict>(() => state.Board.Approve(state.Board.Items[0].Id, request.Model, "owner", 1, "sha", "main"));
            }
        }
        Assert.Equal("Delivery", request.Status);
        Assert.Equal(5, request.Batches);
        Assert.Equal(state.Board.Items[47].Id, Assert.Single(state.Board.Items[49].Dependencies));
        Assert.Equal(requirements.Select(r => r.Id), state.Board.Items.SelectMany(t => t.RequirementIds));
        Assert.All(request.Requirements, r => Assert.Contains(request.Id.ToString(), r.Source));
    }

    [Fact]
    public void ModelCoveringOnlyItsOwnPartialInventoryCannotDispatch()
    {
        var state = State(out _);
        var request = new WorkRequest { Text = "Build 50 features", Account = "owner", Model = "claude-haiku-4.5" };
        state.Board.Requests.Add(request);
        foreach (var start in new[] { 1, 26 })
        {
            var records = Enumerable.Range(start, 25).Select(i => new Requirement("R" + i, "Lookup " + i)).ToArray();
            new PlanBatch("Lookups", records, [new("Group", "Scope", "Verify", [], Files: [start + ".html"],
                RequirementIds: records.Select(r => r.Id).ToArray())]).Apply(state, request, []);
            Assert.Equal(start == 1 ? "Planning" : "Delivery", request.Status);
        }
        Assert.Equal(50, request.Requirements.Count);
    }

    [Theory]
    [InlineData("R2", "a.cs", 0)]
    [InlineData("R1", "../secrets", 0)]
    [InlineData("R1", "a.cs", 1)]
    public void RejectsUnknownRequirementsEscapesAndCycles(string id, string file, int dependency)
    {
        var state = State(out var request);
        var batch = new PlanBatch("Build", [new("R1", "Original")],
            [new("Task", "Scope", "Check", dependency > 0 ? [dependency] : [], Files: [file], RequirementIds: [id])]);
        Assert.Throws<DeliveryConflict>(() => batch.Apply(state, request, []));
        Assert.Empty(state.Board.Items);
    }

    [Fact]
    public void ContextKeepsOriginalDecisionsAndCorrectionsBeyondChatBudget()
    {
        var state = State(out var request);
        state.Board.Decide("Use approved terminology");
        request.Corrections.Add("Keep the CSV contract");
        for (int i = 0; i < 200; i++) state.Board.Record("You", new string('x', 100) + " note " + i);
        var context = RequestContext.Build(state, request);
        Assert.Contains(request.Text, context);
        Assert.Contains("approved terminology", context);
        Assert.Contains("CSV contract", context);
        Assert.DoesNotContain("note 0", context);
        Assert.Contains("note 199", context);
        Assert.Contains(request.ContextSources, x => x.Contains("omitted"));
    }

    [Theory]
    [InlineData("Shadow", false)]
    [InlineData("Delegated", true)]
    public async Task DeveloperDecisionDoesNotOverrideAuthority(string autonomy, bool expected)
    {
        var state = State(out var request);
        var board = state.Board;
        board.Configure(new("Product", "owner", "", [], autonomy, Policy: new()));
        var first = board.Ask("Format?", null, "single", ["24h", "12h"], requestId: request.Id);
        board.Questions[0] = board.Questions[0] with { Category = "technical" };
        board.Ask("Billing?", null, "date", requestId: request.Id);
        var proxy = new ProxyAgent(new FixedResponse(), null!, null!);
        await proxy.ResolveAsync(state, request, board.Questions[0], default);
        await proxy.ResolveAsync(state, request, board.Questions[1], default);
        Assert.Equal(expected, board.Questions.Single(q => q.Id == first).Automatic);
        if (expected)
        {
            board.ReopenProxyAnswer(first);
            Assert.Null(board.Questions[0].Answer);
            Assert.True(board.Questions[0].Deferred);
            Assert.Empty(board.Decisions);
            Assert.Throws<DeliveryConflict>(() => board.ReopenProxyAnswer(first));
        }
        Assert.Null(board.Questions[1].Answer);
        Assert.NotNull(board.Questions[1].ProxyNote);
    }

    private sealed class FixedResponse : IAgentSessions
    {
        public Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> RunAsync(AgentRequest request, CancellationToken ct) => Task.FromResult("""
            {"action":"answer","categories":["technical"],"selections":["24h"],"reason":"Established convention"}
            """);
    }
}
