using Harness.Application.Workspace;
using System.Diagnostics;

namespace Harness.Infrastructure.Workspace.Tests;

public class LocalWorkspaceTests
{
    [Fact]
    public async Task DiscoverAndIsolateAnUnsavedCheckout()
    {
        var root = Directory.CreateTempSubdirectory("harness-git-");
        var repo = root.CreateSubdirectory("fixture").FullName;
        try
        {
            void Git(params string[] args)
            {
                var start = new ProcessStartInfo("git") { WorkingDirectory = repo, UseShellExecute = false };
                foreach (var arg in args) start.ArgumentList.Add(arg);
                using var process = Process.Start(start)!;
                process.WaitForExit();
                Assert.Equal(0, process.ExitCode);
            }

            Git("init", "-b", "main");
            Git("remote", "add", "origin", "git@github.com:sample/engine.git");
            File.WriteAllText(Path.Combine(repo, "note"), "initial");
            Git("add", "note");
            Git("-c", "user.email=test@example.invalid", "-c", "user.name=Test", "-c", "commit.gpgSign=false", "commit", "-m", "fixture");
            File.WriteAllText(Path.Combine(repo, "note"), "uncommitted");
            var service = new LocalWorkspace([root.FullName], Path.Combine(root.FullName, "trees"));
            var item = Assert.Single((await service.DiscoverAsync(null, false, default)).Checkouts);
            Assert.Equal("sample/engine", item.Repository);
            Assert.Equal("main", item.Branch);
            await Assert.ThrowsAsync<WorkspaceException>(() => service.CreateWorktreeAsync(repo, Guid.NewGuid(), "stale", default));
            var tree = await service.CreateWorktreeAsync(repo, Guid.NewGuid(), item.Revision!, default);
            Assert.Equal("initial", File.ReadAllText(Path.Combine(tree.Directory, "note")));
            File.WriteAllText(Path.Combine(tree.Directory, "note"), "changed");
            Assert.Contains("+changed", (await service.InspectChangesAsync(tree.Directory, tree.Revision, default)).Diff);
            Assert.Equal("uncommitted", File.ReadAllText(Path.Combine(repo, "note")));
            Assert.Null((await service.InspectAsync(root.FullName, default)).Revision);
            await Assert.ThrowsAsync<WorkspaceException>(() => service.InspectAsync("relative", default));
        }
        finally
        {
            foreach (var file in root.EnumerateFiles("*", SearchOption.AllDirectories)) file.IsReadOnly = false;
            root.Delete(true);
        }
    }
}
