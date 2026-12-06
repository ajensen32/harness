using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.GetScreenshot;

public sealed class GetScreenshotQueryHandler(IDeliveryStore store, IScreenshotStore images) : IQueryHandler<GetScreenshotQuery, byte[]>
{
    public async ValueTask<byte[]> Handle(GetScreenshotQuery r, CancellationToken ct)
    {
        var state = await store.LoadAsync(r.ProjectId, ct);
        if (!state.Board.History.Any(e => e.Screenshot?.Id == r.ImageId))
            throw new DeliveryConflict("Unknown screenshot for this project.");
        return await images.ReadAsync(r.ProjectId, r.ImageId, ct);
    }
}
