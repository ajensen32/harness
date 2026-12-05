namespace Harness.Application.Workspace;

public sealed record Checkout(string Path, string Name, string? Repository, string? Branch, string? Revision);
public sealed record Discovery(IReadOnlyList<Checkout> Checkouts, IReadOnlyList<string> Roots,
    IReadOnlyList<string> Repositories, string? Account, string? Notice);
public sealed record GitChange(string Directory, string Branch, string Revision);
public sealed record ReviewEvidence(string Summary, string Diff, string? PullRequest = null, string? Head = null);

public interface ILocalWorkspace
{
    Task<Discovery> DiscoverAsync(string? folder, bool github, CancellationToken ct);
    Task<Checkout> InspectAsync(string path, CancellationToken ct);
    Task<GitChange> CreateWorktreeAsync(string path, Guid id, string revision, CancellationToken ct);
    Task<ReviewEvidence> InspectChangesAsync(string path, string revision, CancellationToken ct);
    Task<ReviewEvidence> InspectPullAsync(string repository, int number, CancellationToken ct);
}

public sealed class WorkspaceException(string message) : Exception(message);
