namespace Harness.Infrastructure.Ai;

public static class ProjectReadScope
{
    // Some SDK runtimes omit ResolvedPath. In that case authorize only an existing, literal
    // path under the approved working directory, walking each component to reject links.
    public static bool Allows(string? directory, string? path)
    {
        if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(path) ||
            !Path.IsPathFullyQualified(directory) || path.Contains('\0')) return false;
        try
        {
            var full = Path.GetFullPath(path, directory);
            var relative = Path.GetRelativePath(directory, full);
            if (Path.IsPathRooted(relative) || relative.Contains(':') || !Path.Exists(full)) return false;
            var current = directory;
            foreach (var part in relative.Split(Path.DirectorySeparatorChar))
            {
                var name = part.ToLowerInvariant();
                if (name is ".." or ".git" or ".env" or ".ssh" or ".aws" or ".azure" or ".npmrc" or ".netrc" ||
                    name.StartsWith(".env.") || name.EndsWith(".pem") || name.EndsWith(".key") || name.EndsWith(".pfx"))
                    return false;
                current = Path.Combine(current, part);
                if (File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint)) return false;
            }
            return true;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }
}
