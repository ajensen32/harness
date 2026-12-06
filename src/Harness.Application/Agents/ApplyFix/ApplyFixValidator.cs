using FluentValidation;

namespace Harness.Application.Agents.ApplyFix;

public sealed class ApplyFixValidator : AbstractValidator<ApplyFixCommand>
{
    public ApplyFixValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.SourceProjectId).NotEmpty();
            RuleFor(x => x.Request.FindingId).NotEmpty();
            RuleFor(x => x.Request.TargetProjectId).NotEmpty();
            RuleFor(x => x.Request.Account).NotEmpty().MaximumLength(100);
        });
    }
}
