using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ReviewTask;

public sealed class ReviewTaskCommandHandler(IDeliveryStore store, ExecutionService execution) : ICommandHandler<ReviewTaskCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(ReviewTaskCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        var item = state.Board.Find(r.ItemId);
        if (r.Action == "accept")
        {
            var head = item.Head;
            await execution.InspectAsync(state, item, null, ct);
            if (head != item.Head) throw new DeliveryConflict("The PR changed. Refresh and review the new head.");
        }
        state.Board.Review(r.ItemId, r.Action, r.Note, r.Minutes);
        return await store.SaveAsync(state, ct);
    }
}
