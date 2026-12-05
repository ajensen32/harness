using System.Text.Json;

namespace Harness.Infrastructure.Ai;

internal static class LocalExtensions
{
    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static string Codex => Environment.GetEnvironmentVariable("CODEX_HOME") ?? Path.Combine(Home, ".codex");
    private static string Copilot => Path.Combine(Home, ".copilot");

    public static string[] SkillDirectories(string? repo) =>
        new[] { Path.Combine(Home, ".agents", "skills"), Path.Combine(Copilot, "skills"),
            Path.Combine(Codex, "skills"), repo == null ? "" : Path.Combine(repo, ".agents", "skills"),
            repo == null ? "" : Path.Combine(repo, ".github", "skills") }.Where(Directory.Exists).ToArray();

    public static string[] Skills(string? repo) => SkillDirectories(repo)
        .Concat(new[] { Path.Combine(Copilot, "installed-plugins"), Path.Combine(Codex, "plugins", "cache") }
            .Where(Directory.Exists))
        .SelectMany(dir => Directory.EnumerateFiles(dir, "SKILL.md", new EnumerationOptions
        {
            IgnoreInaccessible = true, RecurseSubdirectories = true, MaxRecursionDepth = 8,
            AttributesToSkip = FileAttributes.ReparsePoint
        })).Select(path => Path.GetFileName(Path.GetDirectoryName(path))!).Distinct().Order().ToArray();

    public static string[] Plugins() => new[] { Path.Combine(Copilot, "installed-plugins"), Path.Combine(Codex, "plugins", "cache") }
        .Where(Directory.Exists).SelectMany(dir => Directory.EnumerateDirectories(dir, "*", new EnumerationOptions
        { RecurseSubdirectories = true, MaxRecursionDepth = 1, IgnoreInaccessible = true }))
        .Select(x => Path.GetFileName(x)).Distinct().Order().ToArray();

    public static async Task<string[]> ServersAsync(CancellationToken ct)
    {
        var names = new List<string>();
        try
        {
            var file = Path.Combine(Copilot, "mcp-config.json");
            if (File.Exists(file))
            {
                using var settings = JsonDocument.Parse(await File.ReadAllTextAsync(file, ct));
                if (settings.RootElement.TryGetProperty("mcpServers", out var servers))
                    names.AddRange(servers.EnumerateObject().Select(s => "Copilot · " + s.Name));
            }
        }
        catch (JsonException) { /* A broken optional config must not hide other providers. */ }
        var list = await CodexCli.RunAsync(["mcp", "list", "--json"], null, null, ct);
        if (list != null)
        {
            using var config = JsonDocument.Parse(list);
            foreach (var server in config.RootElement.EnumerateArray())
                if (server.TryGetProperty("name", out var name)) names.Add("Codex · " + name.GetString());
        }
        return names.Distinct().Order().ToArray();
    }
}
