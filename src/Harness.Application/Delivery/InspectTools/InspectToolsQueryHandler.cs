using Mediator;

namespace Harness.Application.Delivery.InspectTools;

public sealed class InspectToolsQueryHandler(IAgentTools tools, IDeliveryStore store, IAgentToolPreferences preferences)
    : IQueryHandler<InspectToolsQuery, AgentToolCatalog>
{
    public async ValueTask<AgentToolCatalog> Handle(InspectToolsQuery request, CancellationToken ct)
    {
        var state = await store.LoadAsync(request.ProjectId, ct);
        if (state.Board.Context?.Account is { Length: > 0 } owner &&
            !string.Equals(owner, request.Account, StringComparison.OrdinalIgnoreCase))
            throw new Harness.Domain.Delivery.DeliveryConflict("Select the account assigned to this project.");
        var result = await tools.DiscoverAsync(state.Project.LocalPath, request.Account, ct);
        var prefs = await preferences.GetAsync(request.ProjectId, request.Account, ct);
        var managed = (prefs?.Servers ?? []).Where(s => !result.Tools.Any(t => t.Id.Equals("mcp:" + s.Name, StringComparison.OrdinalIgnoreCase)))
            .Select(s => new AgentTool("mcp:" + s.Name, s.Name, "MCP servers", "Harness project", "Not checked",
                false, false, false, Endpoint: new Uri(s.Url).Host, Transport: "Remote"));
        var usage = state.Board.History.SelectMany(e => e.Steps ?? []).Where(s => s.Kind is "tool" or "skill")
            .GroupBy(s => s.Kind + ":" + s.Text).ToDictionary(g => g.Key, g => g.Max(s => s.At));
        return result with { Usage = usage, Tools = [.. result.Tools, .. managed] };
    }
}
