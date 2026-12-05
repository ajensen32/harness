using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RunNext;

public sealed class RunNextCommandHandler(IDeliveryStore store, ExecutionService execution) : ICommandHandler<RunNextCommand, bool>
{
    public async ValueTask<bool> Handle(RunNextCommand request, CancellationToken ct)
    {
        var state = await store.LoadAsync(request.ProjectId, ct);
        var board = state.Board;
        var running = board.Items.FirstOrDefault(i => i.State == "Running");
        if (running != null)
        {
            if (!request.Reconcile) return false;
            running.Block("Execution was interrupted. Inspect any worktree or remote ID before revising. No automatic resubmission.");
            board.Evaluate();
            await store.SaveAsync(state, ct);
            return true;
        }
        var queued = board.Items.FirstOrDefault(i => i.State == "Queued");
        if (queued != null)
        {
            await execution.ExecuteAsync(state, queued, ct);
            return true;
        }
        if (request.Poll && board.Items.FirstOrDefault(i => i.State == "Remote") is WorkItem remote)
            await execution.PollAsync(state, remote, ct);
        return false;
    }
}
