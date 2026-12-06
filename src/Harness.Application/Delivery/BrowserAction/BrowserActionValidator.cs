using FluentValidation;

namespace Harness.Application.Delivery.BrowserAction;

public sealed class BrowserActionValidator : AbstractValidator<BrowserActionCommand>
{
    public BrowserActionValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Session).NotEmpty();
        RuleFor(x => x.Action).Must(x => x is "start" or "navigate" or "read" or "tap" or "click" or "fill"
            or "hover" or "drag" or "accept" or "dismiss" or "resize" or "assert" or "stop" or "save" or "plan");
        RuleFor(x => x.Target).MaximumLength(500);
        RuleFor(x => x.Value).MaximumLength(2000);
        When(x => x.Action is "start" or "navigate", () => RuleFor(x => x.Target).Must(PreviewUrl.Allowed)
            .WithMessage("Choose a local preview without credentials or query parameters."));
        When(x => x.Action == "plan", () =>
        {
            RuleFor(x => x.Account).NotEmpty().MaximumLength(128);
            RuleFor(x => x.Model).NotEmpty().Must(m => m != null && ModelPolicy.Supported(m));
            RuleFor(x => x.Value).NotEmpty();
        });
    }
}
