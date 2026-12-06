using Harness.Domain.Delivery;
using Mediator;

namespace Harness.Application.Delivery.BrowserAction;

public sealed class BrowserActionCommandHandler(IDeliveryStore store, IBrowserHost browser, IAgentSessions sessions, IScreenshotStore images)
    : ICommandHandler<BrowserActionCommand, BrowserFrame>
{
    public async ValueTask<BrowserFrame> Handle(BrowserActionCommand command, CancellationToken ct)
    {
        var state = await store.LoadAsync(command.ProjectId, ct);
        if (command.Action == "plan") AgentBrief.CheckIdentity(state.Board, command.Account!);
        var frame = await browser.RunAsync(command.Action is "plan" or "save"
            ? command with { Action = "read" } : command, ct);
        if (frame.Error != null || frame.Dialog != null) return frame;
        if (command.Action == "plan")
            return frame with { Steps = await AI.Browser.BrowserPlanner.PlanAsync(command, frame.Text, sessions, ct) };
        if (command.Action != "save" || frame.Image == null) return frame;
        var item = command.ItemId is Guid id ? state.Board.Find(id) : null;
        var image = new Screenshot(Guid.NewGuid(), "Local preview · " + frame.Url, frame.Mobile, item?.Id);
        await browser.SaveAsync(command.ProjectId, image.Id, frame.Image, ct);
        state.Board.History.Add(new("Screenshot", image.Source, DateTimeOffset.UtcNow,
            RequestId: item?.RequestId, Screenshot: image));
        try { await store.SaveAsync(state, ct); }
        catch { images.Discard(command.ProjectId, image.Id); throw; }
        return frame with { Saved = image.Id };
    }
}
