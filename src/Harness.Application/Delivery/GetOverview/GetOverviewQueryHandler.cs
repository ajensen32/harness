using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.GetOverview;

public sealed class GetOverviewQueryHandler(IOverviewStore store) : IQueryHandler<GetOverviewQuery, IReadOnlyList<ProjectOverview>>
{
    public async ValueTask<IReadOnlyList<ProjectOverview>> Handle(GetOverviewQuery r, CancellationToken ct)
    {
        return await store.ListAsync(r.IncludeCompleted, ct);
    }
}
