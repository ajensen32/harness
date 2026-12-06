using Harness.Application.Delivery;
using Harness.Application.Delivery.RunNext;
using Harness.Application.Delivery.CaptureScreenshot;
using Harness.Application.Workspace;
using Harness.Domain.Projects;
using Harness.Domain.Delivery;

namespace Harness.Application.Tests.Delivery;

public class ExecutionTests
{
    [Fact]
    public async Task DurableClaimAndRestartRecoverTheSameRemote()
    {
        var f = new Fixture();
        var handler = new RunNextCommandHandler(f, new(f, f, f, null!));
        await handler.Handle(new(f.State.Project.Id, true, true), default);
        Assert.Equal("Remote", f.Item.State);
        await handler.Handle(new(f.State.Project.Id, true, true), default);
        Assert.Equal("Review", f.Item.State);
        Assert.True(f.Item.Verified);
        Assert.Equal(1, f.Submissions);
        Assert.Equal(42, f.Item.PullNumber);
        Assert.Equal("head", f.Item.Head);
    }

    [Fact]
    public async Task InterruptedDispatchIsNeverAutomaticallyRepeated()
    {
        var f = new Fixture();
        f.Item.Start();
        var handler = new RunNextCommandHandler(f, new(f, f, f, null!));
        await handler.Handle(new(f.State.Project.Id, true, true), default);
        Assert.Equal("Blocked", f.Item.State);
        Assert.Equal(0, f.Submissions);
    }

    [Theory]
    [InlineData("scope")]
    [InlineData("base")]
    [InlineData("checks")]
    [InlineData("decision")]
    public async Task CannotAcceptUnverifiedChanges(string problem)
    {
        var f = new Fixture { Problem = problem };
        var execution = new ExecutionService(f, f, f, null!);
        await execution.ExecuteAsync(f.State, f.Item, default);
        if (problem == "decision") f.State.Board.Decide("Different requirements");
        await execution.PollAsync(f.State, f.Item, default);
        Assert.False(f.Item.Verified);
        Assert.Throws<DeliveryConflict>(() => f.State.Board.Review(f.Item.Id, "accept", null));
    }

    [Theory]
    [InlineData("other.html", "head")]
    [InlineData("index.html", "stale")]
    public async Task ScreenshotRejectsUnapprovedFilesAndStaleRevisionsBeforeOpeningBrowser(string file, string head)
    {
        var f = new Fixture("index.html");
        var execution = new ExecutionService(f, f, f, null!);
        await execution.ExecuteAsync(f.State, f.Item, default);
        await execution.PollAsync(f.State, f.Item, default);
        Assert.Equal("Review", f.Item.State);
        var handler = new CaptureScreenshotCommandHandler(f, null!);
        var command = new CaptureScreenshotCommand(f.State.Project.Id, f.State.Version, true,
            ItemId: f.Item.Id, File: file, Head: head);
        await Assert.ThrowsAsync<DeliveryConflict>(() => handler.Handle(command, default).AsTask());
    }

    private sealed class Fixture : IDeliveryStore, ICloudTasks, ILocalWorkspace
    {
        public WorkspaceState State { get; private set; } = new(Project.Register("org/app", "Goal"), 1, new());
        public WorkItem Item => State.Board.Items[0];
        public int Submissions { get; private set; }
        public string Problem { get; init; } = "";
        private string? saved;

        public Fixture(string path = "file")
        {
            State.Board.Propose([new("Task", "Scope", "Tests", [], Files: [path])]);
            State.Board.Approve(Item.Id, "claude-haiku-4.5", "user", 1, "sha", "main");
        }
        public Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct) => Task.FromResult(State);
        public Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct)
        {
            Assert.Equal(State.Version, state.Version);
            State = state with { Version = state.Version + 1 };
            saved = Item.State;
            return Task.FromResult(State);
        }
        public Task<RemoteBase> ResolveAsync(string repository, string account, CancellationToken ct) =>
            Task.FromResult(new RemoteBase(1, "main", "sha"));
        public Task<RemoteTask> SubmitAsync(string repository, string account, string model, string branch, string prompt, CancellationToken ct)
        {
            Assert.Equal("Running", saved);
            Assert.Contains(Item.Id.ToString(), prompt);
            Submissions++;
            return Task.FromResult(new RemoteTask("known-id","queued",null));
        }
        public Task<RemoteTask> ReadAsync(string repository, string account, string id, CancellationToken ct)
        {
            Assert.Equal("known-id", id);
            return Task.FromResult(new RemoteTask(id,"completed",42));
        }
        public Task<IReadOnlyList<Guid>> ActiveAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Checkout> InspectAsync(string path, CancellationToken ct) => throw new NotSupportedException();
        public Task<Discovery> DiscoverAsync(string? folder, bool github, CancellationToken ct) => throw new NotSupportedException();
        public Task<ReviewEvidence> InspectPullAsync(string repository, int number, CancellationToken ct, string? account = null)
        {
            Assert.Equal("org/app", repository);
            return Task.FromResult(new ReviewEvidence("CI", "+change", null, "head",
                [Problem == "scope" ? "other" : Item.Files[0]], Problem != "checks", false, Problem == "base" ? "next" : "sha"));
        }
    }
}
