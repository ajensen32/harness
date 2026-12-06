using Mediator;

namespace Harness.Application.Delivery.SaveToolPreferences;

public sealed record SaveToolPreferencesCommand(Guid ProjectId, string Account, string[] EnabledTools,
    bool AutoAllowEligibleReads) : ICommand<AgentToolPreferences>;
