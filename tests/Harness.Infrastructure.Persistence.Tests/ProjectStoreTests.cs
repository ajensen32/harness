using Harness.Domain.Projects;
using Harness.Infrastructure.Persistence.Projects;
using Microsoft.EntityFrameworkCore;

namespace Harness.Infrastructure.Persistence.Tests;

public class ProjectStoreTests
{
    [Fact]
    public async Task MigrationAndIndexProtectConcurrentRegistrations()
    {
        await using var database = new TestDatabase();
        await using var db = database.Open();
        await db.Database.MigrateAsync();
        Assert.False(db.Database.HasPendingModelChanges());

        async Task<bool> Add(string slug)
        {
            await using var writer = database.Open();
            return await new ProjectStore(writer).TryAddAsync(Project.Register(slug, "Goal"), default);
        }

        var outcomes = await Task.WhenAll(Add("Acme/Tool"), Add("acme/tool"));
        Assert.Single(outcomes, added => added);
        Assert.Equal("acme/tool", (await db.Projects.AsNoTracking().SingleAsync()).Repository);
        Assert.Empty(await new ProjectStore(db).ListAsync("missing", default));
    }
}
