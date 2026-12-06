using FluentValidation;

namespace Harness.Application.Delivery.InspectTools;

public sealed class InspectToolsValidator : AbstractValidator<InspectToolsQuery>
{
    public InspectToolsValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Account).NotEmpty().MaximumLength(128);
    }
}
