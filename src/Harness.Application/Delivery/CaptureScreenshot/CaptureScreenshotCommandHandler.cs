using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.CaptureScreenshot;

public sealed class CaptureScreenshotCommandHandler(IDeliveryStore store, IScreenshotStore images) : ICommandHandler<CaptureScreenshotCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(CaptureScreenshotCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        StaticPreview? source = null;
        if (r.ItemId is Guid itemId)
        {
            var item = state.Board.Find(itemId);
            if (item.State is not ("Review" or "Accepted") || item.Head != r.Head || item.Account == null ||
                item.PullNumber == null || !item.Files.Contains(r.File, StringComparer.Ordinal))
                throw new DeliveryConflict("Refresh the review to select an approved HTML file and commit.");
            AgentBrief.CheckIdentity(state.Board, item.Account);
            source = new(AgentBrief.Repository(state, item), item.Account, item.Head!, r.File!);
        }
        var image = new Screenshot(Guid.NewGuid(), r.Url ?? r.File!, r.Mobile, r.ItemId, r.Head);
        await images.CaptureAsync(r.ProjectId, image, source, ct);
        state.Board.History.Add(new("Screenshot", image.Source, DateTimeOffset.UtcNow, Screenshot: image));
        try { return await store.SaveAsync(state, ct); }
        catch (DeliveryConflict)
        {
            images.Discard(r.ProjectId, image.Id);
            throw;
        }
    }
}
