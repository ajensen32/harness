using System.Text.Json;
using Harness.Domain.Delivery;

namespace Harness.Application.Delivery;

public static class QuestionForms
{
    internal const string Malformed = "Copilot returned an invalid question form. Retry with a simpler request.";
    public const string Instructions = """
        When you need developer input, reply ONLY with QUESTION: followed by a JSON array of one to five fields.
        Example: QUESTION: [{"text":"Which layout?","kind":"single","options":["Compact","Comfortable"],"allowOther":true}]
        Use kind single for radio choices, multiple for checkboxes, confirm for yes/no, date, number or text.
        For single and multiple provide two to eight short distinct strings in options. Use allowOther for custom input.
        Never include Other as a named option. Only ask genuine decisions. Never request secrets or execution approval.
        For normal replies use Markdown without this prefix.
        """;

    private sealed record Field(string Text, string Kind, string[]? Options, bool AllowOther, JsonElement Recommendation,
        string? Context, string? Why, string? Impact, string? Category);

    private static string? Recommendation(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Array when value.GetArrayLength() <= 8 && value.EnumerateArray().All(x => x.ValueKind == JsonValueKind.String)
            => string.Join(", ", value.EnumerateArray().Select(x => x.GetString())),
        _ => throw new JsonException()
    };

    public static Guid[] Parse(DeliveryBoard board, string response, Guid? requestId = null)
    {
        var raw = response.Trim();
        if (!raw.StartsWith("QUESTION:", StringComparison.OrdinalIgnoreCase))
        {
            if (raw.Length is > 1 and <= 500 && raw.EndsWith('?') && !raw.Contains('\n'))
                return [board.Ask(raw, null, requestId: requestId)];
            return [];
        }
        raw = raw[9..].Trim();
        if (raw.StartsWith("```json", StringComparison.OrdinalIgnoreCase) && raw.EndsWith("```") && raw.Length >= 10)
            raw = raw[7..^3].Trim();
        if (!raw.StartsWith('[') && !raw.StartsWith('{'))
        {
            var parts = raw.Split("RECOMMENDATION:", 2, StringSplitOptions.TrimEntries);
            return [board.Ask(parts[0], parts.Length == 2 ? parts[1] : null, requestId: requestId)];
        }
        var questions = board.Questions.Count;
        var history = board.History.Count;
        try
        {
            var fields = JsonSerializer.Deserialize<Field[]>(raw.StartsWith('{') ? "[" + raw + "]" : raw, JsonSerializerOptions.Web);
            if (fields is { Length: >= 1 and <= 5 } && fields.All(f => f != null))
                return fields.Select(f =>
                {
                    var options = f.Options?.Where(x => !string.Equals(x?.Trim(), "Other", StringComparison.OrdinalIgnoreCase)).ToArray();
                    var id = board.Ask(f.Text, Recommendation(f.Recommendation), f.Kind ?? "text", options,
                        f.AllowOther || options?.Length != f.Options?.Length, requestId);
                    board.Questions[^1] = board.Questions[^1] with
                    {
                        Context = f.Context, Why = f.Why, Impact = f.Impact, Category = f.Category ?? "business"
                    };
                    return id;
                }).ToArray();
        }
        catch (Exception e) when (e is JsonException or DeliveryConflict)
        {
            board.Questions.RemoveRange(questions, board.Questions.Count - questions);
            board.History.RemoveRange(history, board.History.Count - history);
        }
        throw new DeliveryConflict(Malformed);
    }
}
