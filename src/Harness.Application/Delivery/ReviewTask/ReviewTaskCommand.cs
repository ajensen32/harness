using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ReviewTask;

public sealed record ReviewTaskCommand(Guid ProjectId, long Version, Guid ItemId, string Action, string? Note, int? Minutes = null) : ICommand<WorkspaceState>;
