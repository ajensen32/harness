using Mediator;

namespace Harness.Application.Delivery.InspectRuntime;

public sealed record InspectRuntimeQuery(Guid? ProjectId) : IQuery<RuntimeInventory>;
