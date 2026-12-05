using System.Collections.Concurrent;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery;

public sealed record ToolRequest(Guid Id, Guid ProjectId, string Provider, string Operation, DateTimeOffset ExpiresAt);

// Only the live SDK callback can consume this decision. Never persist tool arguments or grants.
public sealed class ToolApprovals
{
    private sealed record Pending(ToolRequest Request, TaskCompletionSource<bool> Answer);
    private readonly ConcurrentDictionary<Guid, Pending> requests = new();

    public async Task<bool> AskAsync(Guid projectId, string provider, string operation, CancellationToken ct)
    {
        if (projectId == Guid.Empty || string.IsNullOrWhiteSpace(operation) || operation.Length > 16000) return false;
        var ttl = TimeSpan.FromMinutes(2);
        var request = new ToolRequest(Guid.NewGuid(), projectId, provider, operation, DateTimeOffset.UtcNow + ttl);
        var pending = new Pending(request, new(TaskCreationOptions.RunContinuationsAsynchronously));
        if (!requests.TryAdd(request.Id, pending)) return false;
        try { return await pending.Answer.Task.WaitAsync(ttl, ct); }
        catch (TimeoutException) { return false; }
        finally { requests.TryRemove(request.Id, out _); }
    }

    public ToolRequest[] List(Guid projectId) => requests.Values.Select(x => x.Request)
        .Where(x => x.ProjectId == projectId && x.ExpiresAt > DateTimeOffset.UtcNow)
        .OrderBy(x => x.ExpiresAt).ToArray();

    public bool Decide(Guid projectId, Guid id, bool allow)
    {
        if (!requests.TryGetValue(id, out var pending) || pending.Request.ProjectId != projectId ||
            pending.Request.ExpiresAt <= DateTimeOffset.UtcNow || !pending.Answer.TrySetResult(allow))
            throw new DeliveryConflict("This permission request expired or was already answered.");
        requests.TryRemove(id, out _);
        return true;
    }
}
