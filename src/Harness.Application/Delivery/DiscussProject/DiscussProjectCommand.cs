using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed record DiscussProjectCommand(Guid ProjectId, long Version, string Model, string Text, bool Plan, string Account,
    ChatFile[]? Files = null, string? Effort = null, string Mode = "Ask") : ICommand<WorkspaceState>;
