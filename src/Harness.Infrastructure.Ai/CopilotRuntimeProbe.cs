using Harness.Application.Runtime;
using Microsoft.Copilot;

namespace Harness.Infrastructure.Ai;

public sealed class CopilotRuntimeProbe : IRuntimeProbe
{
    // Avoid launching concurrent local workers when multiple tabs check the runtime.
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<bool> PingAsync(CancellationToken cancellationToken)
    {
        if (!await gate.WaitAsync(0, cancellationToken)) return false;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            await using var client = new CopilotClient(new CopilotClientOptions
            {
                Mode = CopilotClientMode.Empty,
                Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: Path.Combine(Path.GetTempPath(), "harness-probe")),
                GitHub = new() { UseLoggedInUser = false }
            });
            await client.StartAsync(timeout.Token);
            var nonce = Guid.NewGuid().ToString("N");
            var reply = await client.PingAsync(nonce, timeout.Token);
            return reply.Message == $"pong: {nonce}";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        finally
        {
            gate.Release();
        }
    }
}
