using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.StopTurn;

public sealed record StopTurnCommand(Guid ProjectId, Guid TurnId) : ICommand<bool>;
