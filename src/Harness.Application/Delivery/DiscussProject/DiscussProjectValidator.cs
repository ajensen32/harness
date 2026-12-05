using FluentValidation;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed class DiscussProjectValidator : AbstractValidator<DiscussProjectCommand>
{
    public DiscussProjectValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Provider).Must(p => p is "codex" or "copilot");
        RuleFor(x => x.Text).NotEmpty().MaximumLength(8000);
    }
}
