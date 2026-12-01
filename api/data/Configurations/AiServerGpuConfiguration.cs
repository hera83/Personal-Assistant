using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class AiServerGpuConfiguration : IEntityTypeConfiguration<AiServerGpu>
{
    public void Configure(EntityTypeBuilder<AiServerGpu> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.HasIndex(x => new { x.AiServerId, x.SortOrder });
    }
}
