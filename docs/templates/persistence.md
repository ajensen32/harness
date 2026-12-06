# Add a storage operation

Begin at the caller. If an existing aggregate owns the invariant, extend its store. For a new read model use a focused query port, as in [IOverviewStore](../../src/Harness.Application/Delivery/IOverviewStore.cs) and [OverviewStore](../../src/Harness.Infrastructure.Persistence/Delivery/OverviewStore.cs). Keep IQueryable, DbContext, migrations and Npgsql exceptions in infrastructure.

The following template illustrates a new area. Replace the names with the capability and add only files the operation needs.

```text
Harness.Application/Reports/IReportStore.cs
Harness.Infrastructure.Persistence/Reports/ReportRow.cs
Harness.Infrastructure.Persistence/Reports/ReportConfiguration.cs
Harness.Infrastructure.Persistence/Reports/ReportStore.cs
Harness.Infrastructure.Persistence.Tests/Reports/ReportStoreTests.cs
```

**Contract and adapter** live in separate assemblies.

```csharp
public interface IReportStore
{
    Task<string?> FindTitleAsync(Guid id, CancellationToken ct);
}

internal sealed class ReportStore(HarnessDbContext db) : IReportStore
{
    public Task<string?> FindTitleAsync(Guid id, CancellationToken ct) =>
        db.Set<ReportRow>().AsNoTracking().Where(r => r.Id == id)
            .Select(r => r.Title).SingleOrDefaultAsync(ct);
}
```

**Configuration** uses the context's assembly discovery. Keep the row and configuration in separate files.

```csharp
internal sealed class ReportRow
{
    public Guid Id { get; init; }
    public required string Title { get; init; }
    public long Version { get; init; }
}

internal sealed class ReportConfiguration : IEntityTypeConfiguration<ReportRow>
{
    public void Configure(EntityTypeBuilder<ReportRow> row)
    {
        row.HasKey(x => x.Id);
        row.Property(x => x.Title).HasMaxLength(180).IsRequired();
        row.Property(x => x.Version).IsConcurrencyToken();
    }
}
```

Register the scoped port and adapter in [PersistenceSetup](../../src/Harness.Infrastructure.Persistence/PersistenceSetup.cs). Configure lengths, nullability, stable indexes, ownership and deletion semantics. Check original versions on updates. Translate only the intended constraint. Test concurrency in independent contexts.

With the local connection from [development](../development.md) use the following commands.

```powershell
dotnet ef migrations add ReportTitles --project src/Harness.Infrastructure.Persistence --startup-project src/Harness.Web
dotnet ef migrations script --project src/Harness.Infrastructure.Persistence --startup-project src/Harness.Web
dotnet test tests/Harness.Infrastructure.Persistence.Tests --no-restore
```

Read the generated SQL and model snapshot. Exercise an empty database and a populated previous schema. Document backfill, downtime, data loss risk and restore strategy. Never downgrade a valued database as a test.
