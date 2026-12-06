using FluentValidation;

namespace Harness.Application.Delivery.GetScreenshot;

public sealed class GetScreenshotValidator : AbstractValidator<GetScreenshotQuery>
{
    public GetScreenshotValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.ImageId).NotEmpty();
    }
}
