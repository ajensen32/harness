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
                "Copilot runtime", "Available", true, AgentSessions.IsSafeReadTool(tool.Name) || tool.Name == "skill", true,
                AgentSessions.IsSafeReadTool(tool.Name) || tool.Name == "skill" ? null :
                    tool.Name is "create" or "edit" ? "File changes run in the cloud." :
                    tool.Name.Contains("powershell") ? "The research session does not own a local terminal." :
                    "Worker sessions are managed by the workflow.", tool.Description, JsonSerializer.Serialize(tool.Parameters))).ToList();
            var configured = (await session.Rpc.Mcp.ListConfiguredAsync(deadline.Token)).Servers;
            foreach (var server in configured)
            {
                results.Add(new("mcp:" + server.Name, server.Name, "MCP servers", "Copilot configuration",
                    server.Enabled ? "Configured · not started" : "Disabled", false, false, false,
                    "A server definition is visible. It starts only after you enable it for this project."));
            }
            foreach (var server in McpConfigDiscovery.Find(directory))
            {
                results.RemoveAll(x => x.Id.Equals("mcp:" + server.Name, StringComparison.OrdinalIgnoreCase));
                results.Add(Describe(server));
            }
            return new(login, results.OrderBy(t => t.Group).ThenBy(t => t.Name).ToArray());
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return new(null, [], "Copilot tool discovery could not complete. Refresh after checking local sign-in.");
        }
    }

    private static AgentTool Describe(McpDefinition server)
    {
        string? reason = null;
        var options = new CreateSessionOptions();
        McpSessionConfig.Apply(options, [server], _ => reason = "Unsupported definition. Check transport and editor inputs at the source.", inspectOnly: true);
        using var doc = JsonDocument.Parse(server.Json, new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        if (doc.RootElement.TryGetProperty("envFile", out var file) && file.ValueKind == JsonValueKind.String &&
            !McpSessionConfig.EnvironmentAvailable(server, file.GetString()!))
            reason = "Missing or unsupported environment file. Check the path in your user profile on this machine.";
        var local = doc.RootElement.TryGetProperty("command", out var command);
        var endpoint = local && command.ValueKind == JsonValueKind.String ? Path.GetFileName(command.GetString()) :
            doc.RootElement.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String &&
            Uri.TryCreate(url.GetString(), UriKind.Absolute, out var uri) ? uri.Host : null;
        return new("mcp:" + server.Name, server.Name, "MCP servers", server.Source,
            reason == null ? "Not checked" : "Configuration error", false, false, false, reason,
            Endpoint: endpoint, Transport: local ? "Local command" : "Remote");
    }

    public async Task<ConnectionCheck> TestAsync(string toolId, string? directory, string? account, bool externalReads,
        bool databaseReads, CancellationToken ct, ManagedServer[]? servers = null, bool login = false)
    {
        if (string.IsNullOrWhiteSpace(toolId) || toolId.Length > 256)
            throw new ArgumentException("Choose a tool from the current inventory.");
        if (!toolId.StartsWith("mcp:", StringComparison.Ordinal))
        {
            var catalog = await DiscoverAsync(directory, account, ct);
            var found = catalog.Tools.FirstOrDefault(t => t.Id == toolId)
                ?? throw new InvalidOperationException(catalog.Notice ?? "That tool is not in the current account inventory.");
            return new(found.Status, "Copilot", [], "Reported by the runtime. No tool was executed.");
        }

        var serverName = toolId[4..];
        var definition = McpConfigDiscovery.WithManaged(directory, servers).FirstOrDefault(x => x.Name == serverName)
            ?? throw new InvalidOperationException("The local MCP definition is no longer available.");
        if (AgentSessions.IsDatabaseTool(serverName, "") ? !databaseReads : !externalReads)
            throw new Harness.Domain.Delivery.DeliveryConflict("Enable the corresponding database or external read permission before connecting.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(login ? 120 : 30));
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
        var mcp = session.Rpc.Mcp;
        async Task<McpServer?> Current() =>
            (await mcp.ListAsync(timeout.Token)).Servers.FirstOrDefault(s => s.Name == serverName);
        var server = await Current();
        var authentication = "Not reported";
        if (Describe(definition).Transport == "Remote")
        {
            if (login)
            {
                var flow = await mcp.Oauth.LoginAsync(serverName, forceReauth: true, cancellationToken: timeout.Token);
                if (flow.AuthorizationUrl is { Length: > 0 } target)
                {
                    if (!Uri.TryCreate(target, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo.Length != 0)
                        return new("Sign-in blocked", "Invalid authorization URL", []);
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                    for (int i = 0; i < 50; i++)
                    {
                        await Task.Delay(1800, timeout.Token);
                        server = await Current();
                        if (server?.Status == McpServerStatus.Connected) break;
                    }
                }
            }
            try
            {
                authentication = await mcp.Oauth.ProbeAsync(serverName, cancellationToken: timeout.Token) switch
                {
                    McpOauthProbeResultAuthenticated => "Signed in",
                    McpOauthProbeResultNeedsAuth => "Sign-in required",
                    McpOauthProbeResultNoAuthRequired => "No OAuth required",
                    _ => "Not confirmed"
                };
            }
            catch (Exception) when (!timeout.IsCancellationRequested) { authentication = "Not confirmed"; }
        }
        for (int i = 0; i < 12 && (server == null || server.Status == McpServerStatus.Pending); i++)
        {
            await Task.Delay(300, timeout.Token);
            server = await Current();
        }
        if (server?.Status == McpServerStatus.NeedsAuth || authentication == "Sign-in required")
            return new("Sign-in required", "Sign-in required", []);
        if (server?.Status != McpServerStatus.Connected)
            return new(server?.Status == McpServerStatus.Pending ? "Timed out" : "Unavailable", authentication, []);
        var entries = (await mcp.ListToolsAsync(serverName, timeout.Token)).Tools;
        return new("Test passed", authentication, entries.OrderBy(t => t.Name).Take(200)
            .Select(t => new CheckedTool(t.Name, t.Description, t.Annotations?.ReadOnlyHint == true &&
                t.Annotations.DestructiveHint != true)).ToArray(), "Test session closed");
    }
}
