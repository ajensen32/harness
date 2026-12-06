using Mediator;

namespace Harness.Application.Delivery.GetToolPreferences;

public sealed record GetToolPreferencesQuery(Guid ProjectId, string Account) : IQuery<AgentToolPreferences>;
