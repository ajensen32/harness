using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Harness.Application.Delivery;
using Harness.Domain.Delivery;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Harness.Infrastructure.Persistence.Delivery;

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

    internal static DeliveryBoard Read(string? json) => json == null ? new() : JsonSerializer.Deserialize<DeliveryBoard>(json, Options)!;

    public async Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new DeliveryConflict("Unknown project.");
        var row = await db.Set<BoardRow>().AsNoTracking().SingleOrDefaultAsync(x => x.ProjectId == id, ct);
        return new(project, row?.Version ?? 0,
            Read(row?.Document));
    }

    internal static BoardRow Snapshot(Guid projectId, long version, DeliveryBoard board) => new()
    {
        ProjectId = projectId, Version = version,
        Document = JsonSerializer.Serialize(board, Options),
        Active = board.Items.Any(x => x.State is "Queued" or "Running" or "Remote")
    };

    public async Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct)
    {
        var row = Snapshot(state.Project.Id, state.Version + 1, state.Board);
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
