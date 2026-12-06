using FluentValidation;
using Mediator;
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
        RuleFor(x => x.Target).Equal("copilot-cloud");
        RuleFor(x => x.Model).Must(ModelPolicy.Supported);
        RuleFor(x => x.Account).NotEmpty().MaximumLength(100);
    }
}
