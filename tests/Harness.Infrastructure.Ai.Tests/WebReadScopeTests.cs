using Harness.Infrastructure.Ai;

namespace Harness.Infrastructure.Ai.Tests;

public sealed class WebReadScopeTests
{
    [Theory]
    [InlineData("https://example.com/read?item=1", true)]
    [InlineData("https://example.com/read?item=2", false)]
    [InlineData("https://example.com/read", false)]
    [InlineData("https://example.com.evil.org/read?item=1", false)]
    public void OnlyUsesExplicitLinks(string url, bool expected) =>
        Assert.Equal(expected, WebReadScope.Allows("Check [report](https://example.com/read?item=1).", url));

    [Theory]
    [InlineData("http://example.com/a")]
    [InlineData("https://localhost/a")]
    [InlineData("https://127.0.0.1/a")]
    [InlineData("https://private.local/a")]
    [InlineData("https://example.com:8443/a")]
    [InlineData("https://token@example.com/a")]
    public void RejectsUnsafeLinksEvenWhenPresent(string url) => Assert.False(WebReadScope.Allows(url, url));
}
