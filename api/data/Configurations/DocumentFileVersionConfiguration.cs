using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DocumentFileVersionConfiguration : IEntityTypeConfiguration<DocumentFileVersion>
{
    public void Configure(EntityTypeBuilder<DocumentFileVersion> builder)
    {
        builder.Property(x => x.RelativePath).HasMaxLength(300);
        builder.Property(x => x.ContentType).HasMaxLength(150);
        builder.Property(x => x.ContentSource).HasConversion<string>().HasMaxLength(20);
        builder.HasOne(x => x.DocumentFile).WithMany().HasForeignKey(x => x.DocumentFileId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.DocumentFileId, x.Version }).IsUnique();
    }
}
