using System.Net;
using System.Net.Http.Json;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Harness.Application.Delivery;
using Microsoft.Extensions.DependencyInjection;

namespace Harness.Web.Tests.Delivery;

public class ExecutionTests
{
    [Fact]
    public async Task ApprovalCreatesOneIsolatedTreeAndAllowsHumanReview()
    {
        await using var database = new TestDatabase();
        var root = Directory.CreateTempSubdirectory("harness-test-");
        var repo = root.CreateSubdirectory("repo");
        try
        {
            void Git(string command)
            {
                using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = repo.FullName })!;
                process.WaitForExit();
                Assert.Equal(0, process.ExitCode);
            }
            Git("init -b main");
            Git("-c user.name=Test -c user.email=test@example.invalid -c commit.gpgSign=false commit --allow-empty -m start");
            await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseSetting("ConnectionStrings:Harness", database.Connection);
                b.UseSetting("Harness:Worktrees", Path.Combine(root.FullName, "trees"));
            });
            using var client = host.CreateClient();
            var create = await client.PostAsJsonAsync("/api/projects", new { repository = "", localPath = repo.FullName, goal = "Goal" });
            var projectId = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            var task = new { title = "Improve", scope = "Add a file", acceptance = "Check its content", dependsOn = Array.Empty<int>() };
            var plan = await client.PostAsJsonAsync("/api/delivery/plans", new { projectId, version = 0, tasks = new[] { task } });
            var itemId = (await plan.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("board").GetProperty("items")[0].GetProperty("id").GetGuid();
            async Task<HttpStatusCode> Approve(string target) => (await client.PostAsJsonAsync("/api/delivery/approve",
                new { projectId, version = 1, itemId, target })).StatusCode;
            Assert.Equal(HttpStatusCode.Conflict, await Approve("copilot-cloud"));
            Assert.Equal(HttpStatusCode.OK, await Approve("manual"));
            Assert.Equal(HttpStatusCode.Conflict, await Approve("manual"));
            await using var scope = host.Services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<IDeliveryStore>();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            WorkspaceState state;
            do
            {
                await Task.Delay(200, timeout.Token);
                state = await store.LoadAsync(projectId, timeout.Token);
            } while (state.Board.Find(itemId).State != "Review");
            var tree = state.Board.Find(itemId).Worktree!;
            Assert.StartsWith(root.FullName, tree);
            Assert.NotEqual(repo.FullName, tree);
            File.WriteAllText(Path.Combine(tree, "test.txt"), "fixture");
            var check = await client.PostAsJsonAsync("/api/delivery/inspect", new { projectId, state.Version, itemId });
            Assert.Contains("test.txt", await check.Content.ReadAsStringAsync());
            var review = await client.PostAsJsonAsync("/api/delivery/review", new { projectId, version = state.Version + 1, itemId, action = "accept" });
            Assert.Equal(HttpStatusCode.OK, review.StatusCode);
            Assert.Equal("Accepted", (await store.LoadAsync(projectId, default)).Board.Find(itemId).State);
            Assert.False(File.Exists(Path.Combine(repo.FullName, "test.txt")));
        }
        finally
        {
            foreach (var file in root.EnumerateFiles("*", SearchOption.AllDirectories)) file.IsReadOnly = false;
            root.Delete(true);
        }
    }
}
