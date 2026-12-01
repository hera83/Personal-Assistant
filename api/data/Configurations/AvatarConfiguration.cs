using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class AvatarConfiguration : IEntityTypeConfiguration<Avatar>
{
    public void Configure(EntityTypeBuilder<Avatar> builder)
    {
        builder.Property(x => x.OriginalFileName).HasMaxLength(255);
        builder.Property(x => x.RelativePath).HasMaxLength(200);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.HasIndex(x => x.UserId).IsUnique();
    }
}
