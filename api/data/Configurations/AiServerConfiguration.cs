using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class AiServerConfiguration : IEntityTypeConfiguration<AiServer>
{
    public void Configure(EntityTypeBuilder<AiServer> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.ServerType).HasMaxLength(50);
        builder.Property(x => x.BaseUrl).HasMaxLength(500);
        builder.Property(x => x.EncryptedApiKey).HasMaxLength(2000);
        builder.Property(x => x.LastStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LastStatusMessage).HasMaxLength(2000);
        builder.Property(x => x.Version).HasMaxLength(100);
        // Standardværdier i databasen, så servere fra før GPU-profilen får dem. Sentinel-værdierne gør, at 0 % margen kan gemmes.
        builder.Property(x => x.KvCacheType).HasMaxLength(10).HasDefaultValue("f16");
        builder.Property(x => x.ParallelRequests).HasDefaultValue(1).HasSentinel(0);
        builder.Property(x => x.SafetyMarginPercent).HasDefaultValue(10).HasSentinel(-1);

        builder.HasMany(x => x.Gpus).WithOne(x => x.AiServer).HasForeignKey(x => x.AiServerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Models).WithOne(x => x.AiServer).HasForeignKey(x => x.AiServerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Operations).WithOne(x => x.AiServer).HasForeignKey(x => x.AiServerId).OnDelete(DeleteBehavior.Cascade);
    }
}
