using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Harness.Application.Delivery;
using Harness.Domain.Delivery;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Harness.Infrastructure.Persistence.Delivery;

internal sealed class BoardRow
{
    public Guid ProjectId { get; init; }
    public long Version { get; set; }
    public required string Document { get; set; }
    public bool Active { get; set; }
}

public sealed class DeliveryStore(HarnessDbContext db) : IDeliveryStore
{
    // Only the database serializer can restore nonpublic transition state.
    private static readonly JsonSerializerOptions Options = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                type =>
                {
                    if (type.Type != typeof(WorkItem)) return;
                    foreach (var property in type.Properties)
                        property.Set ??= type.Type.GetProperty(property.Name)!.SetValue;
                }
            }
        }
    };

    public async Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new DeliveryConflict("Unknown project.");
        var row = await db.Set<BoardRow>().AsNoTracking().SingleOrDefaultAsync(x => x.ProjectId == id, ct);
        return new(project, row?.Version ?? 0,
            row == null ? new() : JsonSerializer.Deserialize<DeliveryBoard>(row.Document, Options)!);
    }

    public async Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct)
    {
        var row = new BoardRow
        {
            ProjectId = state.Project.Id, Version = state.Version + 1,
            Document = JsonSerializer.Serialize(state.Board, Options),
            Active = state.Board.Items.Any(x => x.State is "Queued" or "Running" or "Remote")
        };
        if (state.Version == 0) db.Add(row);
        else
        {
            db.Update(row);
            db.Entry(row).Property(x => x.Version).OriginalValue = state.Version;
        }
        try
        {
            await db.SaveChangesAsync(ct);
            return state with { Version = row.Version };
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException ||
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DeliveryConflict("Another operation updated this project. Refresh to see it.");
        }
        finally { db.Entry(row).State = EntityState.Detached; }
    }

    public async Task<IReadOnlyList<Guid>> ActiveAsync(CancellationToken ct) =>
        await db.Set<BoardRow>().AsNoTracking().Where(r => r.Active).Select(r => r.ProjectId).ToArrayAsync(ct);
}
