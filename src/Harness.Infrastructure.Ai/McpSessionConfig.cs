#pragma warning disable MCPSDK001
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Copilot;
using Harness.Application.Workspace;

namespace Harness.Infrastructure.Ai;

public static class McpSessionConfig
{
    internal static bool EnvironmentAvailable(McpDefinition definition, string path) =>
        !definition.Source.StartsWith("VS Code workspace", StringComparison.Ordinal) &&
        Path.IsPathFullyQualified(path) && !path.StartsWith(@"\\", StringComparison.Ordinal) &&
        File.Exists(path) && new FileInfo(path).Length <= 65536;

    public static void Apply(CreateSessionOptions options, IEnumerable<McpDefinition> definitions,
        Action<string>? skipped = null, bool inspectOnly = false)
    {
        var servers = new Dictionary<string, McpServerConfig>();
        foreach (var definition in definitions)
        {
            try
            {
                var config = JsonNode.Parse(definition.Json, documentOptions: new()
                    { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
                // System.Text.Json expects the polymorphic discriminator first. VS Code often writes it last.
                var transport = config["type"]?.GetValue<string>() ?? (config.ContainsKey("command") ? "stdio" : "http");
                config.Remove("type");
                config.Insert(0, "type", transport == "local" ? "stdio" : transport);
                if (config["envFile"] is { } envFile)
                {
                    var path = envFile.GetValue<string>();
                    if (!EnvironmentAvailable(definition, path)) throw new WorkspaceException("Missing local environment file.");
                    if (!inspectOnly)
                    {
                        var env = config["env"]?.AsObject() ?? new JsonObject();
                        foreach (var line in File.ReadLines(path))
                        {
                            var entry = line.Trim();
                            if (entry.Length == 0 || entry[0] == '#') continue;
                            var separator = entry.IndexOf('=');
                            if (separator < 1) throw new WorkspaceException("Invalid environment file entry.");
                            var key = entry[..separator].Trim();
                            if (!key.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
                                throw new WorkspaceException("Invalid environment file key.");
                            if (!env.ContainsKey(key)) env[key] = entry[(separator + 1)..].Trim().Trim('"', '\'');
                        }
                        config["env"] ??= env;
                    }
                    config.Remove("envFile");
                }
                if (definition.Json.Contains("${input:", StringComparison.Ordinal))
                    throw new WorkspaceException("Resolve the editor input for " + definition.Name + " in a local Copilot configuration.");
                config["deferTools"] = "never";
                servers[definition.Name] = config.Deserialize<McpServerConfig>(JsonSerializerOptions.Web)
                    ?? throw new JsonException();
            }
            catch (Exception ex) when (skipped != null && ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or InvalidOperationException or WorkspaceException or ArgumentException)
            {
                skipped(definition.Name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or InvalidOperationException or ArgumentException)
            {
                throw new WorkspaceException("Unsupported MCP configuration for " + definition.Name + ". Check local transport and authentication.");
            }
        }
        if (servers.Count > 0) options.Mcp = new() { Servers = servers };
    }
}
