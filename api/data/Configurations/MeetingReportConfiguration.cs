using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MeetingReportConfiguration : IEntityTypeConfiguration<MeetingReport>
{
    public void Configure(EntityTypeBuilder<MeetingReport> builder)
    {
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Summary).HasMaxLength(4000);
        builder.Property(x => x.AssistantName).HasMaxLength(50);
        builder.Property(x => x.Model).HasMaxLength(200);
        builder.Property(x => x.Error).HasMaxLength(1000);
        builder.HasIndex(x => x.MeetingId).IsUnique();
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.UserId);

        // Referatet hører til mødet og slettes med det. Referat.md kan slettes for altid i dokumenterne uden at slette referatet.
        builder.HasOne<Meeting>().WithOne(x => x.Report).HasForeignKey<MeetingReport>(x => x.MeetingId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.ReportFile).WithMany().HasForeignKey(x => x.ReportFileId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.MeetingReportId).OnDelete(DeleteBehavior.Cascade);
    }
}
