using Harness.Application.Agents.Improver;
namespace Harness.Application.Agents.RetryImprover;

public sealed class RetryImproverCommandHandler(ImproverService service) : Mediator.ICommandHandler<RetryImproverCommand, Guid>
{
    public async ValueTask<Guid> Handle(RetryImproverCommand r, CancellationToken ct) => await service.RetryAsync(r.ProjectId, r.RunId, ct);
}
