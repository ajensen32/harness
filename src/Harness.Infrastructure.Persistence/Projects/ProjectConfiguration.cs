using Harness.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harness.Infrastructure.Persistence.Projects;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> project)
    {
        project.Property(p => p.Repository).HasMaxLength(140);
        project.Property(p => p.Name).HasMaxLength(100).HasDefaultValue("");
        project.Property(p => p.Goal).HasMaxLength(Project.GoalLimit);
        project.HasIndex(p => new { p.Repository, p.Name }).IsUnique().HasDatabaseName("ux_projects_repository_name");
    }
}
