using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.QueueIntegration;

public sealed class QueueIntegrationCommandHandler(IDeliveryStore store) : ICommandHandler<QueueIntegrationCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(QueueIntegrationCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        var board = state.Board;
        var item = board.Find(r.ItemId);
        if (item.Head != r.Head || !board.CanMerge(item))
            throw new DeliveryConflict("Integration needs merge authority, independent review and the exact accepted commit.");
        var request = board.Request(item.RequestId!.Value);
        if (request.Status != "Completed") throw new DeliveryConflict("Integration is already pending or blocked.");
        request.CompletedAt = null;
        request.Status = "Delivery";
        board.Track(request, "Integration", $"Requested integration of {item.Repository} #{item.PullNumber} · {item.Head}");
        return await store.SaveAsync(state, ct);
    }
}
