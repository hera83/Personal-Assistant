using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MailMessageConfiguration : IEntityTypeConfiguration<MailMessage>
{
    public void Configure(EntityTypeBuilder<MailMessage> builder)
    {
        builder.Property(x => x.Folder).HasMaxLength(500);
        builder.Property(x => x.InternetMessageId).HasMaxLength(1000);
        builder.Property(x => x.ReferencesHeader).HasMaxLength(4000);
        builder.Property(x => x.FromName).HasMaxLength(200);
        builder.Property(x => x.FromAddress).HasMaxLength(254);
        builder.Property(x => x.ReplyToAddress).HasMaxLength(254);
        builder.Property(x => x.Subject).HasMaxLength(1000);
        builder.Property(x => x.TextBody).HasMaxLength(MailMessageLimits.MaxTextChars);
        builder.Property(x => x.HtmlBody).HasMaxLength(MailMessageLimits.MaxHtmlChars);
        builder.Property(x => x.Snippet).HasMaxLength(300);

        // Én række pr. mail i en mappe. Skifter serveren UIDVALIDITY, slettes mappens mails, før den hentes igen.
        builder.HasIndex(x => new { x.MailboxId, x.Folder, x.UidValidity, x.Uid }).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.SentAt });

        builder.HasOne<Mailbox>().WithMany().HasForeignKey(x => x.MailboxId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Attachments).WithOne().HasForeignKey(x => x.MailMessageId).OnDelete(DeleteBehavior.Cascade);
    }
}
