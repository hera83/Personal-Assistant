using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class PersonRelationConfiguration : IEntityTypeConfiguration<PersonRelation>
{
    public void Configure(EntityTypeBuilder<PersonRelation> builder)
    {
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Label).HasMaxLength(50);

        // Relationen forsvinder med begge personer.
        builder.HasOne<Person>().WithMany().HasForeignKey(x => x.PersonId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Person>().WithMany().HasForeignKey(x => x.RelatedPersonId).OnDelete(DeleteBehavior.Cascade);

        // Én relation pr. par. Repositoriet tjekker også den modsatte retning.
        builder.HasIndex(x => new { x.PersonId, x.RelatedPersonId }).IsUnique();
        builder.HasIndex(x => x.RelatedPersonId);
        builder.HasIndex(x => x.UserId);
    }
}
