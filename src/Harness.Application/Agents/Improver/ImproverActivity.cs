using System.Collections.Concurrent;

namespace Harness.Application.Agents.Improver;

public sealed class ImproverActivity
{
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> active = new();

    public IDisposable Begin(Guid runId, CancellationToken hostToken, out CancellationToken runToken)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(hostToken);
        if (!active.TryAdd(runId, source))
        {
            source.Dispose();
            throw new InvalidOperationException("This review is already active.");
        }
        runToken = source.Token;
        return new Registration(active, runId, source);
    }

    public void Cancel(Guid runId)
    {
        if (active.TryGetValue(runId, out var source))
        {
            try { source.Cancel(); }
            catch (ObjectDisposedException) { }
        }
    }

    private sealed class Registration(ConcurrentDictionary<Guid, CancellationTokenSource> active,
        Guid id, CancellationTokenSource source) : IDisposable
    {
        public void Dispose()
        {
            if (active.TryGetValue(id, out var current) && ReferenceEquals(current, source))
                active.TryRemove(id, out _);
            source.Dispose();
        }
    }
}
