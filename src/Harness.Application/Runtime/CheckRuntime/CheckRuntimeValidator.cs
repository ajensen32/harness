using FluentValidation;

namespace Harness.Application.Runtime.CheckRuntime;

public sealed class CheckRuntimeValidator : AbstractValidator<CheckRuntimeQuery>
{
    public CheckRuntimeValidator() => RuleFor(x => x.Runtime).Equal("copilot");
}
