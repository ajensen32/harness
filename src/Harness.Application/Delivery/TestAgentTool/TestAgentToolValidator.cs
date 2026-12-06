using FluentValidation;

namespace Harness.Application.Delivery.TestAgentTool;

public sealed class TestAgentToolValidator : AbstractValidator<TestAgentToolCommand>
{
    public TestAgentToolValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Account).NotEmpty().MaximumLength(128);
        RuleFor(x => x.ToolId).NotEmpty().MaximumLength(256);
    }
}
