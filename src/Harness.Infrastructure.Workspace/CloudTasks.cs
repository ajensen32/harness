using System.Net.Http.Json;
using System.Text.Json;
using Harness.Application.Delivery;
using Harness.Application.Workspace;
using Harness.Domain.Projects;

namespace Harness.Infrastructure.Workspace;

// Use one creation route. GitHub returns a durable task with typed PR artifacts.
public sealed class CloudTasks : ICloudTasks
{
    private static async Task<HttpClient> Open(string repo, string account, CancellationToken ct)
    {
        if (!Project.IsRepository(repo) || string.IsNullOrWhiteSpace(account))
            throw new WorkspaceException("Connect the project to a GitHub account first.");
        var client = await GitHubAccess.ConnectAsync(ct);
        try
        {
            client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2026-03-10");
            var user = await GitHubAccess.GetAsync(client, "user", ct);
            if (!string.Equals(user.GetProperty("login").GetString(), account, StringComparison.OrdinalIgnoreCase))
                throw new WorkspaceException("GitHub and project accounts differ. Switch accounts before continuing.");
            return client;
        }
        catch { client.Dispose(); throw; }
    }

    public async Task<RemoteBase> ResolveAsync(string repository, string account, CancellationToken ct)
    {
        using var client = await Open(repository, account, ct);
        var repo = await GitHubAccess.GetAsync(client, $"repos/{repository}", ct);
        var branch = repo.GetProperty("default_branch").GetString()!;
        var commit = await GitHubAccess.GetAsync(client, $"repos/{repository}/commits/{Uri.EscapeDataString(branch)}", ct);
        return new(repo.GetProperty("id").GetInt64(), branch, commit.GetProperty("sha").GetString()!);
    }

    public async Task<RemoteTask> SubmitAsync(string repository, string account, string model, string branch, string prompt, CancellationToken ct)
    {
        using var client = await Open(repository, account, ct);
        using var res = await client.PostAsJsonAsync($"agents/repos/{repository}/tasks",
            new { prompt, model, base_ref = branch, create_pull_request = true }, ct);
        if (!res.IsSuccessStatusCode) throw new WorkspaceException(
            $"GitHub returned {(int)res.StatusCode}. Check task history, cloud model availability, plan and permissions before revising.");
        return Parse(await res.Content.ReadFromJsonAsync<JsonElement>(ct));
    }

    public async Task<RemoteTask> ReadAsync(string repository, string account, string id, CancellationToken ct)
    {
        using var client = await Open(repository, account, ct);
        var document = await GitHubAccess.GetAsync(client, $"agents/repos/{repository}/tasks/{Uri.EscapeDataString(id)}", ct);
        var result = Parse(document);
        if (result.Id != id) throw new WorkspaceException("GitHub returned a different task.");
        if (result.State is not ("completed" or "idle") || result.Pull != null) return result;
        var artifacts = document.GetProperty("artifacts").EnumerateArray().ToArray();
        var pull = artifacts.FirstOrDefault(a => a.GetProperty("type").GetString() == "pull");
        if (pull.ValueKind == JsonValueKind.Undefined) return result;
        var databaseId = pull.GetProperty("data").GetProperty("id").GetInt64();
        var head = artifacts.FirstOrDefault(a => a.GetProperty("type").GetString() == "branch");
        var filter = head.ValueKind == JsonValueKind.Undefined ? "" :
            "&head=" + Uri.EscapeDataString(repository.Split('/')[0] + ":" + head.GetProperty("data").GetProperty("head_ref").GetString());
        var pulls = await GitHubAccess.GetAsync(client, $"repos/{repository}/pulls?state=all&per_page=100{filter}", ct);
        foreach (var candidate in pulls.EnumerateArray())
            if (candidate.GetProperty("id").GetInt64() == databaseId)
                return result with { Pull = candidate.GetProperty("number").GetInt32() };
        throw new WorkspaceException("Waiting for the linked pull request.");
    }

    public async Task MergeAsync(string repository, string account, int number, string head, string basis, CancellationToken ct)
    {
        using var client = await Open(repository, account, ct);
        var path = $"repos/{repository}/pulls/{number}";
        var pr = await GitHubAccess.GetAsync(client, path, ct);
        if (pr.GetProperty("head").GetProperty("sha").GetString() != head ||
            pr.GetProperty("base").GetProperty("sha").GetString() != basis || pr.GetProperty("state").GetString() != "open")
            throw new WorkspaceException("Review the changed base, head or PR state before integration.");
        if (pr.GetProperty("draft").GetBoolean())
        {
            const string query = "mutation($id:ID!){ markPullRequestReadyForReview(input:{pullRequestId:$id}){pullRequest{isDraft}} }";
            using var ready = await client.PostAsJsonAsync("graphql", new { query, variables = new { id = pr.GetProperty("node_id").GetString() } }, ct);
            if (!ready.IsSuccessStatusCode || (await ready.Content.ReadFromJsonAsync<JsonElement>(ct)).TryGetProperty("errors", out _))
                throw new WorkspaceException("GitHub could not mark the approved draft ready. Check repository rules.");
        }
        using var merge = await client.PutAsJsonAsync(path + "/merge", new { sha = head }, ct);
        if (!merge.IsSuccessStatusCode || !(await merge.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("merged").GetBoolean())
            throw new WorkspaceException("GitHub did not confirm integration. Check required reviews and branch rules before retrying.");
    }

    private static RemoteTask Parse(JsonElement task)
    {
        int? number = null;
        if (task.TryGetProperty("artifacts", out var artifacts) && artifacts.ValueKind == JsonValueKind.Array)
            foreach (var artifact in artifacts.EnumerateArray())
                if (artifact.GetProperty("type").GetString() == "pull" && artifact.TryGetProperty("data", out var data))
                {
                    if (data.TryGetProperty("number", out var n) && n.TryGetInt32(out var num)) number = num;
                }
        return new(task.GetProperty("id").GetString()!, task.GetProperty("state").GetString()!, number);
    }
}
