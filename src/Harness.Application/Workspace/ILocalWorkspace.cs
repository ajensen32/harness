namespace Harness.Application.Workspace;

public sealed record Checkout(string Path, string Name, string? Repository, string? Branch, string? Revision);
public sealed record Discovery(IReadOnlyList<Checkout> Checkouts, IReadOnlyList<string> Roots,
    IReadOnlyList<string> Repositories, string? Account, string? Notice);
public sealed record ReviewEvidence(string Summary, string Diff, string? PullRequest = null, string? Head = null,
    string[]? Files = null, bool Passed = false, bool Merged = false, string? Base = null);

public interface ILocalWorkspace
{
    Task<Discovery> DiscoverAsync(string? folder, bool github, CancellationToken ct);
    Task<Checkout> InspectAsync(string path, CancellationToken ct);
    Task<ReviewEvidence> InspectPullAsync(string repository, int number, CancellationToken ct, string? account = null);
}

public sealed class WorkspaceException(string message) : Exception(message);
