namespace Harness.Domain.Delivery;

public sealed class DeliveryBoard
{
    [System.Text.Json.Serialization.JsonInclude]
    public ProjectContext? Context { get; private set; }
    public List<Question> Questions { get; init; } = [];

    public void Configure(ProjectContext context)
    {
        context.Validate();
        if (Context?.Account.Length > 0 && !string.Equals(Context.Account, context.Account, StringComparison.OrdinalIgnoreCase))
            throw new DeliveryConflict("This project is already bound to another GitHub identity.");
        if ((Context?.Knowledge ?? "") != context.Knowledge ||
            !(Context?.Repositories ?? []).SequenceEqual(context.Repositories) ||
            !(Context?.Skills ?? []).SequenceEqual(context.Skills ?? []))
            Invalidate();
        Context = context;
        Record("Settings", $"Project updated · {context.Name} · {context.Autonomy}");
    }

    public Guid Ask(string text, string? recommendation, string kind = "text", string[]? options = null, bool allowOther = false)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500 || recommendation?.Length > 1000 ||
            kind is not ("single" or "multiple" or "confirm" or "date" or "number" or "text"))
            throw new DeliveryConflict("Invalid question. Ask Copilot to rephrase.");
        options = kind switch { "confirm" => ["Yes", "No"], "single" or "multiple" => options, _ => null };
        allowOther &= kind is "single" or "multiple";
        if (kind is "single" or "multiple" && (options is not { Length: >= 2 and <= 8 } ||
            options.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 180 || x.Trim().Equals("Other", StringComparison.OrdinalIgnoreCase)) ||
            options.Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Length))
            throw new DeliveryConflict("Expected two to eight distinct choices.");
        var id = Guid.NewGuid();
        var prior = Questions.LastOrDefault(q => q.Text == text && q.Kind == kind && (q.Options ?? []).SequenceEqual(options ?? []) && q.AllowOther == allowOther && q.Answer != null && !q.Automatic && q.AnswerRevision == Revision);
        var reuse = Context is { Autonomy: "Delegated", ReuseAnswers: true, Paused: false } &&
            prior != null && Decisions.LastOrDefault() == text + "\n" + prior.Answer;
        Questions.Add(new(id, text, DateTimeOffset.UtcNow, reuse ? prior!.Answer : null, recommendation, reuse, null, kind, options, allowOther));
        if (reuse) Record("Handled automatically", text + "\n" + prior!.Answer);
        return id;
    }

    public void Answer(Guid id, string answer, string[]? selections = null, string? other = null)
    {
        var index = Questions.FindIndex(q => q.Id == id && q.Answer == null);
        if (index < 0) throw new DeliveryConflict("Question already answered or unavailable.");
        answer = Questions[index].Resolve(answer, selections, other);
        Decide(Questions[index].Text + "\n" + answer);
        Questions[index] = Questions[index] with { Answer = answer, AnswerRevision = Revision };
    }

    private void Invalidate()
    {
        Revision++;
        foreach (var item in Items.Where(x => x.State is "Draft" or "Queued")) item.State = "Superseded";
    }

    public List<Entry> History { get; init; } = [];
    public List<string> Decisions { get; init; } = [];
    public List<WorkItem> Items { get; init; } = [];
    public List<Improvement> Inbox { get; init; } = [];
    public int Revision { get; set; }

    public void Record(string role, string text, TurnStep[]? steps = null, string? model = null) =>
        History.Add(new(role, text.Trim(), DateTimeOffset.UtcNow, steps, model));

    public void Decide(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new DeliveryConflict("A decision needs text.");
        Decisions.Add(text.Trim());
        Invalidate();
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
                task.Files?.Length > 80 || task.Files?.Any(p => !ProjectContext.SafePath(p)) == true || task.Exclusions?.Length > 2000 ||
                task.DependsOn == null || task.DependsOn.Any(n => n < 1 || n > batch.Count))
                throw new DeliveryConflict("Each task needs a title, scope, acceptance check and only earlier dependencies.");
            batch.Add(new WorkItem
            {
                Title = task.Title, Scope = task.Scope, Acceptance = task.Acceptance, Revision = Revision,
                Repository = task.Repository, Files = task.Files ?? [], Exclusions = task.Exclusions ?? "",
                Dependencies = task.DependsOn.Distinct().Select(n => batch[n - 1].Id).ToArray()
            });
        }
        Items.AddRange(batch);
    }

    public WorkItem Find(Guid id) => Items.SingleOrDefault(x => x.Id == id)
        ?? throw new DeliveryConflict("Unknown work item.");

    public void Approve(Guid id, string model, string account, long repositoryId, string revision, string branch)
    {
        var task = Find(id);
        task.Require("Draft");
        if (Context?.Paused == true || task.Revision != Revision || task.Dependencies.Any(x => !Find(x).Integrated || Find(x).State != "Accepted"))
            throw new DeliveryConflict("Check pause, current decisions and integrated prerequisites.");
        if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(model) || repositoryId <= 0 ||
            string.IsNullOrWhiteSpace(revision) || string.IsNullOrWhiteSpace(branch) || task.Files.Length == 0)
            throw new DeliveryConflict("Approval requires an identity, model, commit, branch and file list.");
        task.Target = "copilot-cloud";
        task.Model = model;
        task.Account = account;
        task.RepositoryId = repositoryId;
        task.BaseRevision = revision;
        task.BaseBranch = branch;
        task.State = "Queued";
        task.ApprovedAt = DateTimeOffset.UtcNow;
        Record("Approval", $"{task.Title} · {model} · {revision}");
    }

    public void Review(Guid id, string action, string? note, int? minutes = null)
    {
        var task = Find(id);
        task.AttentionMinutes = minutes ?? task.AttentionMinutes;
        switch (action)
        {
            case "accept":
                task.Require("Review");
                if (!task.Verified || task.Head == null) throw new DeliveryConflict("Verify the pull request and required checks first.");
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
                    Dependencies = task.Dependencies, Revision = Revision, Files = task.Files, Repository = task.Repository, Exclusions = task.Exclusions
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

    public void Evaluate() => Inbox.AddRange(Improvement.Suggest(Items, Inbox).ToArray());
}

public sealed class DeliveryConflict(string message) : Exception(message);
