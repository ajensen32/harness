using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ListRuns;

public sealed class ListRunsQueryHandler(ImproverService service) : IQueryHandler<ListRunsQuery, IReadOnlyList<ImproverRunView>>
{
    public async ValueTask<IReadOnlyList<ImproverRunView>> Handle(ListRunsQuery r, CancellationToken ct) => await service.ListRunsAsync(ct);
}
