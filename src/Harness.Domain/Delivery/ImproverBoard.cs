using Harness.Domain.Agents;

namespace Harness.Domain.Delivery;

public sealed partial class DeliveryBoard
{
    [System.Text.Json.Serialization.JsonInclude]
    public bool ImproverEnabled { get; private set; }
    [System.Text.Json.Serialization.JsonInclude]
    public string ImproverModel { get; private set; } = "claude-haiku-4.5";
    [System.Text.Json.Serialization.JsonInclude]
    public DateTimeOffset? ImproverAutomaticFrom { get; private set; }
    public List<ImproverRun> ImproverRuns { get; init; } = [];
    public List<ImproverFinding> ImproverFindings { get; init; } = [];

    public void ConfigureImprover(bool enabled, string model)
    {
        if (string.IsNullOrWhiteSpace(model) || model.Length > 100 ||
            !(model.StartsWith("claude-", StringComparison.Ordinal) || model.StartsWith("gemini-", StringComparison.Ordinal) ||
              model.StartsWith("mai-code-", StringComparison.Ordinal)) ||
            model.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '-' or '_')))
            throw new DeliveryConflict("Choose a supported Copilot model for background reviews.");
        if (enabled && !ImproverEnabled) ImproverAutomaticFrom = DateTimeOffset.UtcNow;
        if (!enabled) ImproverAutomaticFrom = null;
        ImproverEnabled = enabled;
        ImproverModel = model;
    }

    public ImproverRun QueueImprover(Guid requestId, DateTimeOffset? completedAt, string trigger, Guid? parentRunId = null)
    {
        if (trigger == "Terminal" && !ImproverEnabled)
            throw new DeliveryConflict("Enable the Improver in this project before automatic reviews.");
        if (trigger == "Terminal" && ImproverRuns.Any(r => r.SourceRequestId == requestId && r.SourceCompletedAt == completedAt))
            return ImproverRuns.Last(r => r.SourceRequestId == requestId && r.SourceCompletedAt == completedAt);
        var run = new ImproverRun { SourceRequestId = requestId, SourceCompletedAt = completedAt,
            Trigger = trigger, ParentRunId = parentRunId, Model = ImproverModel };
        ImproverRuns.Add(run);
        return run;
    }
}
