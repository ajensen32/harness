using Microsoft.Extensions.Options;
using Harness.Application.Delivery;
using Harness.Application.Delivery.RunNext;
using Harness.Domain.Delivery;
using Mediator;

namespace Harness.Web;

// One active implementation at a time per single-user host. No model is used for scheduling.
internal sealed class DeliveryWorker(IServiceScopeFactory scopes, ILogger<DeliveryWorker> logger,
    IOptions<DeliveryWorkerOptions> options) : BackgroundService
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
                // A remote claim takes priority over newly approved work across all projects.
                var pending = new List<Guid>();
                foreach (var id in ids)
                {
                    var snapshot = await store.LoadAsync(id, stoppingToken);
                    if (snapshot.Board.Items.Any(i => i.State is "Running" or "Remote")) pending.Add(id);
                }
                foreach (var id in pending.Count > 0 ? pending : ids)
                {
                    await using var turn = scopes.CreateAsyncScope();
                    var mediator = turn.ServiceProvider.GetRequiredService<IMediator>();
                    if (await mediator.Send(new RunNextCommand(id, reconcile, poll), stoppingToken) && pending.Count == 0) break;
                }
                reconcile = false;
                if (poll) pollAfter = DateTimeOffset.UtcNow.AddSeconds(options.Value.PollSeconds);
            }
            catch (DeliveryConflict) { /* The next tick reads the newest committed version. */ }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Worker paused after {Failure}. No job was automatically resubmitted.", ex.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(options.Value.TickSeconds), stoppingToken);
        }
    }
}
