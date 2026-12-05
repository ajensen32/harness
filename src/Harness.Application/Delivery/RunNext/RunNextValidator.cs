using FluentValidation;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.RunNext;

public sealed class RunNextValidator : AbstractValidator<RunNextCommand>
{
    public RunNextValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
    }
}
