using Mediator;

namespace Harness.Application.Delivery.RecordDecision;

public sealed class RecordDecisionCommandHandler(IDeliveryStore store) : ICommandHandler<RecordDecisionCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(RecordDecisionCommand request, CancellationToken ct)
    {
        var state = await store.CurrentAsync(request.ProjectId, request.Version, ct);
        state.Board.Decide(request.Text);
        return await store.SaveAsync(state, ct);
    }
}
