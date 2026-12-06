using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.InspectTask;

public sealed class InspectTaskCommandHandler(IDeliveryStore store, ExecutionService execution) : ICommandHandler<InspectTaskCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(InspectTaskCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        var item = state.Board.Find(r.ItemId);
        if (item.State == "Blocked" && !r.Review)
        {
            item.Reconnect();
            return await store.SaveAsync(state, ct);
        }
        await execution.InspectAsync(state, item, r.Review ? r.Model : null, ct);
        return await store.SaveAsync(state, ct);
    }
}
