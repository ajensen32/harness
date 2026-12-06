using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.InspectTask;

public sealed class InspectTaskValidator : AbstractValidator<InspectTaskCommand>
{
    public InspectTaskValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Model).Must(ModelPolicy.Supported).When(x => x.Review);
    }
}
