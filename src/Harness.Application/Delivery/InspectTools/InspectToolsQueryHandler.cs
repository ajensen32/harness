using Mediator;

namespace Harness.Application.Delivery.InspectTools;

public sealed class InspectToolsQueryHandler(IAgentTools tools, IDeliveryStore store)
    : IQueryHandler<InspectToolsQuery, AgentToolCatalog>
{
    public async ValueTask<AgentToolCatalog> Handle(InspectToolsQuery request, CancellationToken ct)
    {
        var state = await store.LoadAsync(request.ProjectId, ct);
        if (state.Board.Context?.Account is { Length: > 0 } owner &&
            !string.Equals(owner, request.Account, StringComparison.OrdinalIgnoreCase))
            throw new Harness.Domain.Delivery.DeliveryConflict("Select the account assigned to this project.");
        return await tools.DiscoverAsync(state.Project.LocalPath, request.Account, ct);
    }
}
