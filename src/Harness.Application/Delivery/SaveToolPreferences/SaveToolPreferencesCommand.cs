using Mediator;

namespace Harness.Application.Delivery.SaveToolPreferences;

public sealed record SaveToolPreferencesCommand(Guid ProjectId, string Account, string[] EnabledTools,
    bool AutoAllowEligibleReads, ManagedServer[]? Servers = null, bool SetDefaults = false,
    bool Inherited = false, string? PreferredModel = null, string? ReviewModel = null) : ICommand<AgentToolPreferences>;
