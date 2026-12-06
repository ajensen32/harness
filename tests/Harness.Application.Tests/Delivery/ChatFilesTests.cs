using Harness.Application.Delivery;

namespace Harness.Application.Tests.Delivery;

public sealed class ChatFilesTests
{
    [Fact]
    public void ValidatesFileContentsAndCombinedLimit()
    {
        var text = new ChatFile("sample.md", "text/plain", "c2FtcGxl");
        Assert.True(ChatFiles.Valid([text]));
        Assert.False(ChatFiles.Valid([text with { Mime = "image/png" }]));
        Assert.False(ChatFiles.Valid([text with { Data = "/w==" }]));
        Assert.False(ChatFiles.Valid([text with { Name = "../sample" }]));
        Assert.False(ChatFiles.Valid([text, text, text, text, text]));
        var image = new byte[3 * 1024 * 1024];
        image[0] = 255;
        image[1] = 216;
        image[2] = 255;
        var large = new ChatFile("test.jpg", "image/jpeg", Convert.ToBase64String(image));
        Assert.False(ChatFiles.Valid([large, large]));
    }
}
