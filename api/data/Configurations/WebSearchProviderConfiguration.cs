using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class WebSearchProviderConfiguration : IEntityTypeConfiguration<WebSearchProvider>
{
    public void Configure(EntityTypeBuilder<WebSearchProvider> builder)
    {
        builder.Property(x => x.ProviderType).HasMaxLength(50);
        builder.Property(x => x.BaseUrl).HasMaxLength(500);
        builder.Property(x => x.EncryptedApiKey).HasMaxLength(2000);
        builder.Property(x => x.Language).HasMaxLength(20);
        builder.Property(x => x.SafeSearch).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LastStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LastStatusMessage).HasMaxLength(2000);
        builder.Property(x => x.Version).HasMaxLength(100);
    }
}
