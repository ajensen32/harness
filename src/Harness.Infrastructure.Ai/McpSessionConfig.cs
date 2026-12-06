#pragma warning disable MCPSDK001
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Copilot;
using Harness.Application.Workspace;

namespace Harness.Infrastructure.Ai;

public static class McpSessionConfig
{
    public static void Apply(CreateSessionOptions options, IEnumerable<McpDefinition> definitions)
    {
        var servers = new Dictionary<string, McpServerConfig>();
        foreach (var definition in definitions)
        {
            try
            {
                var config = JsonNode.Parse(definition.Json, documentOptions: new()
                    { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
                if (config["type"] == null) config["type"] = config.ContainsKey("command") ? "stdio" : "http";
                if (definition.Json.Contains("${input:", StringComparison.Ordinal))
                    throw new WorkspaceException("Resolve the editor input for " + definition.Name + " in a local Copilot configuration.");
                config["deferTools"] = "never";
                servers[definition.Name] = config.Deserialize<McpServerConfig>(JsonSerializerOptions.Web)
                    ?? throw new JsonException();
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
            {
                throw new WorkspaceException("Unsupported MCP configuration for " + definition.Name + ". Check local transport and authentication.");
            }
        }
        if (servers.Count > 0) options.Mcp = new() { Servers = servers };
    }
}
