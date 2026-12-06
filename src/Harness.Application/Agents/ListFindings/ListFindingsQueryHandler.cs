using Harness.Application.Agents.Improver;
using Mediator;

namespace Harness.Application.Agents.ListFindings;

public sealed class ListFindingsQueryHandler(ImproverService service) : IQueryHandler<ListFindingsQuery, IReadOnlyList<ImproverFindingView>>
{
    public async ValueTask<IReadOnlyList<ImproverFindingView>> Handle(ListFindingsQuery r, CancellationToken ct) => await service.ListFindingsAsync(ct);
}
