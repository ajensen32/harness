using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RecordDecision;

public sealed class RecordDecisionCommandHandler(IDeliveryStore store) : ICommandHandler<RecordDecisionCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(RecordDecisionCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        if (r.QuestionId is Guid id) state.Board.Answer(id, r.Text, r.Selections, r.Other);
        else state.Board.Decide(r.Text);
        return await store.SaveAsync(state, ct);
    }
}
