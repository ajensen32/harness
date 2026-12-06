using Mediator;
using Harness.Domain.Delivery;
using Harness.Application.Workspace;

namespace Harness.Application.Delivery.ClarifyQuestion;

public sealed class ClarifyQuestionCommandHandler(IDeliveryStore store, IAgentSessions agents) : ICommandHandler<ClarifyQuestionCommand, WorkspaceState>
{
    public async ValueTask<WorkspaceState> Handle(ClarifyQuestionCommand r, CancellationToken ct)
    {
        var state = await store.CurrentAsync(r.ProjectId, r.Version, ct);
        var board = state.Board;
        if (r.Action == "reopen")
        {
            board.ReopenProxyAnswer(r.QuestionId);
            return await store.SaveAsync(state, ct);
        }
        var index = board.Questions.FindIndex(q => q.Id == r.QuestionId && q.Answer == null);
        if (index < 0) throw new DeliveryConflict("This decision has already been resolved.");
        var question = board.Questions[index];
        if (r.Action is "defer" or "resume")
            board.Questions[index] = question with { Deferred = r.Action == "defer", Version = question.Version + 1 };
        else
        {
            if (question.RequestId is not Guid rid) throw new DeliveryConflict("Use chat for older questions.");
            var request = board.Request(rid);
            var result = await AI.DeveloperProxy.ProxyAgent.ExplainAsync(agents, state, request, question,
                r.Action == "verify", r.Note, ct);
            AI.Primary.PrimaryAgent.Clarify(board, question, result);
        }
        return await store.SaveAsync(state, ct);
    }
}
