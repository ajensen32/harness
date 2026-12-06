#pragma warning disable MCPSDK001
using Harness.Application.Delivery;
using System.Text.Json;
using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

namespace Harness.Infrastructure.Ai;

public sealed class CopilotAgentTools : IAgentTools
{
    private static CopilotClient Client() => new(new CopilotClientOptions
    {
        Mode = CopilotClientMode.CodingAgent,
        GitHub = new() { UseLoggedInUser = true },
        Runtime = RuntimeConnection.ForSpawnedStdio()
    });

    public async Task<AgentToolCatalog> DiscoverAsync(string? directory, string? account, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(35));
        try
        {
            await using var client = Client();
            await client.StartAsync(deadline.Token);
            var auth = await client.GetAuthStatusAsync(deadline.Token);
            var login = auth.IsAuthenticated ? auth.Login : null;
            if (login is null || (account != null && !string.Equals(login, account, StringComparison.OrdinalIgnoreCase)))
                return new(login, McpConfigDiscovery.Find(directory).Select(s => new AgentTool("mcp:" + s.Name,
                    s.Name, "MCP servers", s.Source, "Sign-in needed · not started", false, false, false,
                    "This server stays stopped until selected for a signed-in project." )).ToArray(),
                    "Sign in with the account selected for this project on this computer.");

            var model = (await client.ListModelsAsync(deadline.Token))
                .FirstOrDefault(m => Harness.Application.Delivery.ModelPolicy.Supported(m.Id) && m.Policy?.State.Value != "disabled");
            if (model is null) return new(login, [], "No permitted Copilot model is available.");

            // Discovery is metadata-only. Do not start configured MCP executables here.
            await using var session = await client.CreateSessionAsync(new CreateSessionOptions
            {
                Model = model.Id,
                WorkingDirectory = directory ?? Path.GetTempPath(),
                EnableConfigDiscovery = false,
                Permissions = new() { OnRequest = (_, _) => Task.FromResult(PermissionDecision.UserNotAvailable()) }
            }, deadline.Token);
            var tools = (await client.Rpc.Tools.ListAsync(model.Id, deadline.Token)).Tools;
            var results = tools.Select(tool => new AgentTool("tool:" + tool.Name, tool.Name, "Copilot",
                "Copilot runtime", "Available", true, AgentSessions.IsSafeReadTool(tool.Name), true,
                AgentSessions.IsSafeReadTool(tool.Name) ? null : "Outside the local research role. Implementation runs in GitHub." )).ToList();
            var configured = (await session.Rpc.Mcp.ListConfiguredAsync(deadline.Token)).Servers;
            foreach (var server in configured)
            {
                results.Add(new("mcp:" + server.Name, server.Name, "MCP servers", "Copilot configuration",
                    server.Enabled ? "Configured · not started" : "Disabled", false, false, false,
                    "A server definition is visible. It starts only after you enable it for this project."));
            }
            foreach (var server in McpConfigDiscovery.Find(directory))
                if (!results.Any(x => x.Id == "mcp:" + server.Name))
                    results.Add(new("mcp:" + server.Name, server.Name, "MCP servers", server.Source,
                        "Discovered · not started", false, false, false,
                        "Review this locally configured server before enabling it. Credentials stay on this computer."));
            return new(login, results.OrderBy(t => t.Group).ThenBy(t => t.Name).ToArray());
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return new(null, [], "Copilot tool discovery could not complete. Refresh after checking local sign-in.");
        }
    }

    public async Task<string> TestAsync(string toolId, string? directory, string? account, bool externalReads, bool databaseReads, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(toolId) || toolId.Length > 256)
            throw new ArgumentException("Choose a tool from the current inventory.");
        if (!toolId.StartsWith("mcp:", StringComparison.Ordinal))
        {
            var catalog = await DiscoverAsync(directory, account, ct);
            var found = catalog.Tools.FirstOrDefault(t => t.Id == toolId)
                ?? throw new InvalidOperationException(catalog.Notice ?? "That tool is not in the current account inventory.");
            return found.Status + ". Copilot reported this capability in the current local session.";
        }

        var serverName = toolId[4..];
        var definition = McpConfigDiscovery.Find(directory).FirstOrDefault(x => x.Name == serverName)
            ?? throw new InvalidOperationException("The local MCP definition is no longer available.");
        if (AgentSessions.IsDatabaseTool(serverName, "") ? !databaseReads : !externalReads)
            throw new Harness.Domain.Delivery.DeliveryConflict("Enable the corresponding database or external read permission before connecting.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await using var client = Client();
        await client.StartAsync(timeout.Token);
        var auth = await client.GetAuthStatusAsync(timeout.Token);
        if (!auth.IsAuthenticated || !string.Equals(auth.Login, account, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Sign in with the account selected for this project.");
        var model = (await client.ListModelsAsync(timeout.Token))
            .FirstOrDefault(m => Harness.Application.Delivery.ModelPolicy.Supported(m.Id) && m.Policy?.State.Value != "disabled")
            ?? throw new InvalidOperationException("No permitted Copilot model is available for the local test session.");
        var testSessionOptions = new CreateSessionOptions
        {
            Model = model.Id,
            WorkingDirectory = directory ?? Path.GetTempPath(),
            EnableConfigDiscovery = false,
            Tools = new() { AvailableTools = [] },
            Permissions = new() { OnRequest = (_, _) => Task.FromResult(PermissionDecision.UserNotAvailable()) }
        };
        McpSessionConfig.Apply(testSessionOptions, [definition]);
        await using var session = await client.CreateSessionAsync(testSessionOptions, timeout.Token);
        var server = (await session.Rpc.Mcp.ListAsync(timeout.Token)).Servers.FirstOrDefault(s => s.Name == serverName);
        if (server == null) return "Not connected. Verify the local definition and provider sign-in.";
        var entries = (await session.Rpc.Mcp.ListToolsAsync(serverName, timeout.Token)).Tools;
        var reads = entries.Where(t => t.Annotations?.ReadOnlyHint == true && t.Annotations.DestructiveHint != true)
            .Select(t => t.Name).Order().Take(200);
        return "Connected · " + entries.Count + " tools reported. Read-only tools: " + string.Join(", ", reads);
    }
}
