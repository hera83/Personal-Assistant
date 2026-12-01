using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MailMessageEmbeddingConfiguration : IEntityTypeConfiguration<MailMessageEmbedding>
{
    public void Configure(EntityTypeBuilder<MailMessageEmbedding> builder)
    {
        EmbeddingVectorConfiguration.Configure(builder);

        // Én embedding pr. række (unikt indeks), som slettes med rækken.
        builder.HasOne(x => x.MailMessage).WithOne().HasForeignKey<MailMessageEmbedding>(x => x.MailMessageId).OnDelete(DeleteBehavior.Cascade);
    }
}
