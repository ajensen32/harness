using Mediator;

namespace Harness.Application.Delivery.GetToolPreferences;

public sealed class GetToolPreferencesQueryHandler(IAgentToolPreferences preferences, IAgentTools tools, IDeliveryStore store)
    : IQueryHandler<GetToolPreferencesQuery, AgentToolPreferences>
{
    public async ValueTask<AgentToolPreferences> Handle(GetToolPreferencesQuery request, CancellationToken ct)
    {
        var state = await store.LoadAsync(request.ProjectId, ct);
        if (state.Board.Context?.Account is { Length: > 0 } owner &&
            !string.Equals(owner, request.Account, StringComparison.OrdinalIgnoreCase))
            throw new Harness.Domain.Delivery.DeliveryConflict("Select the account assigned to this project.");
        var saved = await preferences.GetAsync(request.ProjectId, request.Account, ct);
        if (saved != null) return saved;
        var catalog = await tools.DiscoverAsync(state.Project.LocalPath, request.Account, ct);
        return new AgentToolPreferences(catalog.Tools.Where(t => t.Eligible && t.Id != "tool:skill" && t.Id.StartsWith("tool:")).Select(t => t.Id).ToArray(), true, Inherited: true);
    }
}
