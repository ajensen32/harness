using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ConfigureProject;

public sealed record ConfigureProjectCommand(Guid ProjectId, long Version, ProjectContext Context) : ICommand<WorkspaceState>;
