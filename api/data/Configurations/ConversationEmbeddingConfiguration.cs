using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ConversationEmbeddingConfiguration : IEntityTypeConfiguration<ConversationEmbedding>
{
    public void Configure(EntityTypeBuilder<ConversationEmbedding> builder)
    {
        EmbeddingVectorConfiguration.Configure(builder);

        // Én embedding pr. række (unikt indeks), som slettes med rækken.
        builder.HasOne(x => x.Conversation).WithOne().HasForeignKey<ConversationEmbedding>(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}
