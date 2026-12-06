using FluentValidation;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ClarifyQuestion;

public sealed class ClarifyQuestionValidator : AbstractValidator<ClarifyQuestionCommand>
{
    public ClarifyQuestionValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.QuestionId).NotEmpty();
        RuleFor(x => x.Action).Must(a => a is "explain" or "verify" or "defer" or "resume" or "reopen");
        RuleFor(x => x.Note).MaximumLength(2000);
    }
}
