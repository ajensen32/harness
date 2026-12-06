using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Harness.Application.Delivery;
using Harness.Domain.Delivery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Harness.Web.Tests.Delivery;

public class DecisionAndScreenshotTests
{
    [Fact]
    public async Task ConfirmedAnswersAndCapturesPersistOnlyOnTheirProject()
    {
        await using var database = new TestDatabase();
        var fixture = new Session();
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Harness", database.Connection)
                .ConfigureServices(s => s.AddSingleton<IAgentSessions>(fixture).AddSingleton<IScreenshotStore>(fixture)));
        using var client = host.CreateClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        async Task<Guid> Project(string repository)
        {
            var result = await client.PostAsJsonAsync("/api/projects", new { repository, goal = "Test", account = "fixture" }, ct);
            return (await result.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("id").GetGuid();
        }
        var projectId = await Project("demo/ui");
        var other = await Project("demo/service");
        const string root = "/api/delivery/";
        async Task<JsonElement> Post(string path, object body, HttpStatusCode expected = HttpStatusCode.OK)
        {
            var result = await client.PostAsJsonAsync(root + path, body, ct);
            Assert.Equal(expected, result.StatusCode);
            return await result.Content.ReadFromJsonAsync<JsonElement>(ct);
        }
        var state = await client.GetFromJsonAsync<JsonElement>(root + projectId, ct);
        long Version() => state.GetProperty("version").GetInt64();
        JsonElement Board() => state.GetProperty("board");
        Task<JsonElement> Discuss(string mode) => Post("chat", new
        {
            projectId, version = Version(), text = "Example", mode, model = "claude-haiku-4.5", account = "fixture"
        });
        state = await Discuss("Plan");
        var questionId = Board().GetProperty("questions")[0].GetProperty("id").GetGuid();
        Assert.Equal(0, Board().GetProperty("items").GetArrayLength());
        await Post("decisions", new { projectId, version = Version(), questionId, text = "", selections = new[] { "Unknown" } }, HttpStatusCode.Conflict);
        state = await Post("decisions", new { projectId, version = Version(), questionId, text = "", selections = new[] { "Yes" } });
        Assert.Equal("Enable?\nYes", Board().GetProperty("decisions")[0].GetString());
        state = await Discuss("Ask");
        Assert.Equal(0, fixture.Captures);
        const string url = "http://localhost:3000/";
        Assert.Contains(url, Board().GetRawText());
        await Post("screenshots", new { projectId, version = Version(), url }, HttpStatusCode.BadRequest);
        Assert.Equal(0, fixture.Captures);
        state = await Post("screenshots", new { projectId, version = Version(), url, confirm = true });
        Assert.Equal(1, fixture.Captures);
        var image = Board().GetProperty("history").EnumerateArray().Last().GetProperty("screenshot").GetProperty("id").GetGuid();
        var read = await client.GetAsync($"{root}screenshots/{projectId}/{image}", ct);
        Assert.Equal("image/png", read.Content.Headers.ContentType?.MediaType);
        Assert.True(read.Headers.CacheControl?.NoStore);
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync($"{root}screenshots/{other}/{image}", ct)).StatusCode);
    }

    private sealed class Session : IAgentSessions, IScreenshotStore
    {
        public int Captures { get; private set; }
        public Task<RuntimeInventory> InventoryAsync(string? folder, CancellationToken ct) => throw new NotSupportedException();
        public Task<string> RunAsync(AgentRequest request, CancellationToken ct) => Task.FromResult(request.Structured
            ? JsonSerializer.Serialize(new { summary = """QUESTION: [{"kind":"confirm","text":"Enable?"}]""", tasks = Array.Empty<object>() })
            : "SCREENSHOT: http://localhost:3000/");
        public Task CaptureAsync(Guid project, Screenshot image, StaticPreview? preview, CancellationToken ct)
        {
            Assert.Null(preview);
            Captures++;
            return Task.CompletedTask;
        }
        public Task<byte[]> ReadAsync(Guid project, Guid image, CancellationToken ct) => Task.FromResult<byte[]>([137, 80, 78, 71]);
        public void Discard(Guid project, Guid image) => throw new NotSupportedException();
    }
}
