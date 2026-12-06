using Mediator;

namespace Harness.Application.Delivery.RunNext;

public sealed class RunNextCommandHandler(IDeliveryStore store, ExecutionService execution) : ICommandHandler<RunNextCommand, bool>
{
    public async ValueTask<bool> Handle(RunNextCommand request, CancellationToken ct)
    {
        var state = await store.LoadAsync(request.ProjectId, ct);
        var board = state.Board;
        if (board.Items.FirstOrDefault(i => i.State == "Running") is { } running)
        {
            if (!request.Reconcile) return false;
            running.Block("Execution was interrupted. Reconcile with GitHub. No automatic resubmission.");
            board.Evaluate();
            await store.SaveAsync(state, ct);
            return true;
        }
        if (board.Requests.Any(r => r.ClaimedAt > DateTimeOffset.UtcNow.AddMinutes(-6))) return false;
        if (board.Items.FirstOrDefault(i => i.State == "Remote") is { } remote)
        {
            if (request.Poll) await execution.PollAsync(state, remote, ct);
            return true;
        }
        if (board.Context?.Paused != true && board.Items.FirstOrDefault(i => i.State == "Queued") is { } queued)
        {
            await execution.ExecuteAsync(state, queued, ct);
            return true;
        }
        return false;
    }
}
