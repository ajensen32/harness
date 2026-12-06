using System.Text.Json;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery.AI.Primary;

public sealed class PlanRevision(IAgentSessions agents)
{
    public async Task ReviseAsync(WorkspaceState state, WorkRequest request, ChatTurn turn, CancellationToken ct)
    {
        var task = state.Board.Find(request.TargetId ?? throw new DeliveryConflict("Missing revision target."));
        var answer = await agents.RunAsync(new(request.Model, AgentBrief.Planning +
            "\nRevise ONLY the target. Return exactly one task with no dependencies. Preserve its repository. Include approach, changes (array of strings), risks, contracts, validation commands, fileActions (one per file in order, create/edit/delete) and rollback.\n" +
            RequestContext.Build(state, request) + "\nTarget: " + JsonSerializer.Serialize(task) +
            "\nRequested correction: " + request.PendingNote + "\nReturn one JSON plan only. Use plain strings and arrays as specified.", state.Project.LocalPath, state.Project.Id,
            request.Account, Discovery: true, Structured: true, Turn: turn, ReadSources: request.Text, ExternalReads: state.Board.Context?.Policy?.ExternalReads ?? true,
            DatabaseReads: state.Board.Context?.Policy?.Allows("databaseRead") == true), ct);
        var plan = AgentBrief.Parse(answer);
        if (plan.Tasks.Length != 1 || plan.Tasks[0] == null) throw new DeliveryConflict("Expected one revised task.");
        var replacement = state.Board.Amend(task, plan.Tasks[0], request.PendingNote!);
        AgentBrief.Repository(state, replacement);
        state.Board.Track(request, "Planner", plan.Summary, turn.Trace);
        request.TargetId = null;
        request.PendingNote = null;
    }
}
