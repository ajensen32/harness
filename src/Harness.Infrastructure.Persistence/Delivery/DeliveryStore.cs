using Harness.Domain.Agents;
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

    private static readonly JsonSerializerOptions Compact = new(Options)
    {
        TypeInfoResolver = Options.TypeInfoResolver!.WithAddedModifier(type =>
        {
            if (type.Type != typeof(DeliveryBoard)) return;
            foreach (var property in type.Properties.Where(p => p.Name is "History" or "ImproverRuns"))
                property.ShouldSerialize = (_, _) => false;
        })
    };

    internal static DeliveryBoard Read(string? json) => json == null ? new() : JsonSerializer.Deserialize<DeliveryBoard>(json, Options)!;

    public async Task<WorkspaceState> LoadAsync(Guid id, CancellationToken ct)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new DeliveryConflict("Unknown project.");
        var row = await db.Set<BoardRow>().AsNoTracking().SingleOrDefaultAsync(x => x.ProjectId == id, ct);
        var board = Read(row?.Document);
        var records = await db.Set<WorkflowRecord>().AsNoTracking().Where(r => r.ProjectId == id)
            .OrderBy(r => r.Position).ToListAsync(ct);
        if (records.Count > 0)
        {
            // Version fence also protects the transition from inline history to the journal.
            var version = await db.Set<BoardRow>().AsNoTracking().Where(b => b.ProjectId == id).Select(b => b.Version).SingleAsync(ct);
            if (version != row?.Version) throw new DeliveryConflict("Project updated while loading. Refresh to continue.");
            foreach (var record in records)
            {
                if (record.Kind == "entry") board.History.Add(JsonSerializer.Deserialize<Entry>(record.Payload, Options)!);
                if (record.Kind == "review") board.ImproverRuns.Add(JsonSerializer.Deserialize<ImproverRun>(record.Payload, Options)!);
            }
        }
        return new(project, row?.Version ?? 0, board);
    }

    internal static BoardRow Snapshot(Guid projectId, long version, DeliveryBoard board, bool compact = false) => new()
    {
        ProjectId = projectId, Version = version,
        Document = JsonSerializer.Serialize(board, compact ? Compact : Options),
        BackgroundPending = board.ImproverRuns.Any(r => r.Status is "Queued" or "Running") ||
            (board.ImproverEnabled && board.ImproverAutomaticFrom is { } from && board.Requests.Any(r =>
                r.CompletedAt >= from && !board.ImproverRuns.Any(run => run.SourceRequestId == r.Id && run.SourceCompletedAt == r.CompletedAt))),
        Active = board.Items.Any(x => x.State is "Queued" or "Running" or "Remote") || board.Requests.Any(r => r.ClaimedAt != null || r.Status is "Continue" or "Planning" or "Amending" ||
                (board.Context?.Autonomy is "Delegated" or "Shadow" && r.Status is "Delivery" or "Questions") ||
                (r.Status == "Delivery" && board.Items.Any(t => t.RequestId == r.Id && t.State == "Accepted" && !t.Integrated)))
    };

    public async Task<WorkspaceState> SaveAsync(WorkspaceState state, CancellationToken ct)
    {
        state.Board.RefreshRequests();
        var id = state.Project.Id;
        var row = Snapshot(id, state.Version + 1, state.Board, true);
        // Append once. Inline records on legacy boards are moved on their first successful save.
        var count = await db.Set<WorkflowRecord>().CountAsync(r => r.ProjectId == id && r.Kind == "entry", ct);
        if (count > state.Board.History.Count) throw new DeliveryConflict("Refresh to see newer activity.");
        var records = new List<WorkflowRecord>();
        for (var i = count; i < state.Board.History.Count; i++)
            records.Add(new() { ProjectId = id, Kind = "entry", Position = i,
                Payload = JsonSerializer.Serialize(state.Board.History[i], Options) });
        var reviews = await db.Set<WorkflowRecord>().Where(r => r.ProjectId == id && r.Kind == "review")
            .OrderBy(r => r.Position).ToListAsync(ct);
        for (var i = 0; i < state.Board.ImproverRuns.Count; i++)
        {
            var payload = JsonSerializer.Serialize(state.Board.ImproverRuns[i], Options);
            if (i >= reviews.Count) records.Add(new() { ProjectId = id, Kind = "review", Position = i, Payload = payload });
            else if (!System.Text.Json.Nodes.JsonNode.DeepEquals(System.Text.Json.Nodes.JsonNode.Parse(reviews[i].Payload),
                System.Text.Json.Nodes.JsonNode.Parse(payload))) reviews[i].Payload = payload;
        }
        db.AddRange(records);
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
        finally
        {
            db.Entry(row).State = EntityState.Detached;
            foreach (var record in records.Concat(reviews)) db.Entry(record).State = EntityState.Detached;
        }
    }

    public async Task<IReadOnlyList<Guid>> ActiveAsync(CancellationToken ct) =>
        await db.Set<BoardRow>().AsNoTracking().Where(r => r.Active).Select(r => r.ProjectId).ToArrayAsync(ct);
}
