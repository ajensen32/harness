using Mediator;

namespace Harness.Application.Delivery.RecordDecision;

public sealed record RecordDecisionCommand(Guid ProjectId, long Version, string Text) : ICommand<WorkspaceState>;
