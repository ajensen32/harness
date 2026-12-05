using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DismissImprovement;

public sealed class DismissImprovementCommandHandler(IDeliveryStore store) : ICommandHandler<DismissImprovementCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(DismissImprovementCommand request, CancellationToken ct)
    {
        var state = await store.CurrentAsync(request.ProjectId, request.Version, ct);
        if (request.Index >= state.Board.Inbox.Count) throw new DeliveryConflict("Unknown suggestion.");
        state.Board.Inbox[request.Index] = state.Board.Inbox[request.Index] with { Dismissed = true };
        return await store.SaveAsync(state, ct);
    }
}
