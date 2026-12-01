using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ModelOperationConfiguration : IEntityTypeConfiguration<ModelOperation>
{
    public void Configure(EntityTypeBuilder<ModelOperation> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ModelName).HasMaxLength(300);
        builder.Property(x => x.StatusText).HasMaxLength(500);
        builder.Property(x => x.Error).HasMaxLength(2000);
        builder.HasIndex(x => new { x.AiServerId, x.Status });
    }
}
