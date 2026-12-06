using FluentValidation;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery.CaptureScreenshot;

public sealed class CaptureScreenshotValidator : AbstractValidator<CaptureScreenshotCommand>
{
    public CaptureScreenshotValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Version).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Confirm).Equal(true);
        RuleFor(x => x).Must(x => x.ItemId == null
            ? PreviewUrl.Allowed(x.Url) && x.File == null && x.Head == null
            : x.Url == null && x.Head is { Length: 40 } && x.Head.All(char.IsAsciiHexDigit) &&
              x.File != null && ProjectContext.SafePath(x.File) && x.File.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Use a local preview address with a port above 1023, or an approved HTML file at the reviewed revision.");
    }
}
