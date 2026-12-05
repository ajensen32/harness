using FluentValidation;

namespace Harness.Application.Delivery.RecordDecision;

public sealed class RecordDecisionValidator : AbstractValidator<RecordDecisionCommand>
{
    public RecordDecisionValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Text).NotEmpty().MaximumLength(2000);
    }
}
