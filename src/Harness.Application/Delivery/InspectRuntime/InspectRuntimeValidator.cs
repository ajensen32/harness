using FluentValidation;

namespace Harness.Application.Delivery.InspectRuntime;

public sealed class InspectRuntimeValidator : AbstractValidator<InspectRuntimeQuery>
{
    public InspectRuntimeValidator()
    {
        RuleFor(x => x.ProjectId).NotEqual(Guid.Empty);
    }
}
