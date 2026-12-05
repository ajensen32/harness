using Mediator;

namespace Harness.Application.Delivery.GetBoard;

public sealed class GetBoardQueryHandler(IDeliveryStore store) : IQueryHandler<GetBoardQuery, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(GetBoardQuery request, CancellationToken ct)
    {
        return await store.LoadAsync(request.ProjectId, ct);
    }
}
