using FluentValidation;

namespace Harness.Application.Workspace.DiscoverRepositories;

public sealed class DiscoverRepositoriesValidator : AbstractValidator<DiscoverRepositoriesQuery>
{
    public DiscoverRepositoriesValidator()
    {
        RuleFor(x => x.Folder).MaximumLength(2048);
    }
}
