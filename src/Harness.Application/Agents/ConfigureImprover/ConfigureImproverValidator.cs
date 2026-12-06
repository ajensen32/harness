using FluentValidation;
using Harness.Application.Delivery;

namespace Harness.Application.Agents.ConfigureImprover;

public sealed class ConfigureImproverValidator : AbstractValidator<ConfigureImproverCommand>
{
    public ConfigureImproverValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Model).Must(ModelPolicy.Supported).WithMessage("Choose a supported Copilot model for background reviews.");
    }
}
