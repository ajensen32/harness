using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.AmendPlan;

public sealed class AmendPlanCommandHandler(IDeliveryStore store) : ICommandHandler<AmendPlanCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(AmendPlanCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        AI.Primary.PrimaryAgent.QueueAmendment(state.Board, state.Board.Find(r.ItemId), r.Note);
        return await store.SaveAsync(state, ct);
    }
}
