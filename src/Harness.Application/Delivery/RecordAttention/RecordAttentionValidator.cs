using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RecordAttention;

public sealed class RecordAttentionValidator : AbstractValidator<RecordAttentionCommand>
{
    public RecordAttentionValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Minutes).NotNull().InclusiveBetween(0, 100000);
    }
}
