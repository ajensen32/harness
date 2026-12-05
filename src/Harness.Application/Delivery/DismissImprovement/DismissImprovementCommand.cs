using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DismissImprovement;

public sealed record DismissImprovementCommand(Guid ProjectId, long Version, int Index) : ICommand<WorkspaceState>;
