using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RetryRequest;

public sealed record RetryRequestCommand(Guid ProjectId, long Version, Guid RequestId) : ICommand<WorkspaceState>;
