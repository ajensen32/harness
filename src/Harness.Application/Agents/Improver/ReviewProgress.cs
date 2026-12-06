using Harness.Domain.Agents;
using Harness.Domain.Delivery;

namespace Harness.Application.Agents.Improver;

public sealed record ReviewPulse(Guid RunId, ImproverEvent[] Steps, long Characters);

// Publish observable milestones and output size only. A partial model response is unvalidated data.
public sealed class ReviewProgress(Guid runId)
{
    private readonly List<ImproverEvent> steps = [];
    private long characters;

    public void Record(string summary)
    {
        lock (steps) steps.Add(new(Guid.NewGuid(), DateTimeOffset.UtcNow, "Review", summary));
    }

    public void Observe(TurnStep step)
    {
        lock (steps)
        {
            if (step.Kind == "delta")
            {
                if (characters == 0) Record("Receiving the assessment from Copilot");
                characters += step.Text.Length;
            }
            else if (step.Kind == "phase" && step.Text == "Waiting for Copilot")
                Record("Sent the review to Copilot");
        }
    }

    public ReviewPulse Snapshot()
    {
        lock (steps) return new(runId, steps.ToArray(), characters);
    }
}
