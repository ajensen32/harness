using Mediator;

namespace Harness.Application.Delivery.TestAgentTool;

public sealed class TestAgentToolCommandHandler(IAgentTools tools, IDeliveryStore store, IAgentToolPreferences preferences)
    : ICommandHandler<TestAgentToolCommand, ConnectionCheck>
{
    public async ValueTask<ConnectionCheck> Handle(TestAgentToolCommand request, CancellationToken ct)
    {
        var state = await store.LoadAsync(request.ProjectId, ct);
        if (state.Board.Context?.Account is { Length: > 0 } owner &&
            !string.Equals(owner, request.Account, StringComparison.OrdinalIgnoreCase))
            throw new Harness.Domain.Delivery.DeliveryConflict("Select the account assigned to this project.");
        var selected = await preferences.GetAsync(request.ProjectId, request.Account, ct);
        if (request.ToolId.StartsWith("mcp:", StringComparison.Ordinal))
        {
            if (selected?.EnabledTools.Contains(request.ToolId) != true)
                throw new Harness.Domain.Delivery.DeliveryConflict("Enable this server before connecting.");
        }
        var policy = state.Board.Context?.Policy ?? new();
        try
        {
            return await tools.TestAsync(request.ToolId, state.Project.LocalPath, request.Account,
                policy.ExternalReads, policy.Allows("databaseRead"), ct, selected?.Servers, request.Login);
        }
        catch (Harness.Domain.Delivery.DeliveryConflict) { throw; }
        catch (Harness.Application.Workspace.WorkspaceException) { throw; }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            throw new Harness.Domain.Delivery.DeliveryConflict("Unable to list tools. Check transport, provider sign-in and local configuration.");
        }
    }
}
