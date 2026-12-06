using Harness.Application.Delivery;
using Harness.Application.Delivery.AI;
using Harness.Domain.Delivery;

namespace Harness.Web;

internal sealed class RequestWorker(IServiceScopeFactory scopes, ILogger<RequestWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var ids = await scope.ServiceProvider.GetRequiredService<IDeliveryStore>().ActiveAsync(ct);
                foreach (var id in ids)
                {
                    await using var work = scopes.CreateAsyncScope();
                    try { await work.ServiceProvider.GetRequiredService<RequestRunner>().AdvanceAsync(id, ct); }
                    catch (DeliveryConflict) { /* Re-read the next version on the next tick. */ }
                }
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                log.LogWarning("Request worker interrupted by {Error}.", e.GetType().Name);
            }
        }
    }
}
