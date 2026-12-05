using System.Net;
using System.Net.Http.Json;
using Harness.Application.Projects;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Harness.Web.Tests;

public class ProjectsApiTests
{
    [Fact]
    public async Task RegistrationIsValidatedAndPersistsAcrossRequests()
    {
        await using var database = new TestDatabase();
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting("ConnectionStrings:Harness", database.Connection));
        using var client = host.CreateClient();
        var unknown = await client.PostAsync("/api/runtime/unknown/check", null);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        const string path = "/api/projects";
        var invalid = await client.PostAsJsonAsync(path, new { repository = "x", goal = "" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("application/problem+json", invalid.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Repository", await invalid.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?search=" + new string('a', 141))).StatusCode);

        var data = new { repository = "Owner/Tool", goal = "Faster builds" };
        var created = await client.PostAsJsonAsync(path, data);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, data)).StatusCode);
        var result = Assert.Single((await client.GetFromJsonAsync<ProjectSummary[]>(path + "?search=TOOL"))!);
        Assert.Equal("owner/tool", result.Repository);
        await using var db = database.Open();
        Assert.Equal(result.Id, (await db.Projects.SingleAsync(p => p.Goal == data.goal)).Id);
    }
}
