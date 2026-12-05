using Harness.Infrastructure.Persistence.Delivery;
using Harness.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace Harness.Infrastructure.Persistence;

public sealed class HarnessDbContext(DbContextOptions<HarnessDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var board = modelBuilder.Entity<BoardRow>();
        board.HasKey(x => x.ProjectId);
        board.Property(x => x.Document).HasColumnType("jsonb");
        board.Property(x => x.Version).IsConcurrencyToken();
        board.HasOne<Project>().WithOne().HasForeignKey<BoardRow>(x => x.ProjectId);
        var project = modelBuilder.Entity<Project>();
        project.Property(p => p.Repository).HasMaxLength(140);
        project.Property(p => p.Goal).HasMaxLength(Project.GoalLimit);
        project.HasIndex(p => p.Repository).IsUnique().HasDatabaseName("ux_projects_repository");
    }
}
