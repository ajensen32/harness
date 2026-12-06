using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ApproveTask;

public sealed record ApproveTaskCommand(Guid ProjectId, long Version, Guid ItemId, string Model, string Account, string Target = "copilot-cloud") : ICommand<WorkspaceState>;
