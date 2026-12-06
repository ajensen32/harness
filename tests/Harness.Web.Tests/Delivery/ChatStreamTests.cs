using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Harness.Application.Delivery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Harness.Web.Tests.Delivery;

public class ChatStreamTests
{
    [Fact]
    public async Task StreamsBeforeCompletionAndOnlyAcceptsNotesForTheActiveProjectAndTurn()
    {
        await using var database = new TestDatabase();
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Harness", database.Connection)
                .ConfigureServices(s => s.AddSingleton<IAgentSessions>(new StreamingAgent())));
        using var client = host.CreateClient();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        var created = await client.PostAsJsonAsync("/api/projects", new
        {
            repository = "demo/api", goal = "Synthetic chat", repositories = new[] { "demo/web", "demo/ops" }, account = "fixture"
        }, ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var projectId = (await created.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("id").GetGuid();
        var project = await client.GetFromJsonAsync<JsonElement>("/api/delivery/" + projectId, ct);
        var links = project.GetProperty("board").GetProperty("context").GetProperty("repositories");
        Assert.Equal(2, links.GetArrayLength());
        Assert.Equal("demo/ops", links[1].GetProperty("repository").GetString());
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/delivery/chat")
        {
            Content = JsonContent.Create(new { projectId, version = 1, text = "inspect", model = "claude-haiku-4.5", account = "fixture" })
        };
        request.Headers.Accept.ParseAdd("application/x-ndjson");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        Assert.Equal("application/x-ndjson", response.Content.Headers.ContentType?.MediaType);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
        var start = JsonSerializer.Deserialize<JsonElement>((await reader.ReadLineAsync(ct))!);
        var turnId = start.GetProperty("turnId").GetGuid();
        string? line;
        do { line = await reader.ReadLineAsync(ct); } while (line != null && !line.Contains("\"delta\""));
        Assert.Contains("Partial", line);
        async Task<HttpStatusCode> Steer(Guid project, Guid turn) =>
            (await client.PostAsJsonAsync("/api/delivery/steer", new { projectId = project, turnId = turn, text = "extra" }, ct)).StatusCode;
        Assert.Equal(HttpStatusCode.Conflict, await Steer(Guid.NewGuid(), turnId));
        Assert.Equal(HttpStatusCode.Conflict, await Steer(projectId, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.OK, await Steer(projectId, turnId));
        var rest = await reader.ReadToEndAsync(ct);
        Assert.Contains("\"kind\":\"done\"", rest);
        Assert.Equal(HttpStatusCode.Conflict, await Steer(projectId, turnId));
        var saved = await client.GetStringAsync("/api/delivery/" + projectId, ct);
        Assert.Contains("extra", saved);
        Assert.Contains("view", saved);
        Assert.Contains("Final", saved);
        Assert.DoesNotContain("Partial", saved);
    }

    private sealed class StreamingAgent : IAgentSessions
    {
        public Task<RuntimeInventory> InventoryAsync(string? folder, CancellationToken ct) => throw new NotSupportedException();

        public async Task<string> RunAsync(AgentRequest request, CancellationToken ct)
        {
            var turn = Assert.IsType<ChatTurn>(request.Turn);
            var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            turn.EnableSteering((text, _) =>
            {
                Assert.Equal("extra", text);
                received.SetResult();
                return Task.CompletedTask;
            });
            turn.Report("tool", "view", "call-1");
            turn.Report("delta", "Partial");
            await received.Task.WaitAsync(ct);
            turn.Report("success", "Completed", "call-1");
            await turn.EndSteeringAsync();
            return "Final";
        }
    }
}
