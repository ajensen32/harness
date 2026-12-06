using Harness.Application.Delivery;
using Harness.Application.Delivery.CaptureScreenshot;
using Harness.Domain.Delivery;

namespace Harness.Application.Tests.Delivery;

public class QuestionFormTests
{
    [Fact]
    public void StructuredAndLegacyPromptsPreserveFieldIdentity()
    {
        var board = new DeliveryBoard();
        var ids = QuestionForms.Parse(board, """
            QUESTION: [{"text":"Enable?","kind":"confirm"},{"text":"Due?","kind":"date"}]
            """);
        Assert.Equal(board.Questions.Select(q => q.Id), ids);
        Assert.Equal(["Yes", "No"], board.Questions[0].Options!);
        Assert.Single(QuestionForms.Parse(board, "QUESTION: Name? RECOMMENDATION: Example"));
        Assert.Equal("Example", board.Questions.Last().Recommendation);
        Assert.Empty(QuestionForms.Parse(board, "Here is the answer."));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[null]")]
    [InlineData("[{broken}]")]
    [InlineData("{\"text\":\"Choice?\",\"kind\":\"single\",\"options\":[\"a\",\" A\"]}")]
    [InlineData("{\"text\":\"Bad?\",\"kind\":\"execute\"}")]
    public void InvalidFormIsRejected(string payload) =>
        Assert.Throws<DeliveryConflict>(() => QuestionForms.Parse(new(), "QUESTION: " + payload));

    [Theory]
    [InlineData("https://example.org:3000/")]
    [InlineData("https://localhost:8443/?key=value")]
    [InlineData("http://localhost:3000/#token")]
    [InlineData("http://user@localhost:3001/")]
    [InlineData("file:///C:/example.html")]
    [InlineData("http://localhost:80/")]
    [InlineData("http://localhost.example.org:3000/")]
    public void CannotCaptureArbitraryTargets(string url) => Assert.False(PreviewUrl.Allowed(url));

    [Fact]
    public async Task CaptureNeedsExplicitConfirmationAndOneSource()
    {
        var validator = new CaptureScreenshotValidator();
        var valid = new CaptureScreenshotCommand(Guid.NewGuid(), 1, true, Url: "http://localhost:5173/demo");
        Assert.True((await validator.ValidateAsync(valid)).IsValid);
        Assert.False((await validator.ValidateAsync(valid with { Confirm = false })).IsValid);
        var file = valid with { ItemId = Guid.NewGuid(), File = "index.html", Head = new string('a', 40) };
        Assert.False((await validator.ValidateAsync(file)).IsValid);
        Assert.True((await validator.ValidateAsync(file with { Url = null })).IsValid);
        Assert.False((await validator.ValidateAsync(file with { Url = null, File = "../private.html" })).IsValid);
    }
}
