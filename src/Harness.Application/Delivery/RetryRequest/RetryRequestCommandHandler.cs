using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RetryRequest;

public sealed class RetryRequestCommandHandler(IDeliveryStore store) : ICommandHandler<RetryRequestCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(RetryRequestCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        var request = state.Board.Request(r.RequestId);
        if (request.Status != "Needs attention" && !(request.Status == "Delivery" && request.MissingInventory)) throw new DeliveryConflict("Only interrupted work can be retried.");
        request.Error = null;
        request.ClaimedAt = null;
        request.Status = request.TargetId != null ? "Amending" :
            state.Board.Questions.Any(q => q.RequestId == request.Id && q.Answer == null) ? "Questions" :
            request.Batches == 0 ? "Continue" : request.MissingInventory || request.Requirements.Any(rq =>
                !state.Board.Items.Any(t => t.RequestId == request.Id && t.RequirementIds.Contains(rq.Id))) ? "Planning" : "Delivery";
        return await store.SaveAsync(state, ct);
    }
}
