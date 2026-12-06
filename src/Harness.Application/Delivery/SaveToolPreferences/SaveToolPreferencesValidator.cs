using FluentValidation;

namespace Harness.Application.Delivery.SaveToolPreferences;

public sealed class SaveToolPreferencesValidator : AbstractValidator<SaveToolPreferencesCommand>
{
    public SaveToolPreferencesValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Account).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Servers).Must(rows => rows == null || rows.Length <= 32 &&
            rows.All(r => r != null && r.Name is { Length: >= 1 and <= 80 } &&
                r.Name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') &&
                r.Url is { Length: < 1500 } && Uri.TryCreate(r.Url, UriKind.Absolute, out var uri) &&
                uri.Scheme == "https" && !uri.IsLoopback && uri.UserInfo + uri.Fragment + uri.Query == "") &&
            rows.Select(r => r.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == rows.Length)
            .WithMessage("Use unique names with letters, digits, hyphens or underscores and HTTPS endpoints without credentials or queries.");
        RuleFor(x => x.PreferredModel).Must(x => string.IsNullOrEmpty(x) || ModelPolicy.Supported(x));
        RuleFor(x => x.ReviewModel).Must(x => string.IsNullOrEmpty(x) || ModelPolicy.Supported(x));
        RuleFor(x => x.EnabledTools).NotNull().Must(ids => ids != null && ids.Length <= 512 &&
            ids.All(id => !string.IsNullOrWhiteSpace(id) && id.Length <= 256));
    }
}
