using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RetryRequest;

public sealed class RetryRequestValidator : AbstractValidator<RetryRequestCommand>
{
    public RetryRequestValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.RequestId).NotEmpty();
    }
}
