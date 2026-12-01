using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class DocumentChunkEmbeddingConfiguration : IEntityTypeConfiguration<DocumentChunkEmbedding>
{
    public void Configure(EntityTypeBuilder<DocumentChunkEmbedding> builder)
    {
        EmbeddingVectorConfiguration.Configure(builder);

        // Én embedding pr. række (unikt indeks), som slettes med rækken.
        builder.HasOne(x => x.DocumentChunk).WithOne().HasForeignKey<DocumentChunkEmbedding>(x => x.DocumentChunkId).OnDelete(DeleteBehavior.Cascade);
    }
}
