using System.Net;
using System.Net.Http.Json;
using Harness.Application.Delivery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Harness.Web.Tests.Delivery;

public class PermissionTests
{
    [Fact]
    public async Task GrantsAreBoundToOneLiveRequestAndProject()
    {
        await using var database = new TestDatabase();
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Harness", database.Connection));
        using var client = host.CreateClient();
        var approvals = host.Services.GetRequiredService<ToolApprovals>();
        var project = Guid.NewGuid();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var answer = approvals.AskAsync(project, "copilot", "dotnet test", timeout.Token);
        const string route = "/api/delivery/permissions";
        var list = await client.GetFromJsonAsync<ToolRequest[]>($"{route}/{project}");
        var id = Assert.Single(list!).Id;
        Assert.Empty((await client.GetFromJsonAsync<ToolRequest[]>($"{route}/{Guid.NewGuid()}"))!);
        async Task<HttpStatusCode> Post(Guid projectId, bool allow) => (await client.PostAsJsonAsync(route,
            new { projectId, requestId = id, allow })).StatusCode;
        Assert.Equal(HttpStatusCode.BadRequest, await Post(Guid.Empty, true));
        Assert.Equal(HttpStatusCode.Conflict, await Post(Guid.NewGuid(), true));
        Assert.False(answer.IsCompleted);
        Assert.Equal(HttpStatusCode.OK, await Post(project, true));
        Assert.True(await answer);
        Assert.Equal(HttpStatusCode.Conflict, await Post(project, true));
        var reject = approvals.AskAsync(project, "copilot-cloud", "read file", timeout.Token);
        id = Assert.Single(approvals.List(project)).Id;
        Assert.Equal(HttpStatusCode.OK, await Post(project, false));
        Assert.False(await reject);
        var cancelled = approvals.AskAsync(project, "copilot", "cancelled", timeout.Token);
        await timeout.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.Empty(approvals.List(project));
    }
}
