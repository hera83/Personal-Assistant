using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class WorkFileConfiguration : IEntityTypeConfiguration<WorkFile>
{
    public void Configure(EntityTypeBuilder<WorkFile> builder)
    {
        // NOCASE: et navn bruges kun én gang pr. bruger uden forskel på store og små bogstaver.
        builder.Property(x => x.Name).HasMaxLength(100).UseCollation("NOCASE");
        builder.Property(x => x.RelativePath).HasMaxLength(200);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.HasIndex(x => new { x.UserId, x.Name }).IsUnique();

        // Oprydningen finder filer, der ikke er rettet siden et tidspunkt, på tværs af brugere.
        builder.HasIndex(x => x.UpdatedAt);
    }
}
