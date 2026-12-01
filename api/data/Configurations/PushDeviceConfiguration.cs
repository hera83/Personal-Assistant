using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class PushDeviceConfiguration : IEntityTypeConfiguration<PushDevice>
{
    public void Configure(EntityTypeBuilder<PushDevice> builder)
    {
        // En adresse hos push-tjenesten hører til én enhed og dermed én bruger ad gangen.
        builder.Property(x => x.Endpoint).HasMaxLength(2048);
        builder.Property(x => x.P256dh).HasMaxLength(200);
        builder.Property(x => x.Auth).HasMaxLength(100);
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.HasIndex(x => x.Endpoint).IsUnique();
        builder.HasIndex(x => x.UserId);
    }
}
