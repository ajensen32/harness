namespace Harness.Domain.Delivery;

public sealed class WorkItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid? RequestId { get; init; }
    public Guid? PreviousId { get; internal set; }
    public int PlanVersion { get; internal set; } = 1;
    public string[] RequirementIds { get; init; } = [];
    public string? Approach { get; init; }
    public string? Risks { get; init; }
    public string? Rollback { get; init; }
    public string[] Changes { get; init; } = [];
    public string? Contracts { get; init; }
    public string[] Validation { get; init; } = [];
    public string[] FileActions { get; init; } = [];
    public string? SentBrief { get; set; }
    public string? ProxyNote { get; set; }
    public bool ProxyApproved { get; internal set; }
    public bool Stale { get; internal set; }
    public string? ReviewDisposition { get; set; }
    public required string Title { get; init; }
    public required string Scope { get; init; }
    public required string Acceptance { get; init; }
    public string? Repository { get; init; }
    public string[] Files { get; init; } = [];
    public string Exclusions { get; init; } = "";
    public int Revision { get; init; }
    public Guid[] Dependencies { get; set; } = [];
    public string State { get; internal set; } = "Draft";
    public string? Target { get; internal set; }
    public string? Model { get; internal set; }
    public string? Account { get; internal set; }
    public long RepositoryId { get; internal set; }
    public string? BaseRevision { get; internal set; }
    public string? BaseBranch { get; internal set; }
    public DateTimeOffset? ApprovedAt { get; internal set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; internal set; }
    public string? RemoteId { get; private set; }
    public string? Result { get; private set; }
    public string? Evidence { get; private set; }
    public string? Head { get; private set; }
    public bool Verified { get; private set; }
    public bool Integrated { get; private set; }
    public string? Review { get; private set; }
    public int? PullNumber { get; private set; }
    public DateTimeOffset? CheckedAt { get; private set; }
    public int? AttentionMinutes { get; internal set; }

    internal void Require(params string[] allowed)
    {
        if (!allowed.Contains(State)) throw new DeliveryConflict("Action unavailable while task is " + State + ".");
    }

    public void RecordAttention(int minutes)
    {
        Require("Accepted", "Cancelled", "Superseded");
        if (minutes is < 0 or > 100000) throw new DeliveryConflict("Enter valid active minutes.");
        AttentionMinutes = minutes;
    }

    public void Start()
    {
        Require("Queued");
        StartedAt = DateTimeOffset.UtcNow;
        State = "Running";
    }

    public void Attach(string id)
    {
        Require("Running");
        if (string.IsNullOrWhiteSpace(id)) throw new DeliveryConflict("Missing remote identifier.");
        RemoteId = id;
        State = "Remote";
    }

    public void Reconnect()
    {
        Require("Blocked");
        if (RemoteId == null || Account == null || Target != "copilot-cloud")
            throw new DeliveryConflict("No recoverable task identifier.");
        State = "Remote";
    }

    public void Progress(string result)
    {
        Require("Remote");
        Result = result;
        CheckedAt = DateTimeOffset.UtcNow;
    }

    public void Report(int pull, string head, string evidence, bool verified, bool integrated, string? review = null)
    {
        Require("Remote", "Review", "Accepted");
        if (PullNumber.HasValue && PullNumber != pull) throw new DeliveryConflict("This is a different pull request.");
        if (State == "Accepted" && head != Head) throw new DeliveryConflict("The accepted commit changed. Review a new plan.");
        if (head != Head) ReviewDisposition = null;
        Review = review ?? (head == Head ? Review : null);
        Head = head;
        PullNumber = pull;
        Verified = verified;
        Integrated = integrated;
        Evidence = evidence;
        CheckedAt = DateTimeOffset.UtcNow;
        Result = verified ? "Verification passed" : "Verification incomplete";
        if (State != "Accepted") State = "Review";
    }

    public void Block(string message)
    {
        Require("Running", "Remote", "Queued");
        Result = message;
        State = "Blocked";
    }
}
