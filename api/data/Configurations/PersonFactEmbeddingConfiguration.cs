using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class PersonFactEmbeddingConfiguration : IEntityTypeConfiguration<PersonFactEmbedding>
{
    public void Configure(EntityTypeBuilder<PersonFactEmbedding> builder)
    {
        EmbeddingVectorConfiguration.Configure(builder);

        // Én embedding pr. oplysning (unikt indeks), som slettes med oplysningen.
        builder.HasOne(x => x.PersonFact).WithOne().HasForeignKey<PersonFactEmbedding>(x => x.PersonFactId).OnDelete(DeleteBehavior.Cascade);
    }
}
