using Harness.Domain.Delivery;
using Harness.Domain.Projects;

namespace Harness.Application.Delivery;

public sealed record WorkspaceState(Project Project, long Version, DeliveryBoard Board);

public interface IDeliveryStore
{
    Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct);
    Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct);
    Task<IReadOnlyList<Guid>> ActiveAsync(CancellationToken ct);
}

public static class Versions
{
    public static async Task<WorkspaceState> CurrentAsync(this IDeliveryStore store, Guid id, long version, CancellationToken ct)
    {
        var current = await store.LoadAsync(id, ct);
        if (current.Version != version) throw new DeliveryConflict("This project changed. Refresh before continuing.");
        if (current.Board.Items.Any(i => i.State == "Running"))
            throw new DeliveryConflict("A worker is active. Wait for its result before changing this project.");
        return current;
    }
}
