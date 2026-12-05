using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.CreatePlan;

public sealed record CreatePlanCommand(Guid ProjectId, long Version, Proposal[] Tasks) : ICommand<WorkspaceState>;
