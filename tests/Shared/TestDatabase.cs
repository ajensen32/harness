using Harness.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

internal sealed class TestDatabase : IAsyncDisposable
{
    public string Connection { get; } = new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("HARNESS_TEST_DB")
        ?? throw new InvalidOperationException("Set HARNESS_TEST_DB for the PostgreSQL integration tests."))
    {
        Database = $"harness_test_{Guid.NewGuid():N}", Pooling = false
    }.ConnectionString;

    public HarnessDbContext Open() => new(new DbContextOptionsBuilder<HarnessDbContext>()
        .UseNpgsql(Connection).Options);

    public async ValueTask DisposeAsync()
    {
        await using var db = Open();
        await db.Database.EnsureDeletedAsync();
    }
}
