namespace Harness.Infrastructure.Workspace.Tests;

public class RepositoryRootsTests
{
    [Fact]
    public void FindsBothConventionalRootsRegardlessOfCase()
    {
        var home = Directory.CreateTempSubdirectory();
        try
        {
            var first = home.CreateSubdirectory("Repos");
            var second = home.CreateSubdirectory(Path.Combine("source", "repos"));
            home.CreateSubdirectory("repositories");
            Assert.Equal([first.FullName, second.FullName], LocalWorkspace.RepositoryRoots(home.FullName));
        }
        finally { home.Delete(true); }
    }
}
