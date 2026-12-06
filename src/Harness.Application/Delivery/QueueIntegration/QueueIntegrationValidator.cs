using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.QueueIntegration;

public sealed class QueueIntegrationValidator : AbstractValidator<QueueIntegrationCommand>
{
    public QueueIntegrationValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Head).Matches("^[0-9a-f]{40}$").NotEmpty();
    }
}
