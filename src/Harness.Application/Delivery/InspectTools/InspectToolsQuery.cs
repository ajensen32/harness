using Mediator;

namespace Harness.Application.Delivery.InspectTools;

public sealed record InspectToolsQuery(Guid ProjectId, string Account) : IQuery<AgentToolCatalog>;
