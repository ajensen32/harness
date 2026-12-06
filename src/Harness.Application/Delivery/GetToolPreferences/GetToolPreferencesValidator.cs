using FluentValidation;

namespace Harness.Application.Delivery.GetToolPreferences;

public sealed class GetToolPreferencesValidator : AbstractValidator<GetToolPreferencesQuery>
{
    public GetToolPreferencesValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Account).NotEmpty().MaximumLength(128);
    }
}
