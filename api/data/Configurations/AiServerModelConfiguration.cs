using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class AiServerModelConfiguration : IEntityTypeConfiguration<AiServerModel>
{
    public void Configure(EntityTypeBuilder<AiServerModel> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(300);
        builder.Property(x => x.Capabilities).HasMaxLength(500);
        builder.Property(x => x.ParameterSize).HasMaxLength(50);
        builder.Property(x => x.Quantization).HasMaxLength(50);
        builder.Property(x => x.KvLayoutJson).HasMaxLength(4000);
        builder.HasIndex(x => new { x.AiServerId, x.Name }).IsUnique();
    }
}
