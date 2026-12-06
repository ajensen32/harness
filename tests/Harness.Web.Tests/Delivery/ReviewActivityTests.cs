using Harness.Application.Agents.Improver;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Harness.Web.Tests.Delivery;

public sealed class ReviewActivityTests
{
    [Fact]
    public async Task PublishesLiveMilestonesWithoutRawOutputAndDisconnectDoesNotStopReview()
    {
        await using var database = new TestDatabase();
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Harness", database.Connection));
        using var client = host.CreateClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var activity = host.Services.GetRequiredService<ImproverActivity>();
        var id = Guid.NewGuid();
        using var registration = activity.Begin(id, timeout.Token, out var reviewToken, out var review);
        review.Record("Checking the source");
        using (var response = await client.GetAsync("/api/agents/activity", HttpCompletionOption.ResponseHeadersRead, timeout.Token))
        {
            Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
            using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(timeout.Token));
            Assert.Contains("Checking the source", await reader.ReadLineAsync(timeout.Token));
            review.Observe(new("delta", "private", DateTimeOffset.UtcNow));
            string? next;
            do { next = await reader.ReadLineAsync(timeout.Token); } while (next == "");
            Assert.Contains("\"characters\":7", next);
            Assert.DoesNotContain("private", next);
        }
        Assert.False(reviewToken.IsCancellationRequested);
    }
}
