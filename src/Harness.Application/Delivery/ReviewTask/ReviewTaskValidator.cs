using FluentValidation;

namespace Harness.Application.Delivery.ReviewTask;

public sealed class ReviewTaskValidator : AbstractValidator<ReviewTaskCommand>
{
    public ReviewTaskValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Action).NotEmpty();
        RuleFor(x => x.Note).MaximumLength(2000);
    }
}
