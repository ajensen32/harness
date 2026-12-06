using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.SteerChat;

public sealed record SteerChatCommand(Guid ProjectId, Guid TurnId, string Text) : ICommand<bool>;
