using Mediator;

namespace Harness.Application.Runtime.CheckRuntime;

public sealed class CheckRuntimeQueryHandler(IRuntimeProbe probe) : IQueryHandler<CheckRuntimeQuery, bool>
{
    public async ValueTask<bool> Handle(CheckRuntimeQuery query, CancellationToken cancellationToken) =>
        await probe.PingAsync(cancellationToken);
}
