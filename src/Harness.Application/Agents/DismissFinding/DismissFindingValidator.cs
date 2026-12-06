using FluentValidation;

namespace Harness.Application.Agents.DismissFinding;

public sealed class DismissFindingValidator : AbstractValidator<DismissFindingCommand>
{
    public DismissFindingValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.FindingId).NotEmpty();
    }
}
