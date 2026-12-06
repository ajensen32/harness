using System.Globalization;

namespace Harness.Domain.Delivery;

public sealed record Question(Guid Id, string Text, DateTimeOffset Created, string? Answer = null,
    string? Recommendation = null, bool Automatic = false, int? AnswerRevision = null,
    string Kind = "text", string[]? Options = null, bool AllowOther = false,
    Guid? RequestId = null, string? Context = null, string? Why = null, string? Impact = null,
    string Category = "business", bool ProxyChecked = false, string? ProxyNote = null,
    bool Deferred = false, string[]? Clarifications = null, int Version = 1)
{
    public string Resolve(string text, string[]? selections, string? other)
    {
        var choices = selections ?? [];
        var additional = other?.Trim();
        var value = text.Trim();
        if (Kind is "single" or "multiple" or "confirm")
        {
            var count = choices.Length + (string.IsNullOrEmpty(additional) ? 0 : 1);
            if (value.Length != 0 || count == 0 || count > 1 && Kind != "multiple" ||
                choices.Distinct().Count() != choices.Length || choices.Any(s => !(Options ?? []).Contains(s)) ||
                !string.IsNullOrEmpty(additional) && !AllowOther)
                throw new DeliveryConflict("Select a valid answer from the current question.");
            value = string.Join("; ", string.IsNullOrEmpty(additional) ? choices : choices.Append(additional));
        }
        else if (choices.Length != 0 || !string.IsNullOrEmpty(additional) ||
            Kind == "number" && !decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out _) ||
            Kind == "date" && !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new DeliveryConflict("Enter a valid value for this question.");
        if (value.Length is 0 or > 2000) throw new DeliveryConflict("Use an answer between 1 and 2,000 characters.");
        return value;
    }
}
