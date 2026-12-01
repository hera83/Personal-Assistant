using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ToolPermissionConfiguration : IEntityTypeConfiguration<ToolPermission>
{
    public void Configure(EntityTypeBuilder<ToolPermission> builder)
    {
        builder.Property(x => x.ToolName).HasMaxLength(100);
        builder.Property(x => x.Mode).HasConversion<string>().HasMaxLength(10);
        builder.HasIndex(x => new { x.UserId, x.ToolName }).IsUnique();
    }
}
