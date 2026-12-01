using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DocumentFileConfiguration : IEntityTypeConfiguration<DocumentFile>
{
    public void Configure(EntityTypeBuilder<DocumentFile> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("NOCASE");
        builder.Property(x => x.OriginalFileName).HasMaxLength(200);
        builder.Property(x => x.RelativePath).HasMaxLength(300);
        builder.Property(x => x.ContentType).HasMaxLength(150);
        builder.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ContentSource).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.IndexState).HasConversion<string>().HasMaxLength(20);
        builder.HasOne(x => x.Folder).WithMany().HasForeignKey(x => x.FolderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.FolderId, x.Name }).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(x => new { x.UserId, x.TrashedWithId });
        builder.HasIndex(x => x.IndexState);
    }
}
