using Mediator;

namespace Harness.Application.Delivery.ListPermissions;

public sealed record ListPermissionsQuery(Guid ProjectId) : IQuery<ToolRequest[]>;
