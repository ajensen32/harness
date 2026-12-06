using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.QueueIntegration;

public sealed record QueueIntegrationCommand(Guid ProjectId, long Version, Guid ItemId, string Head) : ICommand<WorkspaceState>;
