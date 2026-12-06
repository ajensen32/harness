using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RecordAttention;

public sealed class RecordAttentionCommandHandler(IDeliveryStore store) : ICommandHandler<RecordAttentionCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(RecordAttentionCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        state.Board.Find(r.ItemId).RecordAttention(r.Minutes!.Value);
        return await store.SaveAsync(state, ct);
    }
}
