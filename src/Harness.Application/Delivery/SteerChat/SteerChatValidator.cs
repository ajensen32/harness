using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.SteerChat;

public sealed class SteerChatValidator : AbstractValidator<SteerChatCommand>
{
    public SteerChatValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.TurnId).NotEmpty();
        RuleFor(x => x.Text).NotEmpty().MaximumLength(12000);
    }
}
