using System.Text.Json;
using Harness.Application.Delivery;

namespace Harness.Infrastructure.Ai;

public sealed record McpDefinition(string Name, string Source, string Json);

/// <summary>Reads editor and Copilot MCP definitions without executing commands or exposing secrets.</summary>
internal static class McpConfigDiscovery
{
    private const long MaxFileBytes = 1024 * 1024;

    public static McpDefinition[] Find(string? directory) => Paths(directory)
        .SelectMany(Read)
        .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
        .Select(g => g.First()).OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    public static McpDefinition[] WithManaged(string? directory, ManagedServer[]? servers) =>
        Find(directory).Concat((servers ?? []).Select(s => new McpDefinition(s.Name, "Harness project",
            JsonSerializer.Serialize(new { type = "http", url = s.Url, tools = new[] { "*" } }))))
        .DistinctBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    public static McpDefinition[] Selected(string? directory, IEnumerable<string> ids, ManagedServer[]? servers = null)
    {
        var names = ids.Where(x => x.StartsWith("mcp:", StringComparison.Ordinal))
            .Select(x => x[4..]).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return names.Count == 0 ? [] : WithManaged(directory, servers).Where(x => names.Contains(x.Name)).ToArray();
    }

    private static IEnumerable<(string Path, string Source)> Paths(string? directory)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        yield return (Path.Combine(home, ".copilot", "mcp-config.json"), "Copilot user configuration");
        yield return (Path.Combine(home, ".copilot", "mcp.json"), "Copilot user configuration");
        if (!string.IsNullOrWhiteSpace(directory))
        {
            yield return (Path.Combine(directory, ".vscode", "mcp.json"), "VS Code workspace");
            yield return (Path.Combine(directory, ".vscode", "settings.json"), "VS Code workspace settings");
        }
        foreach (var root in new[] { Path.Combine(appData, "Code", "User"), Path.Combine(appData, "Code - Insiders", "User") })
        {
            yield return (Path.Combine(root, "mcp.json"), "VS Code user profile");
            yield return (Path.Combine(root, "settings.json"), "VS Code user settings");
            var profiles = Path.Combine(root, "profiles");
            if (Directory.Exists(profiles))
                foreach (var profile in Directory.EnumerateDirectories(profiles))
                {
                    yield return (Path.Combine(profile, "mcp.json"), "VS Code profile");
                    yield return (Path.Combine(profile, "settings.json"), "VS Code profile settings");
                }
        }
    }

    private static McpDefinition[] Read((string Path, string Source) file)
    {
        var result = new List<McpDefinition>();
        try
        {
            var info = new FileInfo(file.Path);
            if (!info.Exists || info.Length is <= 0 or > MaxFileBytes) return [];
            using var document = JsonDocument.Parse(File.ReadAllBytes(file.Path), new JsonDocumentOptions { MaxDepth = 32, AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return [];
            JsonElement servers = default;
            if (root.TryGetProperty("servers", out var value) && value.ValueKind == JsonValueKind.Object) servers = value;
            else if (root.TryGetProperty("mcpServers", out value) && value.ValueKind == JsonValueKind.Object) servers = value;
            else if (root.TryGetProperty("mcp", out value) && value.ValueKind == JsonValueKind.Object &&
                     value.TryGetProperty("servers", out var nested) && nested.ValueKind == JsonValueKind.Object) servers = nested;
            if (servers.ValueKind != JsonValueKind.Object) return [];
            foreach (var item in servers.EnumerateObject())
            {
                if (!ValidName(item.Name) || item.Value.ValueKind != JsonValueKind.Object || !Compatible(item.Value)) continue;
                result.Add(new McpDefinition(item.Name, file.Source, item.Value.GetRawText()));
            }
            return result.ToArray();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return [];
        }
    }

    private static bool Compatible(JsonElement server) =>
        (server.TryGetProperty("command", out var command) && command.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(command.GetString())) ||
        (server.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String && Uri.TryCreate(url.GetString(), UriKind.Absolute, out _));

    private static bool ValidName(string name) => name.Length is > 0 and <= 128 &&
        !string.IsNullOrWhiteSpace(name) && name.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' or '[' or ']' or ' ' or '/');
}
