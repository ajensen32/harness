namespace Harness.Domain.Delivery;

public sealed record Improvement(string Reason, string Proposal, DateTimeOffset At,
    bool Dismissed = false, Guid[]? Sources = null)
{
    public static IEnumerable<Improvement> Suggest(IEnumerable<WorkItem> items, IEnumerable<Improvement> previous)
    {
        // A dismissed recommendation consumes its examples. A later pair can establish a new pattern.
        var used = previous.SelectMany(i => i.Sources ?? []).ToHashSet();
        var groups = items.Where(x => x.State is "Blocked" or "Superseded" && !used.Contains(x.Id))
            .GroupBy(x => (Target: x.Target ?? "planning", Pattern: Classify(x)));
        foreach (var group in groups)
        {
            var examples = group.ToArray();
            if (examples.Length < 2) continue;
            var reason = $"{group.Key.Target} · {examples.Length} {group.Key.Pattern}";
            var proposal = group.Key.Pattern switch
            {
                "empty results" => "Verify that a disposable worktree can be edited before starting implementation. " +
                    "Test a read-only folder and a writable folder. The first must stop before a model call and the second must pass.",
                "interrupted runs" => "Record the last completed step and provider identifier on interruption. " +
                    "Replay an interrupted job and verify that recovery presents its existing work without submitting a duplicate.",
                "revised tasks" => "Before approval, ask which requirement changed and save a concrete success and failure example. " +
                    "Replay the two drafts against those examples. The planner should identify the missing constraint before dispatch.",
                _ => "Compare the two blocked runs and identify their first shared failing step. " +
                    "Add a local check for that condition. Replay both failures and a successful control before enabling it."
            };
            yield return new(reason, proposal + " Revert the check if it blocks a known good case.",
                DateTimeOffset.UtcNow, Sources: examples.Select(x => x.Id).ToArray());
        }
    }

    private static string Classify(WorkItem item) => item switch
    {
        { State: "Superseded" } => "revised tasks",
        { Result: string s } when s.StartsWith("No worktree changes", StringComparison.Ordinal) => "empty results",
        { Result: string s } when s.StartsWith("Execution was interrupted", StringComparison.Ordinal) => "interrupted runs",
        _ => "blocked runs"
    };
}
