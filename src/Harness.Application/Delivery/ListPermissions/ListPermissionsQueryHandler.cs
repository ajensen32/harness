using Mediator;

namespace Harness.Application.Delivery.ListPermissions;

public sealed class ListPermissionsQueryHandler(ToolApprovals approvals) : IQueryHandler<ListPermissionsQuery, ToolRequest[]>
{
    public ValueTask<ToolRequest[]> Handle(ListPermissionsQuery request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return ValueTask.FromResult(approvals.List(request.ProjectId));
    }
}
