using api.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace api.Data.Configurations;

public class MeetingReportItemConfiguration : IEntityTypeConfiguration<MeetingReportItem>
{
    public void Configure(EntityTypeBuilder<MeetingReportItem> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Origin).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LiveStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Text).HasMaxLength(1000);
        builder.HasIndex(x => x.MeetingReportId);
    }
}
