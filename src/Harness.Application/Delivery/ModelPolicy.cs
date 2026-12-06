namespace Harness.Application.Delivery;

public static class ModelPolicy
{
    public static bool Supported(string? model) => model is { Length: > 0 and <= 100 } &&
        (model.StartsWith("claude-", StringComparison.Ordinal) || model.StartsWith("gemini-", StringComparison.Ordinal) ||
         model.StartsWith("mai-code-", StringComparison.Ordinal)) &&
        model.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');
}
