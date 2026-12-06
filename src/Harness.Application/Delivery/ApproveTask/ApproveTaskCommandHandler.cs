using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ApproveTask;

public sealed class ApproveTaskCommandHandler(IDeliveryStore store, ICloudTasks cloud) : ICommandHandler<ApproveTaskCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(ApproveTaskCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        AgentBrief.CheckIdentity(state.Board, r.Account);
        var item = state.Board.Find(r.ItemId);
        var repo = AgentBrief.Repository(state, item);
        if (state.Project.LocalOnly && repo == state.Project.Repository) throw new DeliveryConflict("Select a linked GitHub repository.");
        var remote = await cloud.ResolveAsync(repo, r.Account, ct);
        if (state.Board.Context?.Account is not { Length: > 0 })
            state.Board.Configure((state.Board.Context ?? new(state.Project.Name.Length > 0 ? state.Project.Name : state.Project.Repository, "", "", [])) with { Account = r.Account });
        state.Board.Approve(item.Id, r.Model, r.Account, remote.RepositoryId, remote.Sha, remote.Branch);
        return await store.SaveAsync(state, ct);
    }
}
