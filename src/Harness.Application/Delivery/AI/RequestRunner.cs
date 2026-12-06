using Harness.Application.Delivery.AI.Primary;
using Harness.Application.Delivery.AI.DeveloperProxy;
using Harness.Application.Workspace;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery.AI;

// One bounded transition per claim. Compare-and-swap prevents a stale decision from winning.
public sealed class RequestRunner(IDeliveryStore store, PrimaryAgent primary, PlanRevision revision,
    ProxyAgent proxy, ExecutionService execution)
{
    public async Task<bool> AdvanceAsync(Guid project, CancellationToken ct)
    {
        var state = await store.LoadAsync(project, ct);
        var board = state.Board;
        if (board.Requests.Any(r => r.ClaimedAt > DateTimeOffset.UtcNow.AddMinutes(-6)) ||
            board.Context?.Paused == true || board.Items.Any(t => t.State == "Running")) return false;
        var policy = board.Context?.Policy ?? new();
        var autonomous = board.Context?.Autonomy is "Shadow" or "Delegated" && policy.Current;
        foreach (var request in board.Requests.Where(r => r.Status is not ("Completed" or "Cancelled" or "Needs attention")))
        {
            if (request.ClaimedAt is { } claim)
            {
                if (claim > DateTimeOffset.UtcNow.AddMinutes(-6)) continue;
                request.Pause("Interrupted operation. Review the last event before retrying.");
                await store.SaveAsync(state, ct);
                return true;
            }
            var turn = new ChatTurn();
            Func<Task>? run = null;
            var modelCall = true;
            if (request.Status is "Continue" or "Planning")
                run = () => primary.RunAsync(state, request, turn, null, null, ct);
            else if (request.Status == "Amending")
                run = () => revision.ReviseAsync(state, request, turn, ct);
            else if (autonomous && request.Status == "Questions" &&
                board.Questions.FirstOrDefault(q => q.RequestId == request.Id && q.Answer == null && !q.Deferred && !q.ProxyChecked) is { } question)
            {
                modelCall = board.Context?.Autonomy == "Shadow" || policy.Allows(question.Category);
                run = () => proxy.ResolveAsync(state, request, question, ct);
            }
            else if (request.Status == "Delivery")
            {
                var tasks = board.Items.Where(i => i.RequestId == request.Id && !i.Stale).ToArray();
                var ready = tasks.FirstOrDefault(i => i.State == "Draft" && i.ProxyNote == null &&
                    i.Revision == board.Revision && i.Dependencies.All(id => board.Find(id) is { State: "Accepted", Integrated: true }));
                var review = tasks.FirstOrDefault(i => i.State == "Review" && i.ProxyApproved && board.Context?.AutoReview == true && i.Verified && i.ReviewDisposition == null);
                var refresh = tasks.FirstOrDefault(i => i.CheckedAt < DateTimeOffset.UtcNow.AddSeconds(-45) &&
                    (i.State == "Review" && !i.Verified && i.ProxyApproved && autonomous || i.State == "Accepted" && !i.Integrated &&
                    tasks.Any(t => t.State == "Draft" && t.Dependencies.Contains(i.Id))));
                var integration = tasks.FirstOrDefault(board.CanMerge);
                if (integration != null)
                {
                    modelCall = false;
                    run = () => execution.IntegrateAsync(state, integration, ct);
                }
                else if (autonomous && review != null) run = () => proxy.ReviewResultAsync(state, request, review, ct);
                else if (autonomous && ready != null) run = () => proxy.ReviewPlanAsync(state, request, ready, ct);
                else if (refresh != null && request.Created > DateTimeOffset.UtcNow.AddDays(-1))
                {
                    modelCall = false;
                    run = () => execution.InspectAsync(state, refresh, null, ct);
                }
            }
            if (run == null) continue;
            if (modelCall && request.Calls >= policy.MaxCalls)
            {
                request.Pause("Agent call limit reached. Increase the project limit or continue manually.");
                await store.SaveAsync(state, ct);
                return true;
            }
            request.ClaimedAt = DateTimeOffset.UtcNow;
            if (modelCall && request.Status is not ("Continue" or "Planning")) request.Calls++;
            state = await store.SaveAsync(state, ct);
            try
            {
                await run();
                request.ClaimedAt = null;
                await store.SaveAsync(state, ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                var latest = await store.LoadAsync(project, ct);
                var pending = latest.Board.Request(request.Id);
                if (pending.ClaimedAt != null)
                {
                    pending.Calls = Math.Max(pending.Calls, request.Calls);
                    pending.RetryAsPlan = request.RetryAsPlan;
                    pending.Pause(e is DeliveryConflict or WorkspaceException ? e.Message : "Agent step interrupted. Check evidence before retrying.");
                    latest.Board.Track(pending, "Interrupted", pending.Error!, turn.Trace);
                    await store.SaveAsync(latest, ct);
                }
            }
            finally { turn.Complete(); }
            return true;
        }
        return false;
    }
}
