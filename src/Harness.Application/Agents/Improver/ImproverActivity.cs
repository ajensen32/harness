using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Harness.Domain.Agents;

namespace Harness.Application.Agents.Improver;

public sealed class ImproverActivity
{
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> active = new();

    private readonly ConcurrentDictionary<Guid, ReviewProgress> progress = new();

    public async IAsyncEnumerable<ReviewPulse[]> WatchAsync([EnumeratorCancellation] CancellationToken ct)
    {
        // One stream per viewer. No database or provider call per update.
        var last = "";
        var heartbeat = DateTimeOffset.MinValue;
        while (!ct.IsCancellationRequested)
        {
            var rows = progress.Values.Select(p => p.Snapshot()).ToArray();
            var key = string.Join(",", rows.Select(r => $"{r.RunId}/{r.Steps.Length}/{r.Characters}"));
            if (last != key || DateTimeOffset.UtcNow >= heartbeat)
            {
                yield return rows;
                last = key;
                heartbeat = DateTimeOffset.UtcNow.AddSeconds(12);
            }
            await Task.Delay(350, ct);
        }
    }

    public ImproverEvent[] CurrentSteps(Guid id) =>
        progress.TryGetValue(id, out var review) ? review.Snapshot().Steps : [];

    public IDisposable Begin(Guid runId, CancellationToken hostToken, out CancellationToken runToken, out ReviewProgress review)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(hostToken);
        if (!active.TryAdd(runId, source))
        {
            source.Dispose();
            throw new InvalidOperationException("This review is already active.");
        }
        runToken = source.Token;
        review = new(runId);
        progress[runId] = review;
        return new Registration(active, progress, runId, source);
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
        ConcurrentDictionary<Guid, ReviewProgress> progress, Guid id, CancellationTokenSource source) : IDisposable
    {
        public void Dispose()
        {
            progress.TryRemove(id, out _);
            if (active.TryGetValue(id, out var current) && ReferenceEquals(current, source))
                active.TryRemove(id, out _);
            source.Dispose();
        }
    }
}
