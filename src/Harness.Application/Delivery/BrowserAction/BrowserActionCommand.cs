using Mediator;

namespace Harness.Application.Delivery.BrowserAction;

public sealed record BrowserActionCommand(Guid ProjectId, Guid Session, string Action, string? Target = null,
    string? Value = null, bool Mobile = false, string? Model = null, string? Account = null, Guid? ItemId = null)
    : ICommand<BrowserFrame>;

public sealed record BrowserStep(string Action, string Target, string Value);
public sealed record BrowserFrame(string? Url = null, string? Image = null, string? Text = null,
    string[]? Events = null, string? Dialog = null, string? Error = null, bool Mobile = false,
    BrowserStep[]? Steps = null, Guid? Saved = null);

public interface IBrowserHost
{
    Task<BrowserFrame> RunAsync(BrowserActionCommand command, CancellationToken ct);
    Task SaveAsync(Guid projectId, Guid imageId, string png, CancellationToken ct);
}
