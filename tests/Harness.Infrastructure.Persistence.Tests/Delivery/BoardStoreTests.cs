using Harness.Domain.Projects;
using Harness.Domain.Delivery;
using Harness.Infrastructure.Persistence.Delivery;
using Microsoft.EntityFrameworkCore;

namespace Harness.Infrastructure.Persistence.Tests.Delivery;

public class BoardStoreTests
{
    [Fact]
    public async Task RestartRestoresApprovalsAndRejectsStaleSaves()
    {
        await using var database = new TestDatabase();
        await using var db = database.Open();
        await db.Database.MigrateAsync();
        var project = Project.Register("example/one", "Test");
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        var store = new DeliveryStore(db);
        var first = await store.LoadAsync(project.Id, default);
        first.Board.Configure(new("App", "user", "rules", [new("example/shared","Deployment","apps/one")]));
        first.Board.Propose([new("Change", "One operation", "Run tests", [], Files: ["file"])]);
        var item = first.Board.Items.Single();
        first.Board.Approve(item.Id, "claude-haiku-4.5", "user", 2, "base", "main");
        var saved = await store.SaveAsync(first, default);
        await Assert.ThrowsAsync<DeliveryConflict>(() => store.SaveAsync(first, default));
        await using var other = database.Open();
        var restarted = new DeliveryStore(other);
        Assert.Contains(project.Id, await restarted.ActiveAsync(default));
        var loaded = await restarted.LoadAsync(project.Id, default);
        var work = loaded.Board.Find(item.Id);
        Assert.Equal("Queued", work.State);
        Assert.Equal("copilot-cloud", work.Target);
        work.Start();
        work.Attach("remote-id");
        Assert.Equal("apps/one", loaded.Board.Context!.Repositories.Single().Folder);
        await restarted.SaveAsync(loaded, default);
        await Assert.ThrowsAsync<DeliveryConflict>(() => store.SaveAsync(saved, default));
        var current = (await store.LoadAsync(project.Id, default)).Board.Find(item.Id);
        Assert.Equal("Remote", current.State);
        Assert.Equal("remote-id", current.RemoteId);
    }
}
