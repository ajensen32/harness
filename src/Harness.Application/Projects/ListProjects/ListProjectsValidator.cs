using FluentValidation;

namespace Harness.Application.Projects.ListProjects;

public sealed class ListProjectsValidator : AbstractValidator<ListProjectsQuery>
{
    public ListProjectsValidator() => RuleFor(x => x.Search).NotNull().MaximumLength(140);
}
