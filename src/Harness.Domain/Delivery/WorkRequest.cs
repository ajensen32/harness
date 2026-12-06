using System.Text.RegularExpressions;

namespace Harness.Domain.Delivery;

public sealed record Requirement(string Id, string Text, string? Source = null);

public sealed class WorkRequest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Text { get; init; }
    public required string Model { get; init; }
    public required string Account { get; init; }
    public string? SourceKey { get; init; }
    public DateTimeOffset Created { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
    public string Status { get; set; } = "Working";
    public string? Summary { get; set; }
    public string? Error { get; set; }
    public List<Requirement> Requirements { get; init; } = [];
    public List<string> Corrections { get; init; } = [];
    public List<string> ContextSources { get; set; } = [];
    public int Calls { get; set; }
    // A model can omit half of a numbered brief and still fully cover its own inventory.
    public int ExpectedRequirements
    {
        get
        {
            var counts = Regex.Matches(Text, @"\b([1-9]\d{0,3})\s+(?:features|requirements)\b", RegexOptions.IgnoreCase)
                .Select(match => int.Parse(match.Groups[1].Value)).Distinct().ToArray();
            return counts.Length == 1 ? counts[0] : 0;
        }
    }
    public bool MissingInventory => Requirements.Count < ExpectedRequirements;
    public bool RetryAsPlan { get; set; }
    public int Batches { get; set; }
    public DateTimeOffset? ClaimedAt { get; set; }
    public Guid? TargetId { get; set; }
    public string? PendingNote { get; set; }
    public string[] Attachments { get; init; } = [];

    public void Complete(string status = "Completed")
    {
        Status = status;
        CompletedAt ??= DateTimeOffset.UtcNow;
    }

    public void Pause(string reason)
    {
        Status = "Needs attention";
        Error = reason;
        ClaimedAt = null;
    }
}
