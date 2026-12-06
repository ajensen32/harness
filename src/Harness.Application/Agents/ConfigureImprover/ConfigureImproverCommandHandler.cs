using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ConfigureImprover;

public sealed class ConfigureImproverCommandHandler(ImproverService service) : ICommandHandler<ConfigureImproverCommand, ImproverSettings>
{
    public async ValueTask<ImproverSettings> Handle(ConfigureImproverCommand r, CancellationToken ct) =>
        await service.ConfigureAsync(r.ProjectId, r.Enabled, r.Model, ct);
}
