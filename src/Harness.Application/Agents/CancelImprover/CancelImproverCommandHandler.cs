using Harness.Application.Agents.Improver;
namespace Harness.Application.Agents.CancelImprover;

public sealed class CancelImproverCommandHandler(ImproverService service) : Mediator.ICommandHandler<CancelImproverCommand, bool>
{
    public async ValueTask<bool> Handle(CancelImproverCommand r, CancellationToken ct)
    {
        await service.CancelAsync(r.ProjectId, r.RunId, ct);
        return true;
    }
}
