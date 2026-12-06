using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.SteerChat;

public sealed class SteerChatCommandHandler(ActiveTurns turns) : ICommandHandler<SteerChatCommand, bool>
{
    public async ValueTask<bool> Handle(SteerChatCommand r, CancellationToken ct)
    {
        await turns.Get(r.ProjectId, r.TurnId).AddAsync(r.Text.Trim(), ct);
        return true;
    }
}
