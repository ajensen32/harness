using Mediator;

namespace Harness.Application.Delivery.ReviewTask;

public sealed record ReviewTaskCommand(Guid ProjectId, long Version, Guid ItemId, string Action, string? Note) : ICommand<WorkspaceState>;
