using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RecordDecision;

public sealed class RecordDecisionValidator : AbstractValidator<RecordDecisionCommand>
{
    public RecordDecisionValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Text).NotNull().MaximumLength(2000);
        RuleFor(x => x.Text).NotEmpty().When(x => x.QuestionId == null);
        RuleFor(x => x.Selections).Must(x => x == null || x.Length <= 8);
        RuleFor(x => x).Must(x => x.QuestionId != null || (x.Selections?.Length ?? 0) == 0 && string.IsNullOrEmpty(x.Other))
            .WithMessage("Select an open question to save choices.");
        RuleFor(x => x.Other).MaximumLength(2000);
    }
}
