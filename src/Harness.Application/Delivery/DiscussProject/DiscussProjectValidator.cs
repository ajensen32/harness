using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed class DiscussProjectValidator : AbstractValidator<DiscussProjectCommand>
{
    public DiscussProjectValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Model).Must(ModelPolicy.Supported);
        RuleFor(x => x.Account).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Text).NotEmpty().MaximumLength(60000);
        RuleFor(x => x.Mode).Must(m => m is "Auto" or "Ask" or "Plan" or "Investigate" or "Improve");
        RuleFor(x => x.SourceKey).MaximumLength(200);
        RuleFor(x => x.Files).Must(ChatFiles.Valid).WithMessage("Attach up to four images or UTF-8 files, 5 MB total.");
    }
}
