using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.CreatePlan;

public sealed class CreatePlanCommandHandler(IDeliveryStore store) : ICommandHandler<CreatePlanCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(CreatePlanCommand request, CancellationToken ct)
    {
        var state = await store.CurrentAsync(request.ProjectId, request.Version, ct);
        AgentBrief.Propose(state, request.Tasks);
        return await store.SaveAsync(state, ct);
    }
}
