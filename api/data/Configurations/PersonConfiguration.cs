using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("People");
        builder.Property(x => x.Name).HasMaxLength(200);
        builder.Property(x => x.Aliases).HasMaxLength(500);
        builder.Property(x => x.Gender).HasConversion<string>().HasMaxLength(10);
        builder.HasIndex(x => new { x.UserId, x.Name });

        // Kun én person pr. bruger er brugeren selv. Manageren fjerner IsSelf fra den gamle i samme gemning, og indekset er sikkerhedsnettet.
        builder.HasIndex(x => x.UserId, "IX_People_UserId_IsSelf").IsUnique().HasFilter("\"IsSelf\" = 1");
    }
}
