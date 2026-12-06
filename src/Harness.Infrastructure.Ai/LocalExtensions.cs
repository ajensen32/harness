namespace Harness.Infrastructure.Ai;

internal static class LocalExtensions
{
    public static string[] SkillDirectories(string? repo)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new[] { Path.Combine(home, ".agents", "skills"), Path.Combine(home, ".copilot", "skills"),
            repo == null ? "" : Path.Combine(repo, ".agents", "skills"),
            repo == null ? "" : Path.Combine(repo, ".github", "skills") }.Where(Directory.Exists).ToArray();
    }

    public static string[] Skills(string? repo) => SkillDirectories(repo)
        .SelectMany(dir => Directory.EnumerateFiles(dir, "SKILL.md", new EnumerationOptions
        {
            IgnoreInaccessible = true, RecurseSubdirectories = true, MaxRecursionDepth = 3,
            AttributesToSkip = FileAttributes.ReparsePoint
        })).Select(path => Path.GetFileName(Path.GetDirectoryName(path))!).Distinct().Order().ToArray();
}
