using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MailboxFolderConfiguration : IEntityTypeConfiguration<MailboxFolder>
{
    public void Configure(EntityTypeBuilder<MailboxFolder> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(500);
        builder.HasIndex(x => new { x.MailboxId, x.Name }).IsUnique();
    }
}
