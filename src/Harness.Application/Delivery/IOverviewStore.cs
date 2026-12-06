namespace Harness.Application.Delivery;

public sealed record ProjectOverview(Guid Id, string Name, string? Account, int Questions, int Improvements,
    int Accepted, int Minutes, int Recorded, int Attempts, OverviewTask[] Tasks);
public sealed record OverviewTask(Guid Id, string Title, string State, string Repository, DateTimeOffset? StartedAt, string? Model);

public interface IOverviewStore
{
    Task<IReadOnlyList<ProjectOverview>> ListAsync(bool completed, CancellationToken ct);
}
