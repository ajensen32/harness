using Harness.Application.Delivery;
using Microsoft.EntityFrameworkCore;

namespace Harness.Infrastructure.Persistence.Delivery;

public sealed class OverviewStore(HarnessDbContext db) : IOverviewStore
{
    public async Task<IReadOnlyList<BackgroundProject>> BackgroundAsync(CancellationToken ct) =>
        await (from row in db.Set<BoardRow>().AsNoTracking()
               join project in db.Projects on row.ProjectId equals project.Id
               where row.BackgroundPending
               orderby project.CreatedAt
               select new BackgroundProject(project.Id, project.Name == "" ? project.Repository : project.Name)).ToListAsync(ct);

    public async Task<IReadOnlyList<ProjectOverview>> ListAsync(bool completed, CancellationToken ct)
    {
        var rows = await (from project in db.Projects.AsNoTracking()
                          join row in db.Set<BoardRow>().AsNoTracking() on project.Id equals row.ProjectId into matches
                          from row in matches.DefaultIfEmpty()
                          orderby project.CreatedAt descending
                          select new { project.Id, project.Name, project.Repository, Document = row == null ? null : row.Document }).ToListAsync(ct);
        return rows.Select(row =>
        {
            var b = DeliveryStore.Read(row.Document);
            var attempts = b.Items.Where(t => t.State is "Accepted" or "Cancelled" or "Superseded").ToArray();
            return new ProjectOverview(row.Id, b.Context?.Name ?? (row.Name.Length > 0 ? row.Name : row.Repository), b.Context?.Account,
                b.Questions.Count(q => q.Answer == null), b.Inbox.Count(i => !i.Dismissed),
                attempts.Count(i => i.State == "Accepted"), attempts.Sum(i => i.AttentionMinutes ?? 0),
                attempts.Count(i => i.AttentionMinutes.HasValue), attempts.Length,
                b.Items.Where(t => completed || t.State is not ("Accepted" or "Cancelled" or "Superseded"))
                    .Select(t => new OverviewTask(t.Id, t.Title, t.State, t.Repository ?? row.Repository, t.StartedAt, t.Model)).ToArray(),
                b.Questions.Where(q => q.Answer == null).Select(q => q.Id).ToArray(),
                b.Requests.Where(r => r.Status == "Needs attention").Select(r => r.Error ?? "Review request").ToArray(),
                b.ImproverFindings.Count(f => !f.Dismissed && f.FixRequestId == null));
        }).ToArray();
    }
}
