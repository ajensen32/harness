using System.Text.Json;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery.AI.Primary;

public static class RequestContext
{
    // Always include the original and the relevant decisions. Recent chat is supplemental.
    public static string Build(WorkspaceState state, WorkRequest request)
    {
        var b = state.Board;
        var own = b.Questions.Where(q => q.RequestId == request.Id).ToArray();
        var shared = b.Decisions.Except(b.Questions.Where(q => q.RequestId != null)
            .Select(q => q.Text + "\n" + q.Answer)).ToArray();
        var terms = request.Text.Split([' ', '\n', '.', ',', ':'], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 4).Distinct(StringComparer.OrdinalIgnoreCase).Take(60).ToArray();
        var related = b.Requests.Where(r => r.Id != request.Id && r.Requirements.Count > 0)
            .Select(r => new { Request = r, Score = terms.Count(t => r.Requirements.Any(x => x.Text.Contains(t, StringComparison.OrdinalIgnoreCase))) })
            .OrderByDescending(x => x.Score).ThenByDescending(x => x.Request.Created).Take(3).Select(x => x.Request).ToArray();
        var tasks = b.Items.Where(t => t.RequestId == request.Id && t.State != "Superseded").ToArray();
        var recent = new List<object>();
        int remaining = 12000;
        foreach (var entry in b.History.AsEnumerable().Reverse().Where(e => e.RequestId != request.Id &&
            e.Role is "You" or "Copilot" or "Planner" or "Decision"))
        {
            if (entry.Text.Length > remaining) break;
            recent.Add(new { entry.Role, entry.Text });
            remaining -= entry.Text.Length;
        }
        recent.Reverse();
        request.ContextSources = ["Original request · " + request.Id, "Project goal, linked repositories, skills and knowledge",
            $"{shared.Length} shared decisions · {own.Length} request questions · {tasks.Length} plans",
            $"{recent.Count} recent messages within 12,000 characters. Older messages omitted.",
            .. related.Select(r => $"Related requirements · {r.Id}"),
            .. request.Attachments.Select(f => "Original attachment · " + f + " · first turn only")];
        var json = JsonSerializer.Serialize(new
        {
            state.Project.Goal, Repository = state.Project.LocalOnly ? null : state.Project.Repository,
            b.Context, SharedDecisions = shared, Recent = recent,
            Related = related.Select(r => new { r.Id, r.Summary, r.Requirements,
                Decisions = b.Questions.Where(q => q.RequestId == r.Id && q.Answer != null).Select(q => new { q.Text, q.Answer }) }),
            OriginalRequest = request.Text, request.Corrections, request.Requirements,
            Questions = own, Work = tasks.Select(t => new { t.Id, t.Title, t.State, t.RequirementIds, t.Repository }),
            OpenDecisions = b.Questions.Where(q => q.Answer == null && q.RequestId != request.Id)
                .Select(q => new { q.Id, q.Text, q.Context, q.Why, q.Recommendation }),
            CurrentPlans = b.Items.Where(t => t.State is "Draft" or "Blocked" or "Review")
                .Select(t => new { t.Id, t.Title, t.Repository })
        });
        if (json.Length > 180000) throw new DeliveryConflict("This context is too large. Narrow the request or split the project.");
        return json;
    }
}
