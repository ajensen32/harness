using System.Net.Http.Headers;
using System.Text.Json;
using Harness.Application.Workspace;
using Harness.Domain.Projects;

namespace Harness.Infrastructure.Workspace;

internal static class GitHubAccess
{
    // Keep credentials in memory for a single API operation. Never follow token-bearing redirects.
    internal static async Task<HttpClient> ConnectAsync(CancellationToken ct)
    {
        var token = await CommandLine.RunAsync("gh", ["auth", "token", "--hostname", "github.com"], ct);
        if (string.IsNullOrWhiteSpace(token))
        {
            var result = await CommandLine.RunAsync("git", ["credential", "fill"], ct,
                "protocol=https\nhost=github.com\n\n");
            token = result?.Split('\n').FirstOrDefault(l => l.StartsWith("password=", StringComparison.Ordinal))?[9..].Trim();
        }
        if (string.IsNullOrEmpty(token))
            throw new WorkspaceException("Sign in to GitHub CLI or Git Credential Manager on this machine.");
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = new Uri("https://api.github.com/"), Timeout = TimeSpan.FromSeconds(25)
        };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Harness-Local/1.0");
        return client;
    }

    internal static async Task<JsonElement> GetAsync(HttpClient client, string path, CancellationToken ct)
    {
        using var response = await client.GetAsync(path, ct);
        if (!response.IsSuccessStatusCode)
            throw new WorkspaceException($"GitHub returned {(int)response.StatusCode}. Check sign-in and organization access.");
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
        return doc.RootElement.Clone();
    }

    internal static async Task<Discovery> RepositoriesAsync(CancellationToken ct)
    {
        using var client = await ConnectAsync(ct);
        var login = (await GetAsync(client, "user", ct)).GetProperty("login").GetString();
        List<string> names = [];
        for (int page = 1; ; page++)
        {
            var rows = await GetAsync(client, $"user/repos?sort=updated&per_page=100&page={page}", ct);
            names.AddRange(rows.EnumerateArray().Select(x => x.GetProperty("full_name").GetString()!));
            if (rows.GetArrayLength() < 100) break;
        }
        return new([], [], names, login, null);
    }

    internal static async Task<ReviewEvidence> PullAsync(string repo, int number, CancellationToken ct, string? account = null)
    {
        if (!Project.IsRepository(repo) || number <= 0) throw new WorkspaceException("Invalid pull request.");
        using var client = await ConnectAsync(ct);
        if (account != null && !string.Equals((await GetAsync(client, "user", ct)).GetProperty("login").GetString(), account, StringComparison.OrdinalIgnoreCase))
            throw new WorkspaceException("GitHub account changed.");
        var path = $"repos/{repo}/pulls/{number}";
        var pr = await GetAsync(client, path, ct);
        var rev = pr.GetProperty("head").GetProperty("sha").GetString();
        var state = pr.GetProperty("merged").GetBoolean() ? "merged" : pr.GetProperty("state").GetString();
        var checks = await GetAsync(client, $"repos/{repo}/commits/{rev}/check-runs?per_page=100", ct);
        var passing = checks.GetProperty("total_count").GetInt32() is > 0 and <= 100 &&
            checks.GetProperty("check_runs").EnumerateArray().All(x => x.GetProperty("conclusion").GetString() == "success");
        var runs = checks.GetProperty("check_runs").EnumerateArray()
            .Select(x => $"{x.GetProperty("name")}: {x.GetProperty("conclusion").GetString() ?? "pending"}");
        var files = await GetAsync(client, path + "/files?per_page=100", ct);
        // The files endpoint follows the PR. Discard evidence if its head or base moved between reads.
        var current = await GetAsync(client, path, ct);
        if (current.GetProperty("head").GetProperty("sha").GetString() != rev ||
            current.GetProperty("base").GetProperty("sha").GetString() != pr.GetProperty("base").GetProperty("sha").GetString() ||
            current.GetProperty("state").GetString() != pr.GetProperty("state").GetString())
            throw new WorkspaceException("The pull request changed while reading evidence. Refresh and review the new revision.");
        var diff = string.Join("\n", files.EnumerateArray().Select(f =>
            $"{f.GetProperty("filename")}\n{(f.TryGetProperty("patch", out var patch) ? patch.GetString() : "[patch unavailable]")}"));
        var summary = $"PR #{number} · {state} · {pr.GetProperty("changed_files")} files · " +
            string.Join(", ", runs.DefaultIfEmpty("No check runs reported"));
        var paths = files.EnumerateArray().SelectMany(f => f.TryGetProperty("previous_filename", out var old)
            ? new[] { old.GetString()!, f.GetProperty("filename").GetString()! } : new[] { f.GetProperty("filename").GetString()! }).ToArray();
        var complete = files.GetArrayLength() == pr.GetProperty("changed_files").GetInt32() && diff.Length <= 24000
            && files.EnumerateArray().All(f => f.TryGetProperty("patch", out _));
        return new(summary, diff.Length > 24000 ? diff[..24000] + "\n[truncated]" : diff,
            $"https://github.com/{repo}/pull/{number}", rev, paths, passing && complete && state != "closed", state == "merged",
            pr.GetProperty("base").GetProperty("sha").GetString());
    }
}
