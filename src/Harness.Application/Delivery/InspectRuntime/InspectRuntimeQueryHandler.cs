using Mediator;

namespace Harness.Application.Delivery.InspectRuntime;

public sealed class InspectRuntimeQueryHandler(IAgentSessions sessions, IDeliveryStore store) : IQueryHandler<InspectRuntimeQuery, RuntimeInventory>
{
    public async ValueTask<RuntimeInventory> Handle(InspectRuntimeQuery request, CancellationToken ct)
    {
        var directory = request.ProjectId is Guid id ? (await store.LoadAsync(id, ct)).Project.LocalPath : null;
        return await sessions.InventoryAsync(directory, ct);
    }
}
