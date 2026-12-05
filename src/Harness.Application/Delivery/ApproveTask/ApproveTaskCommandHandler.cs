using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ApproveTask;

public sealed class ApproveTaskCommandHandler(IDeliveryStore store, ILocalWorkspace local) : ICommandHandler<ApproveTaskCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(ApproveTaskCommand request, CancellationToken ct)
    {
        var state = await store.CurrentAsync(request.ProjectId, request.Version, ct);
        var cloud = request.Target.EndsWith("-cloud", StringComparison.Ordinal);
        if (state.Project.LocalOnly && cloud) throw new DeliveryConflict("Local-only projects cannot be sent to cloud workers.");
        var checkout = state.Project.LocalPath is string path ? await local.InspectAsync(path, ct) : null;
        if (checkout != null && cloud && !string.Equals(checkout.Repository, state.Project.Repository, StringComparison.OrdinalIgnoreCase))
            throw new DeliveryConflict("The origin changed. Verify the repository before dispatch.");
        state.Board.Approve(request.ItemId, request.Target, checkout?.Revision, checkout?.Branch, request.Environment);
        return await store.SaveAsync(state, ct);
    }
}
