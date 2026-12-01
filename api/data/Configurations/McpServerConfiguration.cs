using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class McpServerConfiguration : IEntityTypeConfiguration<McpServer>
{
    public void Configure(EntityTypeBuilder<McpServer> builder)
    {
        // NOCASE: navnet står ved værktøjerne og skal være unikt uden forskel på store og små bogstaver.
        builder.Property(x => x.Name).HasMaxLength(100).UseCollation("NOCASE");
        builder.HasIndex(x => x.Name).IsUnique();
        builder.Property(x => x.BaseUrl).HasMaxLength(500);
        builder.Property(x => x.EncryptedApiKey).HasMaxLength(4000);
        builder.Property(x => x.LastStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LastStatusMessage).HasMaxLength(2000);
        builder.Property(x => x.ServerName).HasMaxLength(200);
        builder.Property(x => x.Version).HasMaxLength(100);
        builder.HasMany(x => x.Tools).WithOne(x => x.McpServer).HasForeignKey(x => x.McpServerId).OnDelete(DeleteBehavior.Cascade);
    }
}
