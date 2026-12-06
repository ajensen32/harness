using Harness.Domain.Delivery;

namespace Harness.Domain.Tests.Delivery;

public class DeliveryBoardTests
{
    private static Proposal TaskFor(string title, params int[] dependencies) => new(title, "scope", "verify", dependencies);

    [Fact]
    public void InvalidDependencyRejectsWholeBatch()
    {
        var board = new DeliveryBoard();
        Assert.Throws<DeliveryConflict>(() => board.Propose([TaskFor("First"), TaskFor("Self", 2)]));
        Assert.Empty(board.Items);
    }

    [Fact]
    public void DependenciesRequireAcceptanceAndChangedDecisionsInvalidateQueuedWork()
    {
        var board = new DeliveryBoard();
        board.Propose([TaskFor("One"), TaskFor("Two", 1)]);
        var first = board.Items[0];
        var second = board.Items[1];
        void Approve(WorkItem item) => board.Approve(item.Id, "manual", "abc", "main", null);
        Assert.Throws<DeliveryConflict>(() => Approve(second));
        Approve(first);
        first.Start();
        first.Report("Done");
        board.Review(first.Id, "accept", null);
        Approve(second);
        board.Decide("New scope");
        Assert.Equal("Superseded", second.State);
        Assert.Throws<DeliveryConflict>(second.Start);
        Assert.Equal("Accepted", first.State);
    }

    [Fact]
    public void CorrectionsAreNewDraftsAndRewireDependentWork()
    {
        var board = new DeliveryBoard();
        board.Propose([TaskFor("One"), TaskFor("Two", 1)]);
        board.Review(board.Items[0].Id, "revise", "fix");
        Assert.Equal(board.Items[2].Id, Assert.Single(board.Items[1].Dependencies));
        Assert.Equal("Draft", board.Items[2].State);
        board.Review(board.Items[2].Id, "revise", "fix again");
        Assert.Single(board.Inbox);
    }

    [Fact]
    public void ImprovementUsesNewEvidenceAndSeparatesWorkers()
    {
        var board = new DeliveryBoard();
        void Block(string target)
        {
            board.Propose([TaskFor("Small implementation")]);
            var item = board.Items.Last();
            board.Approve(item.Id, target, "revision", "main", null);
            item.Start();
            item.Block("No worktree changes were found. Agent response: private fixture");
            board.Evaluate();
        }
        Block("codex");
        Block("copilot");
        Assert.Empty(board.Inbox);
        Block("codex");
        var suggestion = Assert.Single(board.Inbox);
        Assert.Contains("codex", suggestion.Reason);
        Assert.Contains("worktree", suggestion.Proposal);
        Assert.DoesNotContain("private fixture", suggestion.Proposal);
        board.Inbox[0] = suggestion with { Dismissed = true };
        board.Evaluate();
        Assert.Single(board.Inbox);
        Block("codex");
        Assert.Single(board.Inbox);
        Block("codex");
        Assert.Equal(2, board.Inbox.Count);
    }
}
