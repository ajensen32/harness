namespace Harness.Domain.Agents;

public sealed class ImproverRun
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Trigger { get; init; } = "Manual";
    public Guid SourceRequestId { get; init; }
    public DateTimeOffset? SourceCompletedAt { get; init; }
    public Guid? ParentRunId { get; init; }
    public string Model { get; init; } = "claude-haiku-4.5";
    [System.Text.Json.Serialization.JsonInclude]
    public string Status { get; private set; } = "Queued";
    public DateTimeOffset QueuedAt { get; init; } = DateTimeOffset.UtcNow;
    [System.Text.Json.Serialization.JsonInclude]
    public DateTimeOffset? StartedAt { get; private set; }
    [System.Text.Json.Serialization.JsonInclude]
    public DateTimeOffset? CompletedAt { get; private set; }
    [System.Text.Json.Serialization.JsonInclude]
    public int? DurationMs { get; private set; }
    [System.Text.Json.Serialization.JsonInclude]
    public string InputSnapshot { get; private set; } = "";
    [System.Text.Json.Serialization.JsonInclude]
    public ImproverEvent[] Timeline { get; private set; } = [];
    [System.Text.Json.Serialization.JsonInclude]
    public ImproverReport? Report { get; private set; }
    [System.Text.Json.Serialization.JsonInclude]
    public Guid[] FindingIds { get; private set; } = [];
    [System.Text.Json.Serialization.JsonInclude]
    public string? Failure { get; private set; }

    [System.Text.Json.Serialization.JsonInclude]
    public ImproverEvent[] Trace { get; private set; } = [];
    [System.Text.Json.Serialization.JsonInclude]
    public ReviewAssessment? Assessment { get; private set; }

    public void SaveProgress(ImproverEvent[] trace, ReviewAssessment? assessment = null)
    {
        Require("Running");
        Trace = trace;
        Assessment = assessment;
    }

    public void Start(string inputSnapshot, IEnumerable<ImproverEvent> timeline)
    {
        Require("Queued");
        Status = "Running";
        StartedAt = DateTimeOffset.UtcNow;
        InputSnapshot = inputSnapshot;
        Timeline = timeline.ToArray();
    }

    public void Complete(ImproverReport? report, Guid[] findings)
    {
        Require("Running");
        Report = report;
        FindingIds = findings;
        Status = findings.Length == 0 ? "No findings" : "Findings";
        Finish();
    }

    public void Fail(string safeFailure)
    {
        Require("Running");
        Failure = safeFailure;
        Status = "Failed";
        Finish();
    }

    public void Cancel()
    {
        Require("Queued", "Running");
        Status = "Cancelled";
        Finish();
    }

    public void RequeueInterrupted()
    {
        Require("Running");
        Status = "Failed";
        Failure = "The host stopped before this review finished. Retry is available.";
        Finish();
    }

    private void Finish()
    {
        CompletedAt = DateTimeOffset.UtcNow;
        DurationMs = StartedAt is { } start ? Math.Max(0, (int)(CompletedAt.Value - start).TotalMilliseconds) : null;
    }

    private void Require(params string[] allowed)
    {
        if (!allowed.Contains(Status, StringComparer.Ordinal))
            throw new InvalidOperationException($"Improver run is {Status}; transition is unavailable.");
    }
}

public sealed record ImproverEvent(Guid Id, DateTimeOffset At, string Kind, string Summary);

public sealed record ImproverReport(
    string ExpectedWorkflow,
    string ObservedBehavior,
    string Impact,
    string LikelyCause,
    string Uncertainty,
    string SmallestFix,
    string Reproduction,
    string SuccessfulControl,
    string ImprovementMeasure,
    string Rollback);

public sealed record ReviewAssessment(string Checked, string Rationale, string Limitations, string[] EvidenceIds);
