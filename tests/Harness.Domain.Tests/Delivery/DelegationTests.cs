using Harness.Domain.Delivery;

namespace Harness.Domain.Tests.Delivery;

public sealed class DelegationTests
{
    private readonly WorkRequest request = new() { Text = "Build a report", Account = "owner", Model = "claude-haiku-4.5", Status = "Delivery" };
    private readonly DeliveryBoard board = new();
    private readonly ProjectContext context = new("App", "owner", "", [], "Delegated", Policy: new(Delivery: "Draft", MaxTasks: 1));

    public DelegationTests()
    {
        board.Configure(context);
        board.Requests.Add(request);
        board.Propose([new("Report", "Scope", "Test", [], "org/app", ["a.cs"]),
            new("Totals", "Scope", "Test", [1], "org/app", ["b.cs"]),
            new("Login", "Scope", "Test", [], "org/app", ["c.cs"])], request.Id);
    }

    [Fact]
    public void ScopedAnswersContinueOnceWithoutInvalidatingIndependentPlans()
    {
        var q1 = board.Ask("How many?", null, "number", requestId: request.Id);
        var q2 = board.Ask("Confirmed?", null, "confirm", requestId: request.Id);
        request.Status = "Questions";
        board.Answer(q1, "2");
        Assert.Equal("Questions", request.Status);
        board.Answer(q2, "", ["Yes"]);
        Assert.Equal("Continue", request.Status);
        Assert.Throws<DeliveryConflict>(() => board.Answer(q1, "4"));
        Assert.All(board.Items, task => Assert.Equal("Draft", task.State));
        Assert.Equal(2, board.Decisions.Count);
    }

    [Fact]
    public void RevisionOnlyRedirectsAffectedTasks()
    {
        var old = board.Items[0];
        var next = board.Amend(old, new("Updated", "Change", "Test", [], "org/app", ["new.cs"]), "Use new contract");
        Assert.Equal(old.Id, next.PreviousId);
        Assert.Equal(2, next.PlanVersion);
        Assert.True(old.Stale);
        Assert.Equal(next.Id, Assert.Single(board.Items[1].Dependencies));
        Assert.Null(board.Items[2].ProxyNote);
        Assert.Equal(1, board.Items[2].PlanVersion);
    }

    [Fact]
    public void RevocationAndExpiryStopQueuedApprovals()
    {
        board.ProxyApprove(board.Items[0], request, 1, "sha", "main", "Ready");
        Assert.False(board.CanDispatch(board.Items[2], request));
        board.Configure(context with { Autonomy = "Supervised" });
        Assert.Equal("Draft", board.Items[0].State);
        Assert.False(board.Items[0].ProxyApproved);
        board.Configure(context with { Policy = new(Delivery: "Draft", ExpiresAt: DateTimeOffset.UtcNow.AddSeconds(-1)) });
        Assert.False(board.CanDispatch(board.Items[0], request));
    }

    [Fact]
    public void IntegrationNeedsVerifiedHeadIndependentReviewAndSeparateAuthority()
    {
        var item = board.Items[0];
        board.ProxyApprove(item, request, 1, "sha", "main", "Ready");
        item.Start();
        item.Attach("remote");
        item.Report(5, "head", "Evidence", true, false, "Reviewed");
        item.ReviewDisposition = "accept · checked";
        board.Review(item.Id, "accept", null);
        Assert.False(board.CanMerge(item));
        board.Configure(context with { Policy = new(Delivery: "Merge") });
        Assert.True(board.CanMerge(item));
        item.Report(5, "head", "Failed checks", false, false);
        Assert.False(board.CanMerge(item));
    }

    [Fact]
    public void DatabaseAndSecurityControlsCompose()
    {
        var p = new DecisionPolicy(Database: "Read");
        Assert.True(p.Allows("databaseRead"));
        Assert.False(p.Allows("databaseWrite"));
        Assert.False(p.AllowsFiles(["Migrations/add.cs", "Auth/check.cs"]));
        Assert.False((p with { Database = "Schema" }).AllowsFiles(["Migrations/add.cs", "Auth/check.cs"]));
        Assert.True((p with { Database = "Schema", Security = true }).AllowsFiles(["Migrations/add.cs", "Auth/check.cs"]));
        Assert.False(p.Allows("unrecognized"));
    }
}
