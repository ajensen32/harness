using Mediator;

namespace Harness.Application.Delivery.SaveToolPreferences;

public sealed class SaveToolPreferencesCommandHandler(IAgentToolPreferences preferences, IDeliveryStore store)
    : ICommandHandler<SaveToolPreferencesCommand, AgentToolPreferences>
{
    public async ValueTask<AgentToolPreferences> Handle(SaveToolPreferencesCommand request, CancellationToken ct)
    {
        if (request.ProjectId == Guid.Empty || string.IsNullOrWhiteSpace(request.Account) || request.Account.Length > 128)
            throw new Harness.Domain.Delivery.DeliveryConflict("A project and signed-in account are required.");
        var state = await store.LoadAsync(request.ProjectId, ct);
        if (state.Board.Context?.Account is { Length: > 0 } owner &&
            !string.Equals(owner, request.Account, StringComparison.OrdinalIgnoreCase))
            throw new Harness.Domain.Delivery.DeliveryConflict("Select the account assigned to this project.");
        var ids = (request.EnabledTools ?? []).Where(x => !string.IsNullOrWhiteSpace(x) && x.Length <= 256)
            .Distinct(StringComparer.Ordinal).Take(512).ToArray();
        var value = new AgentToolPreferences(ids, request.AutoAllowEligibleReads, request.Servers, request.Inherited,
            request.PreferredModel, request.ReviewModel);
        if (request.SetDefaults)
        {
            var defaults = value with { EnabledTools = ids.Where(id => id.StartsWith("tool:", StringComparison.Ordinal)).ToArray(),
                Servers = null, Inherited = false };
            await preferences.SaveAsync(Guid.Empty, request.Account, defaults, ct);
        }
        await preferences.SaveAsync(request.ProjectId, request.Account, value, ct);
        return value;
    }
}
