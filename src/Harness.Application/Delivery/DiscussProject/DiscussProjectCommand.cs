using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed record DiscussProjectCommand(Guid ProjectId, long Version, string Provider, string Text, bool Plan) : ICommand<WorkspaceState>;
