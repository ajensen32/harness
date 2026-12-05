namespace Harness.Domain.Delivery;

public sealed record Entry(string Role, string Text, DateTimeOffset At);
public sealed record Proposal(string Title, string Scope, string Acceptance, int[] DependsOn);
public sealed record Improvement(string Reason, string Proposal, DateTimeOffset At, bool Dismissed = false);

public sealed class DeliveryBoard
{
    public List<Entry> History { get; init; } = [];
    public List<string> Decisions { get; init; } = [];
    public List<WorkItem> Items { get; init; } = [];
    public List<Improvement> Inbox { get; init; } = [];
    public int Revision { get; set; }

    public void Record(string role, string text) => History.Add(new(role, text.Trim(), DateTimeOffset.UtcNow));

    public void Decide(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new DeliveryConflict("A decision needs text.");
        Decisions.Add(text.Trim());
        Revision++;
        foreach (var item in Items.Where(x => x.State is "Draft" or "Queued")) item.State = "Superseded";
        Record("Decision", text);
        Evaluate();
    }

    public void Propose(IReadOnlyList<Proposal> proposals)
    {
        if (proposals.Count is < 1 or > 12) throw new DeliveryConflict("A plan needs one to twelve tasks.");
        List<WorkItem> batch = [];
        foreach (var task in proposals)
        {
            if (task == null || string.IsNullOrWhiteSpace(task.Title) || task.Title.Length > 180 ||
                string.IsNullOrWhiteSpace(task.Scope) || task.Scope.Length > 4000 ||
                string.IsNullOrWhiteSpace(task.Acceptance) || task.Acceptance.Length > 2000 ||
                task.DependsOn == null || task.DependsOn.Any(n => n < 1 || n > batch.Count))
                throw new DeliveryConflict("Each task needs a title, scope, acceptance check and only earlier dependencies.");
            batch.Add(new WorkItem
            {
                Title = task.Title, Scope = task.Scope, Acceptance = task.Acceptance, Revision = Revision,
                Dependencies = task.DependsOn.Distinct().Select(n => batch[n - 1].Id).ToArray()
            });
        }
        Items.AddRange(batch);
    }

    public WorkItem Find(Guid id) => Items.SingleOrDefault(x => x.Id == id)
        ?? throw new DeliveryConflict("Unknown work item.");

    public void Approve(Guid id, string target, string? revision, string? branch, string? environment)
    {
        var task = Find(id);
        task.Require("Draft");
        if (task.Revision != Revision) throw new DeliveryConflict("The project decisions changed.");
        if (task.Dependencies.Any(x => Find(x).State != "Accepted"))
            throw new DeliveryConflict("Accept and integrate the prerequisite changes first.");
        if (target is not ("copilot" or "codex" or "copilot-cloud" or "codex-cloud" or "manual"))
            throw new DeliveryConflict("Select an execution provider.");
        if (target == "codex-cloud" && string.IsNullOrWhiteSpace(environment))
            throw new DeliveryConflict("Choose the Codex Cloud environment for this repository.");
        if (!target.EndsWith("-cloud") && string.IsNullOrWhiteSpace(revision))
            throw new DeliveryConflict("Local worktrees require a Git checkout with a commit.");
        task.Target = target;
        task.BaseRevision = revision;
        task.BaseBranch = branch;
        task.Environment = environment;
        task.State = "Queued";
        task.ApprovedAt = DateTimeOffset.UtcNow;
        Record("Approval", $"{task.Title} · {target}");
    }

    public void Review(Guid id, string action, string? note)
    {
        var task = Find(id);
        switch (action)
        {
            case "accept":
                task.Require("Review");
                if (task.Revision != Revision) throw new DeliveryConflict("Decisions changed. Request a revised task.");
                task.State = "Accepted";
                task.CompletedAt = DateTimeOffset.UtcNow;
                break;
            case "cancel":
                task.Require("Draft", "Queued", "Blocked", "Review");
                task.State = "Cancelled";
                break;
            case "revise":
                task.Require("Draft", "Review", "Blocked");
                if (string.IsNullOrWhiteSpace(note)) throw new DeliveryConflict("Describe the correction.");
                task.State = "Superseded";
                var replacement = new WorkItem
                {
                    Title = task.Title, Scope = task.Scope + "\nCorrection: " + note, Acceptance = task.Acceptance,
                    Dependencies = task.Dependencies, Revision = Revision
                };
                Items.Add(replacement);
                foreach (var other in Items.Where(x => x.State == "Draft"))
                    other.Dependencies = other.Dependencies.Select(n => n == task.Id ? replacement.Id : n).ToArray();
                break;
            default: throw new DeliveryConflict("Unknown review action.");
        }
        Record("Review", $"{action} · {task.Title} {note}");
        Evaluate();
    }

    public void Evaluate()
    {
        var count = Items.Count(i => i.State is "Blocked" or "Superseded");
        if (count < 2 || Inbox.Count != 0) return;
        Inbox.Add(new($"Observed {count} blocked or superseded tasks.",
            "Compare their scopes and execution evidence. Add a preflight check for the repeated failure, then replay the affected cases.",
            DateTimeOffset.UtcNow));
    }
}

public sealed class DeliveryConflict(string message) : Exception(message);
