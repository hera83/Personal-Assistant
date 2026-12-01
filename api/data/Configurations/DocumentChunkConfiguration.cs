using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DocumentChunkConfiguration : IEntityTypeConfiguration<DocumentChunk>
{
    public void Configure(EntityTypeBuilder<DocumentChunk> builder)
    {
        builder.Property(x => x.Heading).HasMaxLength(300);
        builder.Property(x => x.Content).HasMaxLength(20_000);
        builder.HasOne(x => x.DocumentFile).WithMany().HasForeignKey(x => x.DocumentFileId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.DocumentFileId, x.Ordinal });
    }
}
