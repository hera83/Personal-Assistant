using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        builder.Property(x => x.Role).HasMaxLength(20);
        builder.Property(x => x.Content).HasMaxLength(200_000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ModelName).HasMaxLength(300);
        builder.Property(x => x.ToolCallsJson).HasMaxLength(200_000);
        builder.Property(x => x.SourcesJson).HasMaxLength(50_000);
        builder.Property(x => x.AttachmentsJson).HasMaxLength(10_000);
        builder.Property(x => x.Source).HasMaxLength(20);
        builder.HasIndex(x => new { x.UserId, x.ConversationId, x.CreatedAt });
    }
}
