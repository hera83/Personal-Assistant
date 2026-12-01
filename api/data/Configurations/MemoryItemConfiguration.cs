using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MemoryItemConfiguration : IEntityTypeConfiguration<MemoryItem>
{
    public void Configure(EntityTypeBuilder<MemoryItem> builder)
    {
        builder.Property(x => x.Text).HasMaxLength(500);
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.UserId, x.Status });
        builder.HasOne(x => x.SourceConversation).WithMany().HasForeignKey(x => x.SourceConversationId).OnDelete(DeleteBehavior.SetNull);
    }
}
