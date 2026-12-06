using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RecordAttention;

public sealed record RecordAttentionCommand(Guid ProjectId, long Version, Guid ItemId, int? Minutes) : ICommand<WorkspaceState>;
