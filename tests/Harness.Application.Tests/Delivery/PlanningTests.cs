using Harness.Application.Delivery;
using Harness.Domain.Delivery;
using Harness.Domain.Projects;

namespace Harness.Application.Tests.Delivery;

public class PlanningTests
{
    [Fact]
    public void HandlesFencedPlansAndRejectsMalformedReplies()
    {
        var plan = AgentBrief.Parse("""
            ```json
            {"summary":"Plan","tasks":[{"title":"Unit","scope":"Implement","acceptance":"Check","dependsOn":[]}]}
            ```
            """);
        Assert.Equal("Unit", Assert.Single(plan.Tasks).Title);
        Assert.Throws<DeliveryConflict>(() => AgentBrief.Parse("No JSON here"));
        Assert.Throws<DeliveryConflict>(() => AgentBrief.Parse("{broken}"));
    }

    [Fact]
    public void ExplicitDecisionsOutliveTheBoundedChatWindow()
    {
        var board = new DeliveryBoard();
        board.Record("You", "obsolete text");
        board.Decide("Keep offline support");
        for (int i = 0; i < 15; i++) board.Record("You", "newer");
        var context = AgentBrief.Context(new(Project.Register("demo/test", "Offline"), 1, board));
        Assert.Contains("Keep offline support", context);
        Assert.DoesNotContain("obsolete text", context);
    }
}
