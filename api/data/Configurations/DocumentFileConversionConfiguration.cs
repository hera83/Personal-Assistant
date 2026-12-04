using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DocumentFileConversionConfiguration : IEntityTypeConfiguration<DocumentFileConversion>
{
    public void Configure(EntityTypeBuilder<DocumentFileConversion> builder)
    {
        builder.Property(x => x.ConvertedFrom).HasMaxLength(20);
        builder.Property(x => x.Warnings).HasMaxLength(2000);
        builder.Property(x => x.Error).HasMaxLength(1000);
        builder.HasOne(x => x.DocumentFile).WithMany().HasForeignKey(x => x.DocumentFileId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => x.DocumentFileId).IsUnique();
        builder.HasIndex(x => x.UserId);
    }
}
