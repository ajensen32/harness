using Harness.Domain.Delivery;
using Harness.Infrastructure.Persistence.Delivery;
using Harness.Application.Projects;
using Harness.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Harness.Infrastructure.Persistence.Projects;

public sealed class ProjectStore(HarnessDbContext db) : IProjectStore
{
    public async Task<bool> TryAddAsync(Project project, CancellationToken cancellationToken, DeliveryBoard? board = null)
    {
        db.Projects.Add(project);
        var row = board == null ? null : DeliveryStore.Snapshot(project.Id, 1, board);
        if (row != null) db.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_projects_repository_name" })
        {
            if (row != null) db.Entry(row).State = EntityState.Detached;
            db.Entry(project).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<IReadOnlyList<Project>> ListAsync(string search, CancellationToken cancellationToken) =>
        await db.Projects.AsNoTracking().Where(p => p.Repository.Contains(search) || p.Name.ToLower().Contains(search))
            .OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id).ToListAsync(cancellationToken);
}
