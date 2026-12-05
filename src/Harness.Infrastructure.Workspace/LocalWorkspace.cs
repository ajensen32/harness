using System.Text.RegularExpressions;
using Harness.Application.Workspace;

namespace Harness.Infrastructure.Workspace;

public sealed class LocalWorkspace(string[] roots, string worktreeRoot) : ILocalWorkspace
{
    private static readonly string[] Skipped = [".git", ".vs", ".idea", "node_modules", "bin", "obj", "dist", "vendor", ".codex"];
    private static readonly EnumerationOptions Options = new()
    {
        IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System
    };

    public async Task<Discovery> DiscoverAsync(string? folder, bool github, CancellationToken ct)
    {
        if (github) return await GitHubAccess.RepositoriesAsync(ct);
        var selected = string.IsNullOrWhiteSpace(folder) ? roots.Where(Directory.Exists).ToArray() : [Validate(folder)];
        var queue = new Queue<(string Path, int Depth)>(selected.Select(s => (s, 0)));
        var paths = new HashSet<string>();
        var visited = 0;
        while (queue.TryDequeue(out var entry))
        {
            ct.ThrowIfCancellationRequested();
            if (++visited > 3000 || paths.Count >= 300) break;
            if (Path.Exists(Path.Combine(entry.Path, ".git")))
            {
                paths.Add(entry.Path);
                continue;
            }
            if (entry.Depth >= 4) continue;
            foreach (var child in Directory.EnumerateDirectories(entry.Path, "*", Options))
                if (!Skipped.Contains(Path.GetFileName(child), StringComparer.OrdinalIgnoreCase))
                    queue.Enqueue((child, entry.Depth + 1));
        }
        if (folder is { Length: > 0 } && selected.Length == 1) paths.Add(selected[0]);
        var checkouts = new System.Collections.Concurrent.ConcurrentBag<Checkout>();
        await Parallel.ForEachAsync(paths, new ParallelOptions { MaxDegreeOfParallelism = 3, CancellationToken = ct },
            async (path, token) => checkouts.Add(await InspectAsync(path, token)));
        return new(checkouts.OrderBy(c => c.Name).ToArray(), selected, [], null,
            visited > 3000 || paths.Count >= 300 ? "Scan limit reached. Choose a more specific directory." : null);
    }

    private static string Validate(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\") || path.StartsWith("//") ||
            path.Contains('\0') || !Directory.Exists(path))
            throw new WorkspaceException("Choose an existing absolute local folder on the host.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    private static Task<string?> Git(string path, CancellationToken ct, params string[] args) =>
        CommandLine.RunAsync("git", ["-c", "core.fsmonitor=false", "-c", "core.hooksPath=" + Path.Combine(path, ".git", "harness-disabled-hooks"),
            "-C", path, .. args], ct, seconds: 60);

    public async Task<Checkout> InspectAsync(string path, CancellationToken ct)
    {
        path = Validate(path);
        var name = Path.GetFileName(path);
        if (!Path.Exists(Path.Combine(path, ".git"))) return new(path, name, null, null, null);
        var origin = await Git(path, ct, "config", "--local", "--get", "remote.origin.url");
        var slug = Regex.Match(origin ?? "", @"^(?:https://github\.com/|git@github\.com:|ssh://git@github\.com/)([\w.-]+/[\w.-]+?)(?:\.git)?/?$", RegexOptions.IgnoreCase);
        var revision = await Git(path, ct, "rev-parse", "--verify", "HEAD");
        var branch = await Git(path, ct, "branch", "--show-current");
        return new(path, name, slug.Success ? slug.Groups[1].Value : null, branch, revision);
    }

    public async Task<GitChange> CreateWorktreeAsync(string path, Guid id, string revision, CancellationToken ct)
    {
        var source = await InspectAsync(path, ct);
        if (source.Revision != revision || string.IsNullOrWhiteSpace(revision))
            throw new WorkspaceException("The base changed or has no commits. Refresh and approve a new plan.");
        var branch = $"harness/{id:N}";
        var destination = Path.Combine(worktreeRoot, id.ToString("N"));
        Directory.CreateDirectory(worktreeRoot);
        if (await Git(path, ct, "worktree", "add", "-b", branch, destination, revision) is null)
            throw new WorkspaceException("Git could not create the isolated worktree. Check permissions and branch state.");
        return new(destination, branch, revision);
    }

    public async Task<ReviewEvidence> InspectChangesAsync(string path, string revision, CancellationToken ct)
    {
        var status = await Git(path, ct, "status", "--short") ?? throw new WorkspaceException("Worktree unavailable.");
        var diff = await Git(path, ct, "diff", "--no-ext-diff", "--no-textconv", revision, "--")
            ?? throw new WorkspaceException("Cannot read this revision.");
        var files = await Git(path, ct, "diff", "--stat", revision, "--");
        return new(string.Join("\n", new[] { status, files }.Where(s => !string.IsNullOrWhiteSpace(s))),
            diff.Length > 24000 ? diff[..24000] + "\n[truncated]" : diff);
    }

    public Task<ReviewEvidence> InspectPullAsync(string repository, int number, CancellationToken ct) =>
        GitHubAccess.PullAsync(repository, number, ct);
}
