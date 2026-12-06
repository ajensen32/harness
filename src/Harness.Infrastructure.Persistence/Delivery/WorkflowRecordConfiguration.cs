using Harness.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harness.Infrastructure.Persistence.Delivery;

internal sealed class WorkflowRecordConfiguration : IEntityTypeConfiguration<WorkflowRecord>
{
    public void Configure(EntityTypeBuilder<WorkflowRecord> record)
    {
        record.HasKey(r => new { r.ProjectId, r.Kind, r.Position });
        record.Property(r => r.Payload).HasColumnType("jsonb");
        record.HasOne<Project>().WithMany().HasForeignKey(r => r.ProjectId);
    }
}
