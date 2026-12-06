namespace Harness.Application.Delivery;

public sealed record ProjectOverview(Guid Id, string Name, string? Account, int Questions, int Improvements,
    int Accepted, int Minutes, int Recorded, int Attempts, OverviewTask[] Tasks, Guid[]? Pending = null, string[]? Interruptions = null, int Findings = 0);
public sealed record OverviewTask(Guid Id, string Title, string State, string Repository, DateTimeOffset? StartedAt, string? Model);

public sealed record BackgroundProject(Guid Id, string Name);

public interface IOverviewStore
{
    async Task<IReadOnlyList<BackgroundProject>> BackgroundAsync(CancellationToken ct) =>
        (await ListAsync(true, ct)).Select(p => new BackgroundProject(p.Id, p.Name)).ToArray();

    Task<IReadOnlyList<ProjectOverview>> ListAsync(bool completed, CancellationToken ct);
}
