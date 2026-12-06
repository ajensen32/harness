using Harness.Domain.Delivery;

namespace Harness.Domain.Tests.Delivery;

public class QuestionTests
{
    [Fact]
    public void ChoicesAreBoundToTheStoredQuestionAndCanOnlyBeSavedOnce()
    {
        var board = new DeliveryBoard();
        var id = board.Ask("Which?", null, "multiple", ["Web", "API"], true);
        Assert.Throws<DeliveryConflict>(() => board.Answer(id, "", ["Unknown"]));
        Assert.Throws<DeliveryConflict>(() => board.Answer(id, "", ["Web", "Web"]));
        Assert.Throws<DeliveryConflict>(() => board.Answer(id, "Bypass"));
        Assert.Empty(board.Decisions);
        board.Answer(id, "", ["API", "Web"], "  Jobs ");
        Assert.Equal("Which?\nAPI; Web; Jobs", Assert.Single(board.Decisions));
        Assert.Throws<DeliveryConflict>(() => board.Answer(id, "", ["API"]));
    }

    [Fact]
    public void DifferentOptionsNeverReuseAnEarlierDecision()
    {
        var board = new DeliveryBoard();
        board.Configure(new("App", "user", "", [], "Delegated", ReuseAnswers: true));
        var id = board.Ask("Where?", null, "single", ["US", "EU"]);
        Assert.Throws<DeliveryConflict>(() => board.Answer(id, "", ["US", "EU"]));
        Assert.Throws<DeliveryConflict>(() => board.Answer(id, "", [], "Elsewhere"));
        board.Answer(id, "", ["US"]);
        board.Ask("Where?", null, "single", ["US", "UK"]);
        Assert.Null(board.Questions.Last().Answer);
        board.Ask("Where?", null, "single", ["US", "EU"]);
        Assert.True(board.Questions.Last().Automatic);
    }

    [Theory]
    [InlineData("date", "2026-02-29", "2028-02-29")]
    [InlineData("number", "NaN", "-0.25")]
    [InlineData("text", "  ", "Free form")]
    public void TypedAnswersUseInvariantValidation(string kind, string bad, string good)
    {
        var board = new DeliveryBoard();
        var id = board.Ask("Value?", null, kind);
        Assert.Throws<DeliveryConflict>(() => board.Answer(id, bad));
        board.Answer(id, good);
        Assert.Equal(good, Assert.Single(board.Questions).Answer);
    }
}
