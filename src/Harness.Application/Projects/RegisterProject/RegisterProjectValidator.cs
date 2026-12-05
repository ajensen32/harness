using FluentValidation;
using Harness.Domain.Projects;

namespace Harness.Application.Projects.RegisterProject;

public sealed class RegisterProjectValidator : AbstractValidator<RegisterProjectCommand>
{
    public RegisterProjectValidator()
    {
        RuleFor(x => x.Repository).Must(Project.IsRepository).WithMessage("Enter a GitHub repository as owner/name.");
        RuleFor(x => x.Goal).NotEmpty().MaximumLength(Project.GoalLimit);
    }
}
