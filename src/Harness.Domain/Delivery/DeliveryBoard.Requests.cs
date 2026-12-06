namespace Harness.Domain.Delivery;

public sealed partial class DeliveryBoard
{
    public List<WorkRequest> Requests { get; init; } = [];

    public WorkRequest Request(Guid id) => Requests.SingleOrDefault(x => x.Id == id)
        ?? throw new DeliveryConflict("The request no longer exists.");

    public void Track(WorkRequest request, string role, string text, TurnStep[]? steps = null) =>
        History.Add(new(role, text, DateTimeOffset.UtcNow, steps, request.Model, RequestId: request.Id));

    public void ReopenProxyAnswer(Guid id)
    {
        var index = Questions.FindIndex(q => q.Id == id && q.Automatic && q.Answer != null);
        if (index < 0 || Questions[index].RequestId is not Guid rid)
            throw new DeliveryConflict("This answer cannot be reopened.");
        var request = Request(rid);
        var q = Questions[index];
        if (request.ClaimedAt != null || Items.Any(i => i.RequestId == rid && i.State is not ("Superseded" or "Cancelled")))
            throw new DeliveryConflict("A plan already uses this decision. Request a revision on the affected task.");
        Decisions.Remove(q.Text + "\n" + q.Answer);
        Questions[index] = q with { Automatic = false, Answer = null, AnswerRevision = null, Version = q.Version + 1,
            Deferred = true, ProxyChecked = true, ProxyNote = "Reopened by developer. Previous answer · " + q.Answer };
        request.Corrections.Add("Reconsider the prior decision on " + q.Text + ". Use the new developer answer.");
        request.Status = "Questions";
        request.CompletedAt = null;
        Track(request, "Override", "Developer reopened " + q.Text + " · previous answer " + q.Answer);
    }

    public void RefreshRequests()
    {
        foreach (var request in Requests.Where(r => r.Status == "Delivery"))
        {
            var tasks = Items.Where(t => t.RequestId == request.Id && t.State != "Superseded").ToArray();
            if (tasks.Length == 0 && Items.Any(i => i.RequestId == request.Id)) request.Complete("Cancelled");
            if (tasks.Length == 0 || tasks.Any(t => t.State is not ("Accepted" or "Cancelled"))) continue;
            if (tasks.Any(t => t.State == "Accepted" && !t.Integrated) && Context?.Policy?.Delivery is "Merge" or "Deploy") continue;
            request.Complete(tasks.Any(t => t.State == "Cancelled") ? "Cancelled" : "Completed");
        }
    }

    public void ProxyApprove(WorkItem item, WorkRequest request, long repo, string sha, string branch, string reason)
    {
        if (!CanDispatch(item, request)) throw new DeliveryConflict("Proxy authority is missing or expired.");
        Approve(item.Id, request.Model, request.Account, repo, sha, branch);
        item.ProxyApproved = true;
        item.ProxyNote = reason;
        Track(request, "Developer Proxy", "Approved " + item.Title + " · " + reason);
    }

    public bool CanDispatch(WorkItem item, WorkRequest request) =>
        Context is { Autonomy: "Delegated", Paused: false, Policy: { Current: true, Technical: true } policy } &&
        policy.Delivery != "Plans" && policy.AllowsFiles(item.Files) && request.Status == "Delivery" && !request.MissingInventory && request.Id == item.RequestId && !item.Stale &&
        Items.Count(i => i.Id != item.Id && i.RequestId == request.Id && i.ProxyApproved) < policy.MaxTasks &&
        !Questions.Any(q => q.RequestId == request.Id && q.Answer == null);

    public bool CanMerge(WorkItem item) =>
        Context is { Autonomy: "Delegated", Paused: false, Policy: { Current: true, Technical: true, Delivery: "Merge" } p } &&
        item is { State: "Accepted", Verified: true, Stale: false, Integrated: false, ProxyApproved: true,
            Head: not null, BaseRevision: not null, PullNumber: not null, Review: not null, RequestId: not null } &&
        item.ReviewDisposition?.StartsWith("accept · ", StringComparison.Ordinal) == true &&
        item.Revision == Revision && p.AllowsFiles(item.Files) && item.Account == Context.Account &&
        !Questions.Any(q => q.RequestId == item.RequestId && q.Answer == null);

    public WorkItem Amend(WorkItem old, Proposal replacement, string note)
    {
        old.Require("Draft", "Review", "Blocked");
        if (old.RequestId is not Guid requestId) throw new DeliveryConflict("Use Request a revision for legacy items.");
        if (replacement.Files is not { Length: > 0 } || replacement.Repository != old.Repository)
            throw new DeliveryConflict("An amendment must keep the repository and specify every file.");
        Propose([replacement with { DependsOn = [], Prerequisites = old.Dependencies, RequirementIds = old.RequirementIds }], requestId);
        var next = Items.Last();
        next.PreviousId = old.Id;
        next.PlanVersion = old.PlanVersion + 1;
        old.State = "Superseded";
        old.Stale = true;
        RedirectDependents(old, next);
        var request = Request(requestId);
        request.Corrections.Add(old.Title + " · " + note);
        request.Status = "Delivery";
        request.Error = null;
        Track(request, "Revision", $"{old.Title} · v{next.PlanVersion} · {note}");
        return next;
    }

    private void RedirectDependents(WorkItem old, WorkItem replacement)
    {
        var dependents = Items.Where(i => i != replacement && i.State is not ("Superseded" or "Cancelled"))
            .SelectMany(i => i.Dependencies.Select(id => (id, i))).ToLookup(x => x.id, x => x.i);
        var pending = new Queue<Guid>([old.Id]);
        HashSet<Guid> changed = [];
        while (pending.TryDequeue(out var id))
        foreach (var item in dependents[id])
        {
            if (!changed.Add(item.Id)) continue;
            pending.Enqueue(item.Id);
            item.Dependencies = item.Dependencies.Select(source => source == old.Id ? replacement.Id : source).ToArray();
            if (item.State is "Draft" or "Queued")
            {
                item.State = "Draft";
                item.ProxyApproved = false;
                item.ProxyNote = "Prerequisite changed. Review the revised dependency.";
            }
            else item.Stale = true;
        }
    }
}
