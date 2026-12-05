using Mediator;

namespace Harness.Application.Delivery.GetBoard;

public sealed record GetBoardQuery(Guid ProjectId) : IQuery<WorkspaceState>;
