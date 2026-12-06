using Harness.Application.Agents.Improver;
namespace Harness.Application.Agents.DismissFinding;

public sealed class DismissFindingCommandHandler(ImproverService service) : Mediator.ICommandHandler<DismissFindingCommand, bool>
{
    public async ValueTask<bool> Handle(DismissFindingCommand r, CancellationToken ct)
    {
        await service.DismissAsync(r.ProjectId, r.FindingId, ct);
        return true;
    }
}
