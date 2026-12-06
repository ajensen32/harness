using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.AmendPlan;

public sealed record AmendPlanCommand(Guid ProjectId, long Version, Guid ItemId, string Note) : ICommand<WorkspaceState>;
