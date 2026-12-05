using Harness.Application.Delivery;
using Harness.Application.Delivery.RunNext;
using Harness.Application.Workspace;
using Harness.Domain.Delivery;
using Harness.Domain.Projects;

namespace Harness.Application.Tests.Delivery;

public class ExecutionTests
{
    [Theory]
    [InlineData("codex", "Blocked")]
    [InlineData("copilot-cloud", "Review")]
    [InlineData("codex-cloud", "Remote")]
    public async Task PersistClaimBeforeCallAndCheckEvidence(string target, string expected)
    {
        var fixture = new Fixture(target);
        var execution = new ExecutionService(fixture, fixture, fixture);
        await execution.ExecuteAsync(fixture.State, fixture.Item, default);
        Assert.Equal(expected, fixture.Item.State);
        Assert.Equal(1, fixture.Submissions);
        if (target == "codex") Assert.Contains("No worktree changes", fixture.Item.Result);
        else Assert.Equal("task_test", fixture.Item.RemoteId);
        if (target == "copilot-cloud")
        {
            Assert.Equal(42, fixture.Item.PullNumber);
            Assert.Contains("verified-head", fixture.Item.Evidence);
        }
        if (target == "codex-cloud")
        {
            await execution.PollAsync(fixture.State, fixture.Item, default);
            Assert.Equal("Review", fixture.Item.State);
            Assert.Equal(1, fixture.Submissions);
        }
    }

    [Fact]
    public async Task InterruptedDispatchIsNeverAutomaticallyRepeated()
    {
        var fixture = new Fixture("copilot-cloud");
        fixture.Item.Start();
        fixture.Item.Attach(null, null, "known-id");
        var handler = new RunNextCommandHandler(fixture, new ExecutionService(fixture, fixture, fixture));
        await handler.Handle(new(fixture.State.Project.Id, true, true), default);
        Assert.Equal("Blocked", fixture.Item.State);
        Assert.Equal("known-id", fixture.Item.RemoteId);
        Assert.Equal(0, fixture.Submissions);
    }

    private sealed class Fixture : IAgentSessions, IDeliveryStore, ILocalWorkspace
    {
        public WorkspaceState State { get; private set; } = new(Project.Register("org/app", "Goal", "local"), 1, new());
        public WorkItem Item => State.Board.Items[0];
        public int Submissions { get; private set; }
        private string? savedState;
        private string? remote;

        public Fixture(string target)
        {
            State.Board.Propose([new("Task", "Scope", "Tests", [])]);
            State.Board.Approve(Item.Id, target, "sha", "main", "environment");
        }

        public Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct) => Task.FromResult(State);
        public Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct)
        {
            Assert.Equal(State.Version, state.Version);
            State = state with { Version = state.Version + 1 };
            savedState = Item.State;
            remote = Item.RemoteId;
            return Task.FromResult(State);
        }

        public async Task<AgentResult> RunAsync(AgentRequest request, Func<string, Task> checkpoint, CancellationToken ct)
        {
            if (request.ResumeId != null)
            {
                Assert.Equal("task_test", request.ResumeId);
                return new("Complete");
            }
            Assert.Equal("Running", savedState);
            Submissions++;
            if (request.Provider.EndsWith("-cloud"))
            {
                await checkpoint("task_test");
                Assert.Equal("task_test", remote);
            }
            return request.Provider == "codex-cloud" ? new("Pending", true) : new("https://github.com/org/app/pull/42");
        }
        public Task<GitChange> CreateWorktreeAsync(string path, Guid id, string revision, CancellationToken ct) =>
            Task.FromResult(new GitChange("isolated", "branch", revision));
        public Task<ReviewEvidence> InspectChangesAsync(string path, string revision, CancellationToken ct) =>
            Task.FromResult(new ReviewEvidence("", ""));
        public Task<RuntimeInventory> InventoryAsync(string? directory, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ActiveAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Checkout> InspectAsync(string path, CancellationToken ct) => throw new NotSupportedException();
        public Task<Discovery> DiscoverAsync(string? folder, bool github, CancellationToken ct) => throw new NotSupportedException();
        public Task<ReviewEvidence> InspectPullAsync(string repository, int number, CancellationToken ct)
        {
            Assert.Equal("org/app", repository);
            Assert.Equal(42, number);
            return Task.FromResult(new ReviewEvidence("CI pending", "+change", Head: "verified-head"));
        }
    }
}
