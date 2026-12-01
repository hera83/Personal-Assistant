using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class McpServerToolConfiguration : IEntityTypeConfiguration<McpServerTool>
{
    public void Configure(EntityTypeBuilder<McpServerTool> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.HasIndex(x => new { x.McpServerId, x.Name }).IsUnique();
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.InputSchemaJson).HasMaxLength(20000);
        builder.Property(x => x.DefinitionHash).HasMaxLength(64);
    }
}
