using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ListImproverProjects;

public sealed class ListImproverProjectsQueryHandler(ImproverService service) : IQueryHandler<ListImproverProjectsQuery, IReadOnlyList<ImproverProject>>
{
    public async ValueTask<IReadOnlyList<ImproverProject>> Handle(ListImproverProjectsQuery r, CancellationToken ct) => await service.ListProjectsAsync(ct);
}
