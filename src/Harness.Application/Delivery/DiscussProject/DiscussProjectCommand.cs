using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed record DiscussProjectCommand(Guid ProjectId, long Version, string Model, string Text, bool Plan, string Account,
    ChatFile[]? Files = null, string? Effort = null, string Mode = "Ask", string? SourceKey = null, Guid? QuestionId = null) : ICommand<WorkspaceState>
{
    [System.Text.Json.Serialization.JsonIgnore]
    public ChatTurn? Turn { get; init; }
}
