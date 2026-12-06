using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ConfigureProject;

public sealed class ConfigureProjectValidator : AbstractValidator<ConfigureProjectCommand>
{
    public ConfigureProjectValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Context).NotNull();
    }
}
