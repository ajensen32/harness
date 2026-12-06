namespace Harness.Application.Delivery;

public static class PreviewUrl
{
    public static bool Allowed(string? text) => text is { Length: > 0 and <= 500 } &&
        Uri.TryCreate(text, UriKind.Absolute, out var url) &&
        url.Scheme is "http" or "https" && url.Host is "127.0.0.1" or "localhost" or "[::1]" &&
        url.UserInfo == "" && url.Query == "" && url.Fragment == "" && url.Port >= 1024 &&
        !text.Any(char.IsControl);
}
