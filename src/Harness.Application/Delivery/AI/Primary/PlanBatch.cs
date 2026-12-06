using System.Text.Json;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery.AI.Primary;

public sealed record PlanBatch(string Summary, Requirement[]? Requirements, Proposal[] Tasks)
{
    internal const string Malformed = "Copilot returned an incomplete structured response. Retry the request.";
    public static T Read<T>(string json)
    {
        json = json.Trim();
        if (json.StartsWith("```json", StringComparison.OrdinalIgnoreCase) && json.EndsWith("```") && json.Length > 10)
            json = json[7..^3].Trim();
        try
        {
            if (json.Length <= 160000 && JsonSerializer.Deserialize<T>(json, JsonSerializerOptions.Web) is T value)
                return value;
        }
        catch (JsonException) { }
        throw new DeliveryConflict(Malformed);
    }

    public void Apply(WorkspaceState state, WorkRequest request, TurnStep[] trace)
    {
        var board = state.Board;
        if (string.IsNullOrWhiteSpace(Summary) || Tasks is not { Length: >= 1 and <= 12 } ||
            Tasks.Any(t => t == null || t.Files is not { Length: > 0 } ||
                t.Changes?.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > 800) == true))
            throw new DeliveryConflict("A batch must contain 1–12 tasks with exact file paths.");
        if (request.ExpectedRequirements > 200) throw new DeliveryConflict("Split the request into groups of up to 200 requirements.");
        if (request.Batches == 0 || request.MissingInventory)
        {
            var requirements = Requirements ?? [];
            if (requirements.Length == 0) throw new DeliveryConflict("The plan omitted its requirement inventory.");
            if (requirements.Length > 200 || requirements.Any(x => x == null || string.IsNullOrWhiteSpace(x.Id) ||
                x.Id.Length > 60 || string.IsNullOrWhiteSpace(x.Text) || x.Text.Length > 3000) ||
                requirements.Select(x => x.Id).Distinct().Count() != requirements.Length)
                throw new DeliveryConflict("Invalid or duplicated requirements. Refine the request.");
            foreach (var requirement in requirements)
            {
                var prior = request.Requirements.FirstOrDefault(r => r.Id == requirement.Id);
                if (prior != null && prior.Text != requirement.Text)
                    throw new DeliveryConflict("A later batch changed an existing requirement.");
                if (prior == null) request.Requirements.Add(requirement with { Source = "Request " + request.Id });
            }
            if (request.Requirements.Count > 200) throw new DeliveryConflict("Split the requirement inventory.");
        }
        var known = request.Requirements.Select(x => x.Id).ToHashSet();
        var covered = board.Items.Where(t => t.RequestId == request.Id).SelectMany(t => t.RequirementIds).ToHashSet();
        var batch = Tasks.Select((t, i) => t with
        {
            Repository = string.IsNullOrEmpty(t.Repository) ? state.Project.Repository : t.Repository,
            RequirementIds = t.RequirementIds is { Length: > 0 } ? t.RequirementIds :
                request.Batches == 0 && request.Requirements.Count == Tasks.Length ? [request.Requirements[i].Id] : []
        }).ToArray();
        if (batch.Any(t => t.RequirementIds!.Length == 0 || !t.RequirementIds.All(known.Contains)) ||
            !batch.SelectMany(t => t.RequirementIds!).Any(id => !covered.Contains(id)))
            throw new DeliveryConflict("The plan did not map new work to valid requirements.");
        board.Propose(batch, request.Id);
        foreach (var item in board.Items.TakeLast(batch.Length)) AgentBrief.Repository(state, item);
        request.Summary = Summary;
        request.Batches++;
        covered.UnionWith(batch.SelectMany(t => t.RequirementIds!));
        request.Status = !request.MissingInventory && covered.SetEquals(known) ? "Delivery" : "Planning";
        board.Track(request, "Planner", Summary + $"\n\n{covered.Count} of {Math.Max(known.Count, request.ExpectedRequirements)} requirements mapped · Batch {request.Batches}", trace);
    }
}
