using Harness.Application.Agents.Improver;
using Harness.Domain.Delivery;

namespace Harness.Web;

internal sealed class AgentWorker(IServiceScopeFactory scopes, ILogger<AgentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<ImproverService>();
                await service.RecoverInterruptedAsync(stoppingToken);
                await service.ScanTerminalAsync(stoppingToken);
                using var bounded = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                bounded.CancelAfter(TimeSpan.FromMinutes(2));
                await service.ProcessOneAsync(bounded.Token);
            }
            catch (DeliveryConflict) { /* A user action won the versioned board update. */ }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Improver worker will retry after {Failure}.", ex.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}
