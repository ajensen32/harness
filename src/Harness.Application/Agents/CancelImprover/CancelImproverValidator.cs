using FluentValidation;

namespace Harness.Application.Agents.CancelImprover;

public sealed class CancelImproverValidator : AbstractValidator<CancelImproverCommand>
{
    public CancelImproverValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.RunId).NotEmpty();
    }
}
