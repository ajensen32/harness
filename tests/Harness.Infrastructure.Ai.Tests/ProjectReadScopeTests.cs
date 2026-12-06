using Harness.Infrastructure.Ai;

namespace Harness.Infrastructure.Ai.Tests;

public class ProjectReadScopeTests
{
    [Fact]
    public void OnlyExistingProjectFilesCanFallBackToTheRequestedPath()
    {
        var root = Directory.CreateTempSubdirectory("harness-scope-");
        var project = root.CreateSubdirectory("project");
        try
        {
            foreach (var name in new[] { "sample.txt", ".ENV", ".env.local", "private.pem" })
                File.WriteAllText(Path.Combine(project.FullName, name), "fixture");
            File.WriteAllText(Path.Combine(root.FullName, "outside.txt"), "fixture");
            Assert.True(ProjectReadScope.Allows(project.FullName, "sample.txt"));
            Assert.True(ProjectReadScope.Allows(project.FullName, Path.Combine(project.FullName, "sample.txt")));
            foreach (var name in new[] { "../outside.txt", ".ENV", ".env.local", "private.pem", "missing" })
                Assert.False(ProjectReadScope.Allows(project.FullName, name));
            Assert.False(ProjectReadScope.Allows(null, "sample.txt"));
        }
        finally { root.Delete(true); }
    }
}
