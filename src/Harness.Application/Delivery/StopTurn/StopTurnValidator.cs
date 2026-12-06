using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.StopTurn;

public sealed class StopTurnValidator : AbstractValidator<StopTurnCommand>
{
    public StopTurnValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.TurnId).NotEmpty();
    }
}
