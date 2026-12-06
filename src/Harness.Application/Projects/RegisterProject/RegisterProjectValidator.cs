using FluentValidation;
using Harness.Domain.Projects;

namespace Harness.Application.Projects.RegisterProject;

public sealed class RegisterProjectValidator : AbstractValidator<RegisterProjectCommand>
{
    public RegisterProjectValidator()
    {
        RuleFor(x => x.LocalPath).MaximumLength(2048);
        RuleFor(x => x.Name).MaximumLength(100);
        RuleFor(x => x.Repository).Must(Project.IsRepository).When(x => string.IsNullOrWhiteSpace(x.LocalPath) && !(string.IsNullOrWhiteSpace(x.Repository) && !string.IsNullOrWhiteSpace(x.Name))).WithMessage("Enter a GitHub repository as owner/name.");
        RuleFor(x => x.Goal).NotEmpty().MaximumLength(Project.GoalLimit);
    }
}
