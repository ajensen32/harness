using Harness.Application.Delivery;
using Harness.Application.Delivery.RunNext;
using Harness.Domain.Delivery;
using Mediator;

namespace Harness.Web;

// One active implementation at a time per single-user host. No model is used for scheduling.
internal sealed class DeliveryWorker(IServiceScopeFactory scopes, ILogger<DeliveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var reconcile = true;
        var pollAfter = DateTimeOffset.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var store = scope.ServiceProvider.GetRequiredService<IDeliveryStore>();
                var ids = await store.ActiveAsync(stoppingToken);
                var poll = DateTimeOffset.UtcNow >= pollAfter;
                foreach (var id in ids)
                {
                    await using var turn = scopes.CreateAsyncScope();
                    var mediator = turn.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new RunNextCommand(id, reconcile, poll), stoppingToken);
                }
                reconcile = false;
                if (poll) pollAfter = DateTimeOffset.UtcNow.AddMinutes(1);
            }
            catch (DeliveryConflict) { /* The next tick reads the newest committed version. */ }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Worker paused after {Failure}. No job was automatically resubmitted.", ex.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(4), stoppingToken);
        }
    }
}
