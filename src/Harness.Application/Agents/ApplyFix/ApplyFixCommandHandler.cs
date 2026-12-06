using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ApplyFix;

public sealed class ApplyFixCommandHandler(ImproverService service) : ICommandHandler<ApplyFixCommand, ApplyFixResult>
{
    public async ValueTask<ApplyFixResult> Handle(ApplyFixCommand r, CancellationToken ct)
    {
        var result = await service.ApplyFixAsync(r.Request, ct);
        return new(result.RequestId, result.State.Project.Id);
    }
}
