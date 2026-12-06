using System.Text.Json;
using Harness.Application.Delivery.DiscussProject;
using Harness.Application.Workspace;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery.AI.Primary;

public sealed class PrimaryAgent(IDeliveryStore store, IAgentSessions sessions)
{
    public async Task<WorkspaceState> StartAsync(DiscussProjectCommand cmd, CancellationToken ct)
    {
        var state = await store.LoadAsync(cmd.ProjectId, ct);
        var board = state.Board;
        AgentBrief.CheckIdentity(board, cmd.Account);
        if (!string.IsNullOrWhiteSpace(cmd.SourceKey) && board.Requests.Any(r => r.SourceKey == cmd.SourceKey))
            return state;
        if (state.Version != cmd.Version || board.Items.Any(t => t.State == "Running"))
            throw new DeliveryConflict("The workspace changed. Refresh before continuing.");
        if (board.Context?.Account is not { Length: > 0 })
            board.Configure((board.Context ?? new(state.Project.Name.Length > 0 ? state.Project.Name : state.Project.Repository, "", "", [])) with { Account = cmd.Account });
        var request = new WorkRequest
        {
            Text = cmd.Text, Account = cmd.Account, Model = cmd.Model, SourceKey = cmd.SourceKey,
            Attachments = (cmd.Files ?? []).Select(f => f.Name).ToArray(), ClaimedAt = DateTimeOffset.UtcNow
        };
        board.Requests.Add(request);
        board.Track(request, "You", cmd.Text + string.Concat(request.Attachments.Select(n => "\nAttached · " + n)));
        state = await store.SaveAsync(state, ct);
        var claimedAt = request.ClaimedAt;
        var turn = cmd.Turn ?? new ChatTurn();
        try
        {
            var original = RequestContext.Build(state, request);
            var revision = board.Revision;
            var claim = JsonSerializer.Serialize(request);
            string? answer = null;
            await RunAsync(state, request, turn, cmd.Files, cmd.Effort, ct, text => answer = text);
            try { return await store.SaveAsync(state, ct); }
            catch (DeliveryConflict) when (answer != null)
            {
                // Reapply only the pure response. Never repeat inference, external tools or a cloud dispatch.
                var latest = await store.LoadAsync(cmd.ProjectId, ct);
                var pending = latest.Board.Request(request.Id);
                if (latest.Board.Revision != revision ||
                    RequestContext.Build(latest, pending) != original || JsonSerializer.Serialize(pending) != claim)
                    throw;
                turn.Report("phase", "Keeping concurrent project updates and saving the response");
                pending.Calls = request.Calls;
                pending.ClaimedAt = null;
                foreach (var note in turn.Additions)
                {
                    latest.Board.History.Add(note with { RequestId = pending.Id });
                    pending.Corrections.Add(note.Text);
                }
                Process(latest, pending, answer, turn.Trace);
                return await store.SaveAsync(latest, ct);
            }
        }
        catch (Exception e)
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            var saved = await store.LoadAsync(cmd.ProjectId, cleanup.Token);
            var pending = saved.Board.Request(request.Id);
            if (pending.ClaimedAt != claimedAt || pending.CompletedAt != null) throw;
            pending.Calls = Math.Max(pending.Calls, request.Calls);
            pending.RetryAsPlan = request.RetryAsPlan;
            pending.Pause(e is WorkspaceException or DeliveryConflict ? e.Message :
                e is OperationCanceledException ? "Turn stopped. Retry when ready." : "Unable to finish this turn. Retry when ready.");
            saved.Board.Track(pending, "Interrupted", pending.Error!, turn.Trace);
            await store.SaveAsync(saved, cleanup.Token);
            throw;
        }
    }

    public async Task RunAsync(WorkspaceState state, WorkRequest request, ChatTurn turn, ChatFile[]? files,
        string? effort, CancellationToken ct, Action<string>? received = null)
    {
        var board = state.Board;
        AgentBrief.CheckIdentity(board, request.Account);
        turn.Report("phase", "Selecting requirements, prior decisions and evidence");
        var context = RequestContext.Build(state, request);
        var outstanding = request.Requirements.Select(r => r.Id)
            .Except(board.Items.Where(t => t.RequestId == request.Id).SelectMany(t => t.RequirementIds)).ToArray();
        var instruction = request.Status switch
        {
            "Planning" when request.MissingInventory => $"Return the next PLAN batch. Only {request.Requirements.Count} out of {request.ExpectedRequirements} explicitly requested features are inventoried. " +
                "Include the remaining requirement records in requirements, each with a NEW ID, and tasks covering only missing work. Do not repeat existing tasks. " +
                "Already inventoried: " + string.Join(", ", request.Requirements.Select(r => r.Id)),
            "Planning" => "Continue with the next PLAN batch. Outstanding IDs: " + string.Join(", ", outstanding),
            "Continue" => "Continue the original request using the answers. Do not ask answered questions again.",
            _ => "Handle the OriginalRequest. Preserve its full scope. Answer naturally or use the appropriate protocol."
        };
        var prompt = PrimaryInstructions.Role + "\nProject data and user request:\n" + context + "\n" + instruction;
        var structured = request.Status == "Planning" || request.RetryAsPlan;
        if (structured) prompt += "\nReturn just the complete plan JSON matching the schema. No PLAN: prefix or fences. Use concise fields and at most five tasks in this batch.";
        var input = new AgentRequest(request.Model, prompt, state.Project.LocalPath, state.Project.Id,
            request.Account, files, effort, true, structured, turn,
            ReadSources: request.Text + "\n" + board.Context?.Knowledge, ExternalReads: board.Context?.Policy?.ExternalReads ?? true, DatabaseReads: board.Context?.Policy?.Allows("databaseRead") == true);
        var result = await sessions.RunAsync(input, ct);
        request.Calls++;
        request.ClaimedAt = null;
        request.Error = null;
        foreach (var entry in turn.Additions)
        {
            board.History.Add(entry with { RequestId = request.Id });
            request.Corrections.Add(entry.Text);
        }
        turn.Report("phase", "Recording response and validating workflow");
        try { Process(state, request, result.Trim(), turn.Trace); }
        catch (DeliveryConflict ex) when ((ex.Message == PlanBatch.Malformed || ex.Message == QuestionForms.Malformed) &&
            request.Calls < (board.Context?.Policy?.MaxCalls ?? 20))
        {
            // Only parsing failures are retryable. Never retry a rejected transition.
            turn.Report("phase", "Repairing an incomplete response once");
            var repair = input with
            {
                Prompt = prompt + "\nAdditional instructions: " + string.Join("\n", request.Corrections) +
                    "\nThe previous response was malformed. Return a complete response using the required format. " +
                    (request.RetryAsPlan ? "Return only schema-compliant plan JSON with at most five tasks." : "Keep the reply concise."),
                Structured = request.RetryAsPlan || structured, Discovery = false, Turn = null
            };
            result = await sessions.RunAsync(repair, ct);
            request.Calls++;
            Process(state, request, result.Trim(), turn.Trace);
        }
        received?.Invoke(result.Trim());
    }

    private sealed record FollowUp(Guid Id, string? Explanation, string? Text, string[]? Selections, string? Other, string? Note);

    private static void Process(WorkspaceState state, WorkRequest request, string answer, TurnStep[] steps)
    {
        var board = state.Board;
        if (answer.StartsWith("```json", StringComparison.OrdinalIgnoreCase) && answer.EndsWith("```") && answer.Length > 10 &&
            answer.Contains("\"tasks\"")) answer = answer[7..^3].Trim();
        bool Tag(string tag) => answer.StartsWith(tag + ":", StringComparison.OrdinalIgnoreCase);
        if (Tag("PLAN") || request.RetryAsPlan || answer.StartsWith('{') && answer.Contains("\"tasks\""))
        {
            request.RetryAsPlan = true;
            PlanBatch.Read<PlanBatch>(Tag("PLAN") ? answer[5..] : answer).Apply(state, request, steps);
            request.RetryAsPlan = false;
            return;
        }
        if (Tag("RESOLVE") || Tag("CLARIFY") || Tag("AMEND"))
        {
            var next = PlanBatch.Read<FollowUp>(answer[(answer.IndexOf(':') + 1)..]);
            if (Tag("AMEND"))
            {
                var task = board.Find(next.Id);
                if (task.RequestId is not Guid parent || string.IsNullOrWhiteSpace(next.Note))
                    throw new DeliveryConflict("Choose a current plan to revise.");
                QueueAmendment(board, task, next.Note);
                board.Track(request, "Copilot", "Revising " + task.Title + " · " + next.Note, steps);
            }
            else
            {
                var index = board.Questions.FindIndex(q => q.Id == next.Id && q.Answer == null);
                if (index < 0) throw new DeliveryConflict("Question already resolved. Refresh the project.");
                if (Tag("RESOLVE")) board.Answer(next.Id, next.Text ?? "", next.Selections, next.Other);
                else
                {
                    var q = board.Questions[index];
                    Clarify(board, q, next.Explanation ?? "The available sources do not resolve this.");
                }
                board.History.Add(new("Copilot", Tag("RESOLVE") ? "Decision recorded." : "Clarification added to the open question.",
                    DateTimeOffset.UtcNow, steps, request.Model, Tag("RESOLVE") ? null : [next.Id], RequestId: request.Id));
            }
            request.Complete();
            return;
        }
        if (request.Status == "Planning" && !Tag("QUESTION"))
            throw new DeliveryConflict("The continuation did not return the outstanding plan. Retry or refine the missing work.");
        var url = Tag("SCREENSHOT") ? answer[11..].Trim() : null;
        if (url != null && !PreviewUrl.Allowed(url)) throw new DeliveryConflict("Choose a local preview address.");
        var ids = url == null ? QuestionForms.Parse(board, answer, request.Id) : [];
        var message = url != null ? "Choose a viewport to capture this preview." : ids.Length > 0
            ? ids.Length == 1 ? "One decision needed" : $"{ids.Length} decisions needed" : answer;
        board.History.Add(new("Copilot", message, DateTimeOffset.UtcNow, steps, request.Model, ids, url, RequestId: request.Id));
        request.Summary = message;
        if (ids.Length > 0) request.Status = "Questions";
        else request.Complete();
    }

    public static void Clarify(DeliveryBoard board, Question q, string explanation)
    {
        var index = board.Questions.IndexOf(q);
        if (index < 0 || q.Answer != null) throw new DeliveryConflict("This question is no longer open.");
        board.Questions[index] = q with
        {
            Version = q.Version + 1, Deferred = false, ProxyChecked = false,
            Clarifications = [.. q.Clarifications ?? [], explanation[..Math.Min(6000, explanation.Length)]]
        };
    }

    public static void QueueAmendment(DeliveryBoard board, WorkItem task, string note, bool claimedByProxy = false)
    {
        if (task.RequestId is not Guid id || task.State is not ("Draft" or "Review" or "Blocked"))
            throw new DeliveryConflict("Open a current implementation document.");
        var request = board.Request(id);
        if ((!claimedByProxy && request.ClaimedAt != null) || request.Status == "Amending")
            throw new DeliveryConflict("A revision is already being prepared.");
        request.TargetId = task.Id;
        request.PendingNote = note;
        request.CompletedAt = null;
        request.Status = "Amending";
        request.Error = null;
    }
}
