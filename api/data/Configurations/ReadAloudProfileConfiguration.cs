using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ReadAloudProfileConfiguration : IEntityTypeConfiguration<ReadAloudProfile>
{
    public void Configure(EntityTypeBuilder<ReadAloudProfile> builder)
    {
        builder.Property(x => x.ContentHash).HasMaxLength(64);
        builder.Property(x => x.Data).HasMaxLength(ReadAloudProfile.MaxDataLength);
        builder.HasOne(x => x.DocumentFile).WithMany().HasForeignKey(x => x.DocumentFileId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.UserId, x.DocumentFileId }).IsUnique();
        builder.HasIndex(x => x.DocumentFileId);
    }
}
