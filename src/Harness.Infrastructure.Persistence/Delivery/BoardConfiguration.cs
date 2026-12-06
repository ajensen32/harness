using Harness.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Harness.Infrastructure.Persistence.Delivery;

internal sealed class BoardConfiguration : IEntityTypeConfiguration<BoardRow>
{
    public void Configure(EntityTypeBuilder<BoardRow> board)
    {
        board.HasKey(x => x.ProjectId);
        board.Property(x => x.Document).HasColumnType("jsonb");
        board.Property(x => x.Version).IsConcurrencyToken();
        board.HasOne<Project>().WithOne().HasForeignKey<BoardRow>(x => x.ProjectId);
    }
}
