using Harness.Application.Agents.Improver;
namespace Harness.Application.Agents.QueueImprover;

public sealed class QueueImproverCommandHandler(ImproverService service) : Mediator.ICommandHandler<QueueImproverCommand, Guid>
{
    public async ValueTask<Guid> Handle(QueueImproverCommand r, CancellationToken ct) =>
        await service.QueueManualAsync(r.ProjectId, r.RequestId, ct);
}
