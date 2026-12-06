using FluentValidation;

namespace Harness.Application.Delivery.SaveToolPreferences;

public sealed class SaveToolPreferencesValidator : AbstractValidator<SaveToolPreferencesCommand>
{
    public SaveToolPreferencesValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Account).NotEmpty().MaximumLength(128);
        RuleFor(x => x.EnabledTools).NotNull().Must(ids => ids != null && ids.Length <= 512 &&
            ids.All(id => !string.IsNullOrWhiteSpace(id) && id.Length <= 256));
    }
}
