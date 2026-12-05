using FluentValidation;

namespace Harness.Application.Delivery.AnswerPermission;

public sealed class AnswerPermissionValidator : AbstractValidator<AnswerPermissionCommand>
{
    public AnswerPermissionValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.RequestId).NotEmpty();
    }
}
