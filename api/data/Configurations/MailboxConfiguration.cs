using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MailboxConfiguration : IEntityTypeConfiguration<Mailbox>
{
    public void Configure(EntityTypeBuilder<Mailbox> builder)
    {
        builder.Property(x => x.Address).HasMaxLength(254);
        builder.Property(x => x.SenderName).HasMaxLength(200);
        builder.Property(x => x.UserName).HasMaxLength(254);
        builder.Property(x => x.EncryptedPassword).HasMaxLength(2000);
        builder.Property(x => x.ImapHost).HasMaxLength(253);
        builder.Property(x => x.ImapSecurity).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.SmtpHost).HasMaxLength(253);
        builder.Property(x => x.SmtpSecurity).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ImapStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ImapStatusMessage).HasMaxLength(2000);
        builder.Property(x => x.SmtpStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.SmtpStatusMessage).HasMaxLength(2000);

        // Mapperne ejes af postkassen. Mails slettes med postkassen (MailMessageConfiguration).
        builder.HasMany(x => x.Folders).WithOne().HasForeignKey(x => x.MailboxId).OnDelete(DeleteBehavior.Cascade);
    }
}
