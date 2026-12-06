using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed class DiscussProjectCommandHandler(IDeliveryStore store, IAgentSessions agents) : ICommandHandler<DiscussProjectCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(DiscussProjectCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        var board = state.Board;
        AgentBrief.CheckIdentity(board, r.Account);
        var plan = r.Plan || r.Mode == "Plan";
        var instructions = plan ? AgentBrief.Planning : r.Mode == "Improve" ? AgentBrief.Improve : AgentBrief.Discovery;
        if (!plan && board.Context?.Autonomy is "Shadow" or "Delegated")
            instructions += "\nWhen asking a question, put your proposed answer and evidence after a new line starting RECOMMENDATION:. This never grants approval.";
        var answer = await agents.RunAsync(new(r.Model, instructions + "\n" + AgentBrief.Context(state) + "\nRequest: " + r.Text,
            state.Project.LocalPath, r.ProjectId, r.Account, r.Files, r.Effort, r.Mode is "Investigate" or "Plan" || plan, plan), ct);
        if (board.Context?.Account is not { Length: > 0 })
            board.Configure((board.Context ?? new(state.Project.Name.Length > 0 ? state.Project.Name : state.Project.Repository, "", "", [])) with { Account = r.Account });
        board.Record("You", r.Text + string.Concat((r.Files ?? []).Select(f => "\nAttached · " + f.Name)));
        if (plan)
        {
            var parsed = AgentBrief.Parse(answer);
            AgentBrief.Propose(state, parsed.Tasks);
            board.Record("Planner", parsed.Summary);
        }
        else
        {
            var question = answer.StartsWith("QUESTION:", StringComparison.OrdinalIgnoreCase);
            if (question)
            {
                var parts = answer[9..].Split("RECOMMENDATION:", 2, StringSplitOptions.TrimEntries);
                board.Ask(parts[0], parts.Length > 1 ? parts[1] : null);
            }
            board.Record(r.Mode == "Improve" ? "Improvement" : "Copilot", question ? answer[9..].Trim() : answer);
        }
        return await store.SaveAsync(state, ct);
    }
}
