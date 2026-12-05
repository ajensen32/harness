#pragma warning disable MCPSDK001
using Harness.Application.Delivery;
using Harness.Application.Workspace;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Copilot;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Harness.Infrastructure.Ai;

// One loopback request for a bounded SDK turn. The app supplies the approved context explicitly.
internal static class SubscriptionBridge
{
    public static async Task<AgentResult> RunAsync(AgentRequest request, CancellationToken ct)
    {
        var home = Directory.CreateTempSubdirectory("harness-sdk-");
        try { return await SendAsync(request, home.FullName, ct); }
        finally
        {
            try { home.Delete(true); }
            catch (IOException) { /* A runtime may still be releasing its session files. */ }
        }
    }

    private static async Task<AgentResult> SendAsync(AgentRequest request, string home, CancellationToken ct)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(System.Net.IPAddress.Loopback, 0));
        await using var app = builder.Build();
        var key = Guid.NewGuid().ToString("N");
        var calls = 0;
        app.MapPost("/v1/responses", async (HttpContext context) =>
        {
            if (context.Request.Headers.Authorization != $"Bearer {key}") return Results.Unauthorized();
            using var doc = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: ct);
            var last = doc.RootElement.GetProperty("input").EnumerateArray().Last();
            var text = last.GetProperty("content")[0].GetProperty("text").GetString()!;
            if (!text.EndsWith(request.Prompt, StringComparison.Ordinal) || Interlocked.Increment(ref calls) != 1)
                return Results.BadRequest();
            var answer = await CodexCli.RunAsync(["exec", "--ephemeral", "--skip-git-repo-check",
                "--sandbox", request.Write ? "workspace-write" : "read-only", "-"], request.Prompt, request.Directory, ct);
            if (string.IsNullOrWhiteSpace(answer)) return Results.BadRequest();
            return Results.Json(new
            {
                id = "resp_" + key[..8], @object = "response", model = "codex-local", status = "completed",
                output = new[] { new { type = "message", id = "msg_" + key[..8], status = "completed", role = "assistant",
                    content = new[] { new { type = "output_text", text = answer, annotations = Array.Empty<string>() } } } }
            });
        });
        await app.StartAsync(ct);
        await using var client = new CopilotClient(new CopilotClientOptions
        {
            Mode = CopilotClientMode.Empty, GitHub = new() { UseLoggedInUser = false },
            Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: home)
        });
        await client.StartAsync(ct);
        await using var session = await client.CreateSessionAsync(new CreateSessionOptions
        {
            Model = "codex-local", Tools = new() { AvailableTools = [] },
            GitHub = new() { Capi = new() { Enabled = false }, TelemetryEnabled = false },
            Inference = new() { DefaultProvider = "local", Providers = [new NamedProviderConfig
            {
                Name = "local", Type = "openai", WireApi = "responses", ApiKey = key, BaseUrl = app.Urls.Single() + "/v1"
            }] }
        }, ct);
        var reply = await session.SendAndWaitAsync(request.Prompt, TimeSpan.FromMinutes(25), ct);
        return new(reply?.Data.Content ?? throw new WorkspaceException("No answer returned from the signed-in CLI."));
    }
}
