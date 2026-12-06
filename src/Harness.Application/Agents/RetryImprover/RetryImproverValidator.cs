using FluentValidation;

namespace Harness.Application.Agents.RetryImprover;

public sealed class RetryImproverValidator : AbstractValidator<RetryImproverCommand>
{
    public RetryImproverValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.RunId).NotEmpty();
    }
}
