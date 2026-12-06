using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.StopTurn;

public sealed class StopTurnCommandHandler(ActiveTurns turns) : ICommandHandler<StopTurnCommand, bool>
{
    public async ValueTask<bool> Handle(StopTurnCommand r, CancellationToken ct)
    {
        await turns.Get(r.ProjectId, r.TurnId).StopAsync();
        return true;
    }
}
