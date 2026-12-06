using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ClarifyQuestion;

public sealed record ClarifyQuestionCommand(Guid ProjectId, long Version, Guid QuestionId, string Action, string? Note = null) : ICommand<WorkspaceState>;
