using FluentValidation;

namespace Harness.Application.Agents.QueueImprover;

public sealed class QueueImproverValidator : AbstractValidator<QueueImproverCommand>
{
    public QueueImproverValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.RequestId).NotEmpty();
    }
}
