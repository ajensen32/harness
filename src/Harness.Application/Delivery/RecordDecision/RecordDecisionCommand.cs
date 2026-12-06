using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RecordDecision;

public sealed record RecordDecisionCommand(Guid ProjectId, long Version, string Text, Guid? QuestionId = null,
    string[]? Selections = null, string? Other = null) : ICommand<WorkspaceState>;
