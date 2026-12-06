namespace Harness.Domain.Agents;

public sealed class ImproverFinding
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid RunId { get; init; }
    public Guid SourceRequestId { get; init; }
    public string Title { get; init; } = "";
    public string Expected { get; init; } = "";
    public string Observed { get; init; } = "";
    public string[] EvidenceIds { get; init; } = [];
    public string Impact { get; init; } = "";
    public string LikelyCause { get; init; } = "";
    public string Uncertainty { get; init; } = "";
    public string SmallestFix { get; init; } = "";
    public string Target { get; init; } = "";
    public string Reproduction { get; init; } = "";
    public string SuccessfulControl { get; init; } = "";
    public string ImprovementMeasure { get; init; } = "";
    public string Rollback { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    [System.Text.Json.Serialization.JsonInclude]
    public bool Dismissed { get; private set; }
    [System.Text.Json.Serialization.JsonInclude]
    public Guid? FixProjectId { get; private set; }
    [System.Text.Json.Serialization.JsonInclude]
    public Guid? FixRequestId { get; private set; }

    public void LinkFix(Guid projectId, Guid requestId)
    {
        if (FixRequestId is { } existing && existing != requestId)
            throw new InvalidOperationException("This finding already has a linked repair request.");
        FixProjectId = projectId;
        FixRequestId = requestId;
    }

    public void Dismiss() => Dismissed = true;
}
