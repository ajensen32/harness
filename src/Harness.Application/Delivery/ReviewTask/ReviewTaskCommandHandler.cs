using Mediator;

namespace Harness.Application.Delivery.ReviewTask;

public sealed class ReviewTaskCommandHandler(IDeliveryStore store) : ICommandHandler<ReviewTaskCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(ReviewTaskCommand request, CancellationToken ct)
    {
        var state = await store.CurrentAsync(request.ProjectId, request.Version, ct);
        state.Board.Review(request.ItemId, request.Action, request.Note);
        return await store.SaveAsync(state, ct);
    }
}
