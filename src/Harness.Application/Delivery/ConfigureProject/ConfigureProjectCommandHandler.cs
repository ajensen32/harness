using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ConfigureProject;

public sealed class ConfigureProjectCommandHandler(IDeliveryStore store) : ICommandHandler<ConfigureProjectCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(ConfigureProjectCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        state.Board.Configure(r.Context);
        return await store.SaveAsync(state, ct);
    }
}
