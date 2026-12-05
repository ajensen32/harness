using FluentValidation;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ApproveTask;

public sealed class ApproveTaskValidator : AbstractValidator<ApproveTaskCommand>
{
    public ApproveTaskValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Target).NotEmpty();
        RuleFor(x => x.Environment).MaximumLength(160).Matches("^[a-zA-Z0-9._-]+$");
    }
}
