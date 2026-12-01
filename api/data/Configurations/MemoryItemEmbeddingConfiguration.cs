using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MemoryItemEmbeddingConfiguration : IEntityTypeConfiguration<MemoryItemEmbedding>
{
    public void Configure(EntityTypeBuilder<MemoryItemEmbedding> builder)
    {
        EmbeddingVectorConfiguration.Configure(builder);

        // Én embedding pr. række (unikt indeks), som slettes med rækken.
        builder.HasOne(x => x.MemoryItem).WithOne().HasForeignKey<MemoryItemEmbedding>(x => x.MemoryItemId).OnDelete(DeleteBehavior.Cascade);
    }
}
