using Mediator;

namespace Harness.Application.Delivery.TestAgentTool;

public sealed record TestAgentToolCommand(Guid ProjectId, string Account, string ToolId) : ICommand<string>;
