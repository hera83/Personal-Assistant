using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ConversationProjectConfiguration : IEntityTypeConfiguration<ConversationProject>
{
    public void Configure(EntityTypeBuilder<ConversationProject> builder)
    {
        // Højst ét projekt pr. samtale. Tilknytningen forsvinder med samtalen og med projektet.
        builder.HasIndex(x => x.ConversationId).IsUnique();
        builder.HasIndex(x => x.ProjectId);
        builder.HasOne<Conversation>().WithOne(x => x.ProjectLink).HasForeignKey<ConversationProject>(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}
