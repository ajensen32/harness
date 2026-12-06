using Harness.Application.Delivery.AI.Primary;
using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed class DiscussProjectCommandHandler(IDeliveryStore store, IAgentSessions agents) : ICommandHandler<DiscussProjectCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(DiscussProjectCommand r, CancellationToken ct)
    {
        if (r.Mode == "Auto") return await new PrimaryAgent(store, agents).StartAsync(r, ct);
        var started = DateTimeOffset.UtcNow;
        r.Turn?.Report("phase", "Loading project context");
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        var board = state.Board;
        AgentBrief.CheckIdentity(board, r.Account);
        var plan = r.Plan || r.Mode == "Plan";
        var instructions = plan ? AgentBrief.Planning : r.Mode switch
        {
            "Improve" => AgentBrief.Improve,
            "Investigate" => AgentBrief.Discovery,
            _ => AgentBrief.Chat
        };
        if (plan)
            instructions += "\nIf an essential decision prevents planning, return the same plan JSON with tasks: [] and put a question form inside the summary string. For that string only:\n" + QuestionForms.Instructions;
        if (!plan && r.Mode != "Improve")
        {
            instructions += "\n" + QuestionForms.Instructions + """

                If the developer asks you to take a screenshot of a local running page, respond ONLY with
                SCREENSHOT: followed by the exact http or https loopback URL from the request with an explicit
                nonprivileged port. Never invent URLs. The developer confirms the capture in Harness.
                For a reviewed standalone HTML file, use the Work plan screenshot controls.
                """;
            if (board.Context?.Autonomy is "Shadow" or "Delegated")
                instructions += "\nInclude a recommendation string with evidence on each question. No approval is granted.";
        }
        var answer = await agents.RunAsync(new(r.Model, instructions + "\n" + AgentBrief.Context(state) + "\nRequest: " + r.Text,
            state.Project.LocalPath, r.ProjectId, r.Account, r.Files, r.Effort, r.Mode is "Ask" or "Investigate" || plan, plan, r.Turn), ct);
        if (board.Context?.Account is not { Length: > 0 })
            board.Configure((board.Context ?? new(state.Project.Name.Length > 0 ? state.Project.Name : state.Project.Repository, "", "", [])) with { Account = r.Account });
        board.History.Add(new("You", r.Text + string.Concat((r.Files ?? []).Select(f => "\nAttached · " + f.Name)), started));
        if (r.Turn != null) board.History.AddRange(r.Turn.Additions);
        var parsed = plan ? AgentBrief.Parse(answer) : null;
        if (parsed != null && !(parsed.Tasks.Length == 0 && parsed.Summary.TrimStart().StartsWith("QUESTION:", StringComparison.OrdinalIgnoreCase)))
        {
            r.Turn?.Report("phase", "Validating task dependencies and file scope");
            AgentBrief.Propose(state, parsed.Tasks);
            board.Record("Planner", parsed.Summary, r.Turn?.Trace, r.Model);
        }
        else
        {
            if (parsed != null) answer = parsed.Summary;
            var capture = answer.Trim().StartsWith("SCREENSHOT:", StringComparison.OrdinalIgnoreCase)
                ? answer.Trim()[11..].Trim() : null;
            if (capture != null && !PreviewUrl.Allowed(capture))
                throw new DeliveryConflict("Use a localhost preview URL with a port and no credentials or query string.");
            var ids = r.Mode == "Improve" || capture != null ? [] : QuestionForms.Parse(board, answer);
            board.History.Add(new(r.Mode == "Improve" ? "Improvement" : "Copilot",
                capture != null ? "Choose a viewport to capture this local preview." : ids.Length == 0 ? answer : ids.Length == 1 ? "One decision needed" : $"{ids.Length} decisions needed",
                DateTimeOffset.UtcNow, r.Turn?.Trace, r.Model, ids, capture, ResumeMode: ids.Length == 0 ? null : plan ? "Plan" : r.Mode));
        }
        r.Turn?.Report("phase", "Saving conversation");
        return await store.SaveAsync(state, ct);
    }
}
