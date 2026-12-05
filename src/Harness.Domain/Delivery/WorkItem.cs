namespace Harness.Domain.Delivery;

public sealed class WorkItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Title { get; init; }
    public required string Scope { get; init; }
    public required string Acceptance { get; init; }
    public int Revision { get; init; }
    public Guid[] Dependencies { get; set; } = [];
    public string State { get; internal set; } = "Draft";
    public string? Target { get; internal set; }
    public string? BaseRevision { get; internal set; }
    public string? BaseBranch { get; internal set; }
    public string? Environment { get; internal set; }
    public DateTimeOffset? ApprovedAt { get; internal set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; internal set; }
    public string? Worktree { get; private set; }
    public string? Branch { get; private set; }
    public string? RemoteId { get; private set; }
    public string? Result { get; private set; }
    public string? Evidence { get; private set; }
    public int? PullNumber { get; private set; }

    internal void Require(params string[] allowed)
    {
        if (!allowed.Contains(State)) throw new DeliveryConflict($"Action unavailable while task is {State}.");
    }

    public void Start()
    {
        Require("Queued");
        StartedAt = DateTimeOffset.UtcNow;
        State = "Running";
    }

    public void Attach(string? path, string? branch, string? remote)
    {
        Require("Running");
        Worktree = path;
        Branch = branch;
        RemoteId = remote;
    }

    public void Report(string result, string? evidence = null, int? pull = null, bool pending = false)
    {
        Require("Running", "Remote", "Review", "Blocked");
        Result = result;
        Evidence = evidence;
        PullNumber = pull ?? PullNumber;
        State = pending ? "Remote" : "Review";
    }

    public void Block(string message)
    {
        Require("Running", "Remote");
        Result = message;
        State = "Blocked";
    }
}
