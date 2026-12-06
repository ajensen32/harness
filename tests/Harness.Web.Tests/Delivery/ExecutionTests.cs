using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Harness.Web.Tests.Delivery;

public class ExecutionTests
{
    [Fact]
    public async Task SharedRepositoryProjectsKeepDistinctContextAndRejectUnsafeInputs()
    {
        await using var database = new TestDatabase();
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Harness", database.Connection));
        using var client = host.CreateClient();
        async Task<Guid> Create(string name)
        {
            var created = await client.PostAsJsonAsync("/api/projects", new {repository="example/app",goal="Goal",name});
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }
        var projectId = await Create("App one");
        var other = await Create("App two");
        var context = new { name="One", account="test", knowledge="private-rule", repositories=new[]{new{repository="demo/shared",role="K8s",folder="one"}} };
        var saved = await client.PostAsJsonAsync("/api/delivery/context",new{projectId,version=0,context});
        Assert.Equal(HttpStatusCode.OK,saved.StatusCode);
        Assert.DoesNotContain("private-rule",await client.GetStringAsync("/api/delivery/"+other));
        var overview = await client.GetStringAsync("/api/delivery/overview");
        Assert.Contains("App two",overview);
        Assert.DoesNotContain("private-rule",overview);
        var chat = new {projectId,version=1,account="test",text="Plan",model="auto"};
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsJsonAsync("/api/delivery/chat",chat)).StatusCode);
        var task = new {title="Change",scope="One",acceptance="Verify",dependsOn=Array.Empty<int>(),repository="demo/shared",files=new[]{"two/test"}};
        var plan = await client.PostAsJsonAsync("/api/delivery/plans",new{projectId,version=1,tasks=new[]{task}});
        Assert.Equal(HttpStatusCode.Conflict,plan.StatusCode);
        var approval = new {projectId, version=1,itemId=Guid.NewGuid(),target="manual",model="claude-haiku-4.5",account="test"};
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsJsonAsync("/api/delivery/approve",approval)).StatusCode);
    }
}
