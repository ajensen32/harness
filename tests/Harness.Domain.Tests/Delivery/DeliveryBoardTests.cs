using Harness.Domain.Delivery;

namespace Harness.Domain.Tests.Delivery;

public class DeliveryBoardTests
{
    private static Proposal TaskFor(string title, params int[] dependencies) => new(title, "scope", "verify", dependencies, Files: ["example.cs"]);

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
        void Approve(WorkItem item) => board.Approve(item.Id, "claude-haiku-4.5", "user", 2, "abc", "main");
        Assert.Throws<DeliveryConflict>(() => Approve(second));
        Approve(first);
        first.Start();
        first.Attach("remote");
        first.Report(1, "head", "Done", true, true);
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
        Assert.Throws<DeliveryConflict>(() => board.Items[0].RecordAttention(5));
        board.Review(board.Items[0].Id, "revise", "fix");
        board.Items[0].RecordAttention(5);
        Assert.Equal(5, board.Items[0].AttentionMinutes);
        Assert.Null(board.Items[1].AttentionMinutes);
        Assert.Equal(board.Items[2].Id, Assert.Single(board.Items[1].Dependencies));
        Assert.Equal("Draft", board.Items[2].State);
        board.Review(board.Items[2].Id, "revise", "fix again");
        Assert.Single(board.Inbox);
    }

    [Fact]
    public void ImprovementUsesNewEvidenceAndSeparatesWorkers()
    {
        var board = new DeliveryBoard();
        void Block(string reason)
        {
            board.Propose([TaskFor("Small implementation")]);
            var item = board.Items.Last();
            board.Approve(item.Id, "claude-haiku-4.5", "user", 2, "revision", "main");
            item.Start();
            item.Block(reason);
            board.Evaluate();
        }
        Block("Execution was interrupted. private fixture");
        Block("copilot");
        Assert.Empty(board.Inbox);
        Block("Execution was interrupted. private fixture");
        var suggestion = Assert.Single(board.Inbox);
        Assert.Contains("copilot-cloud", suggestion.Reason);
        Assert.Contains("interrupted", suggestion.Proposal);
        Assert.DoesNotContain("private fixture", suggestion.Proposal);
        board.Inbox[0] = suggestion with { Dismissed = true };
        board.Evaluate();
        Assert.Single(board.Inbox);
        Block("Execution was interrupted. private fixture");
        Assert.Single(board.Inbox);
        Block("Execution was interrupted. private fixture");
        Assert.Equal(2, board.Inbox.Count);
    }

    [Fact]
    public void AddingFirstRepositoryScopeSupersedesAnExistingPlan()
    {
        var board = new DeliveryBoard();
        board.Propose([TaskFor("Prior plan")]);
        board.Configure(new("Portal", "user", "", [new("org/app", "Source", "portal")]));
        Assert.Equal("Superseded", board.Items.Single().State);
    }

    [Fact]
    public void DelegationReusesOnlyTheLastHumanAnswerUntilContextChanges()
    {
        var board = new DeliveryBoard();
        var options = new ProjectContext("Portal", "user", "", [], "Delegated", ReuseAnswers: true);
        board.Configure(options);
        board.Ask("Which region?", null);
        board.Answer(board.Questions.Single().Id, "East");
        board.Ask("Which region?", "West");
        Assert.True(board.Questions.Last().Automatic);
        Assert.Equal("East", board.Questions.Last().Answer);
        board.Configure(options with { Paused = true });
        board.Ask("Which region?", null);
        Assert.Null(board.Questions.Last().Answer);
        board.Configure(options with { Knowledge = "New policy" });
        board.Ask("Which region?", null);
        Assert.Null(board.Questions.Last().Answer);
    }

    [Theory]
    [InlineData("src/../secrets")]
    [InlineData("src/**/*.ts")]
    [InlineData(".GIT/hooks")]
    [InlineData("src//file")]
    public void RejectsNonliteralFileScope(string path) => Assert.False(ProjectContext.SafePath(path));
}
