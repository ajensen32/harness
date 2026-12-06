using System.Text.RegularExpressions;

namespace Harness.Infrastructure.Ai;

public static class WebReadScope
{
    public static bool Allows(string? sources, string url)
    {
        if (sources == null || !Uri.TryCreate(url, UriKind.Absolute, out var target) ||
            target.Scheme != Uri.UriSchemeHttps || !target.IsDefaultPort || target.IsLoopback ||
            target.HostNameType != UriHostNameType.Dns || target.UserInfo.Length > 0 || !target.Host.Contains('.') ||
            target.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)) return false;
        return Regex.Matches(sources, @"https://[^\s<>""']+", RegexOptions.IgnoreCase)
            .Any(link => Uri.TryCreate(link.Value.TrimEnd('.', ',', ')', ']', ';'), UriKind.Absolute, out var approved)
                && approved == target);
    }
}
