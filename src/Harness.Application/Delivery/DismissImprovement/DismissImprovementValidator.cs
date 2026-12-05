using FluentValidation;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DismissImprovement;

public sealed class DismissImprovementValidator : AbstractValidator<DismissImprovementCommand>
{
    public DismissImprovementValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Index).GreaterThanOrEqualTo(0);
    }
}
