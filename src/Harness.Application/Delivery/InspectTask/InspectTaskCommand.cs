using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.InspectTask;

public sealed record InspectTaskCommand(Guid ProjectId, long Version, Guid ItemId, bool Review = false, string? Model = null) : ICommand<WorkspaceState>;
