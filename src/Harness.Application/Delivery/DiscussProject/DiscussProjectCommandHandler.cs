using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.DiscussProject;

public sealed class DiscussProjectCommandHandler(IDeliveryStore store, IAgentSessions agents) : ICommandHandler<DiscussProjectCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(DiscussProjectCommand request, CancellationToken ct)
    {
        var state = await store.CurrentAsync(request.ProjectId, request.Version, ct);
        var context = AgentBrief.Context(state);
        var instructions = request.Plan ? AgentBrief.Planning : AgentBrief.Discovery;
        var prompt = instructions + "\n" + context + "\nNew request: " + request.Text;
        var answer = await agents.RunAsync(new(request.Provider, prompt, state.Project.Repository, state.Project.LocalPath, ProjectId: request.ProjectId),
            _ => Task.CompletedTask, ct);
        state.Board.Record("You", request.Text);
        if (request.Plan)
        {
            var plan = AgentBrief.Parse(answer.Text);
            state.Board.Propose(plan.Tasks);
            state.Board.Record("Planner", plan.Summary);
        }
        else state.Board.Record("Planner", answer.Text);
        return await store.SaveAsync(state, ct);
    }
}
